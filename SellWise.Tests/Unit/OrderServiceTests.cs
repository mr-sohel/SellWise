using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SellWise.Application.Features.Orders;
using SellWise.Application.Features.Orders.Commands;
using SellWise.Domain.Inventory;
using SellWise.Infrastructure.Data;

namespace SellWise.Tests.Unit;

public class OrderCommandHandlerTests : IDisposable {
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private CreateOrderCommandHandler CreateCreateHandler() =>
        new(_db.CreateUnitOfWork(), NullLogger<CreateOrderCommandHandler>.Instance);

    private ChangeOrderStatusCommandHandler CreateStatusHandler() =>
        new(_db.CreateUnitOfWork(), NullLogger<ChangeOrderStatusCommandHandler>.Instance);

    private static IReadOnlyList<OrderLineInput> Lines(params (Guid ProductId, int Quantity)[] lines) =>
        lines.Select(line => new OrderLineInput(line.ProductId, line.Quantity)).ToList();

    private static CreateOrderCommand Command(
        Guid storeId,
        IReadOnlyList<OrderLineInput> items,
        string orderType = "offline",
        decimal deliveryCharge = 0,
        decimal discount = 0,
        Guid? customerId = null,
        Guid? idempotencyKey = null,
        NewCustomerInput? newCustomer = null) =>
        new(storeId, customerId, idempotencyKey, orderType, deliveryCharge, discount,
            null, null, items, newCustomer);

    [Fact]
    public async Task CreateOrder_DecrementsStock_AndCalculatesTotal() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 10, price: 250m);

        var result = await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 3))), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(7, _db.StockOf(product.Id));
        using var ctx = _db.CreateContext();
        var order = await ctx.Orders.Include(o => o.Items).SingleAsync();
        Assert.Equal(750m, order.Total);
        Assert.Equal("completed", order.Status);
    }

    [Fact]
    public async Task CreateOrder_WithInsufficientStock_FailsAndRollsBack() {
        var store = _db.AddStore();
        var plenty = _db.AddProduct(store.Id, stock: 10, name: "Plenty");
        var scarce = _db.AddProduct(store.Id, stock: 1, name: "Scarce");

        var result = await CreateCreateHandler().Handle(
            Command(store.Id, Lines((plenty.Id, 2), (scarce.Id, 5))), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Contains("Insufficient stock", result.Errors[0].Message);
        // The first line's decrement must be rolled back too.
        Assert.Equal(10, _db.StockOf(plenty.Id));
        Assert.Equal(1, _db.StockOf(scarce.Id));
        using var ctx = _db.CreateContext();
        Assert.Empty(ctx.Orders);
        Assert.Empty(ctx.StockMovements);
    }

    [Fact]
    public async Task CreateOrder_MergesDuplicateLines_BeforeCheckingStock() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5);

        // 3 + 3 = 6 > 5: splitting the quantity across lines must not bypass the check.
        var result = await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 3), (product.Id, 3))), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(5, _db.StockOf(product.Id));
    }

    [Fact]
    public async Task CreateOrder_WalkIn_IgnoresDeliveryCharge() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5, price: 100m);

        await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 1)), orderType: "offline", deliveryCharge: 60m),
            CancellationToken.None);

        using var ctx = _db.CreateContext();
        var order = await ctx.Orders.SingleAsync();
        Assert.Equal(0m, order.DeliveryCharge);
        Assert.Equal(100m, order.Total);
    }

    [Fact]
    public async Task CreateOrder_Online_AddsDeliveryCharge() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5, price: 100m);

        await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 1)), orderType: "online", deliveryCharge: 60m),
            CancellationToken.None);

        using var ctx = _db.CreateContext();
        var order = await ctx.Orders.SingleAsync();
        Assert.Equal(160m, order.Total);
        Assert.Equal("pending", order.Status);
    }

    [Fact]
    public async Task CreateOrder_RejectsDiscountLargerThanTotal() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5, price: 100m);

        var result = await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 1)), discount: 500m), CancellationToken.None);

        Assert.Equal("Discount cannot exceed the order total.", result.Errors[0].Message);
        Assert.Equal(5, _db.StockOf(product.Id));
    }

    [Fact]
    public async Task CreateOrder_CannotSellAnotherStoresProduct() {
        var myStore = _db.AddStore("Mine");
        var otherStore = _db.AddStore("Other");
        var otherProduct = _db.AddProduct(otherStore.Id, stock: 5);

        var result = await CreateCreateHandler().Handle(
            Command(myStore.Id, Lines((otherProduct.Id, 1))), CancellationToken.None);

        Assert.Equal("Product not found in your store.", result.Errors[0].Message);
        Assert.Equal(5, _db.StockOf(otherProduct.Id));
    }

    [Fact]
    public async Task CreateOrder_UpdatesCustomerTotals() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5, price: 100m);
        var customer = _db.AddCustomer(store.Id);

        await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 2)), customerId: customer.Id),
            CancellationToken.None);

        using var ctx = _db.CreateContext();
        var updated = await ctx.Customers.SingleAsync();
        Assert.Equal(1, updated.TotalOrders);
        Assert.Equal(200m, updated.TotalSpent);
    }

    [Fact]
    public async Task CancelOrder_RestoresStock_AndCustomerTotals() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5, price: 100m);
        var customer = _db.AddCustomer(store.Id);
        await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 2)), orderType: "online", customerId: customer.Id),
            CancellationToken.None);

        Guid orderId;
        using (var ctx = _db.CreateContext())
            orderId = (await ctx.Orders.SingleAsync()).Id;

        var result = await CreateStatusHandler().Handle(
            new ChangeOrderStatusCommand(orderId, store.Id, "cancelled"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, _db.StockOf(product.Id));
        using var check = _db.CreateContext();
        var updated = await check.Customers.SingleAsync();
        Assert.Equal(0, updated.TotalOrders);
        Assert.Equal(0m, updated.TotalSpent);
    }

    [Fact]
    public async Task ReactivatingCancelledOrder_FailsWhenStockIsGone() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 2);
        await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 2)), orderType: "online"),
            CancellationToken.None);

        Guid orderId;
        using (var ctx = _db.CreateContext())
            orderId = (await ctx.Orders.SingleAsync()).Id;

        Assert.True((await CreateStatusHandler().Handle(
            new ChangeOrderStatusCommand(orderId, store.Id, "cancelled"), CancellationToken.None)).IsSuccess);
        Assert.Equal(2, _db.StockOf(product.Id));

        await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 2))), CancellationToken.None);  // sells the restored stock

        var result = await CreateStatusHandler().Handle(
            new ChangeOrderStatusCommand(orderId, store.Id, "pending"), CancellationToken.None);  // re-open

        Assert.True(result.IsFailure);
        Assert.Equal(0, _db.StockOf(product.Id));
    }

    [Theory]
    [InlineData("shipped-to-mars")]
    [InlineData("pending")]      // a completed walk-in sale can't go back to pending
    [InlineData("cancelled")]    // completed sales are returned, not cancelled
    public async Task ChangeStatus_RejectsTransitionsTheStateMachineDoesNotAllow(string target) {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5);
        await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 1))), CancellationToken.None);   // walk-in → completed

        Guid orderId;
        using (var ctx = _db.CreateContext())
            orderId = (await ctx.Orders.SingleAsync()).Id;

        var result = await CreateStatusHandler().Handle(
            new ChangeOrderStatusCommand(orderId, store.Id, target), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(4, _db.StockOf(product.Id));
    }

    [Fact]
    public async Task CreateOrder_WithSameIdempotencyKeyTwice_CreatesOneOrder() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5);
        var key = Guid.NewGuid();

        var first = Command(store.Id, Lines((product.Id, 2)), idempotencyKey: key);
        var resubmit = Command(store.Id, Lines((product.Id, 2)), idempotencyKey: key);

        Assert.True((await CreateCreateHandler().Handle(first, CancellationToken.None)).IsSuccess);
        Assert.True((await CreateCreateHandler().Handle(resubmit, CancellationToken.None)).IsSuccess);

        Assert.Equal(3, _db.StockOf(product.Id));
        using var ctx = _db.CreateContext();
        Assert.Single(ctx.Orders);
    }

    [Fact]
    public async Task CreateOrder_NewCustomerWithKnownPhone_ReusesTheExistingCustomer() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5, price: 100m);
        using (var ctx = _db.CreateContext()) {
            ctx.Customers.Add(new SellWise.Domain.Entities.Customer {
                StoreId = store.Id,
                Name = "Rahim",
                Phone = "01711000000"
            });
            await ctx.SaveChangesAsync();
        }

        await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 1)),
                newCustomer: new NewCustomerInput("Rahim Uddin", " 01711000000 ", null)),
            CancellationToken.None);

        using var check = _db.CreateContext();
        var customer = await check.Customers.SingleAsync();
        Assert.Equal(1, customer.TotalOrders);
        Assert.Equal(100m, customer.TotalSpent);
    }

    [Fact]
    public async Task CreateOrder_WritesSaleStockMovement() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5);

        var result = await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 2))), CancellationToken.None);

        Assert.True(result.IsSuccess);
        using var ctx = _db.CreateContext();
        var order = await ctx.Orders.SingleAsync();
        var movement = await ctx.StockMovements.SingleAsync(m => m.ProductId == product.Id);

        Assert.Equal(-2, movement.Delta);
        Assert.Equal(3, movement.BalanceAfter);
        Assert.Equal(StockMovementReasons.Sale, movement.Reason);
        Assert.Equal(order.Id, movement.ReferenceId);
    }

    [Fact]
    public async Task CancelOrder_WritesRestoreStockMovement() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5);
        await CreateCreateHandler().Handle(
            Command(store.Id, Lines((product.Id, 2)), orderType: "online"),
            CancellationToken.None);

        Guid orderId;
        using (var ctx = _db.CreateContext())
            orderId = (await ctx.Orders.SingleAsync()).Id;

        var cancel = await CreateStatusHandler().Handle(
            new ChangeOrderStatusCommand(orderId, store.Id, "cancelled"), CancellationToken.None);
        Assert.True(cancel.IsSuccess);

        using var check = _db.CreateContext();
        var movements = await check.StockMovements
            .Where(m => m.ProductId == product.Id)
            .ToListAsync();

        Assert.Equal(2, movements.Count);
        Assert.Contains(movements, m =>
            m.Reason == StockMovementReasons.Sale && m.Delta == -2 && m.ReferenceId == orderId);
        Assert.Contains(movements, m =>
            m.Reason == StockMovementReasons.Cancel && m.Delta == 2
            && m.BalanceAfter == 5 && m.ReferenceId == orderId);
    }
}
