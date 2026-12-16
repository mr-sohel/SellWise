using Microsoft.Extensions.Logging.Abstractions;
using SellWise.Web.Application.Common;
using SellWise.Web.Application.Orders;
using SellWise.Web.Application.Products;
using SellWise.Web.Services;
using SellWise.Web.ViewModels.Order;
using SellWise.Web.ViewModels.Product;

namespace SellWise.Tests.Unit;

/// <summary>
/// The CQRS handlers are thin by design — the business rules stay in the services (covered by
/// OrderServiceTests/ProductServiceTests). These tests pin the delegation contract: the right
/// service method is called with the command's values, and its result is returned unchanged.
/// </summary>
public class CqrsHandlerTests
{
    private sealed class StubOrderService : IOrderService
    {
        public string? CreateError { get; set; }
        public string? StatusError { get; set; }
        public (Guid StoreId, OrderFormViewModel Model, string? Salesperson)? Created { get; private set; }
        public (Guid OrderId, Guid StoreId, string Status)? StatusChange { get; private set; }

        public Task<string?> CreateOrderAsync(Guid storeId, OrderFormViewModel model, string? salespersonName = null)
        {
            Created = (storeId, model, salespersonName);
            return Task.FromResult(CreateError);
        }

        public Task<string?> ChangeOrderStatusAsync(Guid orderId, Guid storeId, string newStatus)
        {
            StatusChange = (orderId, storeId, newStatus);
            return Task.FromResult(StatusError);
        }

        public Task<(decimal TodayRevenue, int TodayOrdersCount, int PendingOrdersCount)> GetDashboardKpisAsync(Guid storeId) =>
            Task.FromResult((123m, 4, 2));
    }

    private sealed class StubProductService : IProductService
    {
        public (Guid StoreId, Guid ProductId, int Quantity)? Restock { get; private set; }

        public Task CreateProductAsync(Guid storeId, ProductFormViewModel model) => Task.CompletedTask;
        public Task<UpdateResult> UpdateProductAsync(Guid storeId, Guid id, ProductFormViewModel model) => Task.FromResult(UpdateResult.Updated);
        public Task DeleteProductAsync(Guid storeId, Guid id) => Task.CompletedTask;

        public Task<(bool Success, int NewStock, string Message)> RestockProductAsync(Guid storeId, Guid productId, int quantity)
        {
            Restock = (storeId, productId, quantity);
            return Task.FromResult((true, 42, "Added 5 pcs. New stock: 42 pcs."));
        }
    }

    [Fact]
    public async Task CreateOrderCommand_DelegatesToOrderService_AndReturnsItsError()
    {
        var stub = new StubOrderService { CreateError = "Insufficient stock for Widget." };
        var handler = new CreateOrderCommandHandler(stub);
        var storeId = Guid.NewGuid();
        var model = new OrderFormViewModel();

        var error = await handler.Handle(new CreateOrderCommand(storeId, model, "Rahim"), CancellationToken.None);

        Assert.Equal("Insufficient stock for Widget.", error);
        Assert.Equal(storeId, stub.Created!.Value.StoreId);
        Assert.Same(model, stub.Created!.Value.Model);
        Assert.Equal("Rahim", stub.Created!.Value.Salesperson);
    }

    [Fact]
    public async Task ChangeOrderStatusCommand_DelegatesToOrderService()
    {
        var stub = new StubOrderService();
        var handler = new ChangeOrderStatusCommandHandler(stub);
        var orderId = Guid.NewGuid();
        var storeId = Guid.NewGuid();

        var error = await handler.Handle(new ChangeOrderStatusCommand(orderId, storeId, "cancelled"), CancellationToken.None);

        Assert.Null(error);
        Assert.Equal((orderId, storeId, "cancelled"), stub.StatusChange);
    }

    [Fact]
    public async Task GetDashboardKpisQuery_MapsTheServiceTuple()
    {
        var handler = new GetDashboardKpisQueryHandler(new StubOrderService());

        var kpis = await handler.Handle(new GetDashboardKpisQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(new DashboardKpis(123m, 4, 2), kpis);
    }

    [Fact]
    public async Task RestockProductCommand_DelegatesToProductService_AndMapsTheResult()
    {
        var stub = new StubProductService();
        var handler = new RestockProductCommandHandler(stub);
        var storeId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var result = await handler.Handle(new RestockProductCommand(storeId, productId, 5), CancellationToken.None);

        Assert.Equal(new RestockResult(true, 42, "Added 5 pcs. New stock: 42 pcs."), result);
        Assert.Equal((storeId, productId, 5), stub.Restock);
    }

    [Fact]
    public async Task LoggingBehavior_CallsNext_AndReturnsItsResponse()
    {
        var behavior = new LoggingBehavior<CreateOrderCommand, string?>(NullLogger<LoggingBehavior<CreateOrderCommand, string?>>.Instance);
        var called = false;

        var response = await behavior.Handle(
            new CreateOrderCommand(Guid.NewGuid(), new OrderFormViewModel(), null),
            _ => { called = true; return Task.FromResult<string?>("ok"); },
            CancellationToken.None);

        Assert.True(called);
        Assert.Equal("ok", response);
    }

    [Fact]
    public async Task LoggingBehavior_PropagatesExceptions()
    {
        var behavior = new LoggingBehavior<CreateOrderCommand, string?>(NullLogger<LoggingBehavior<CreateOrderCommand, string?>>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => behavior.Handle(
            new CreateOrderCommand(Guid.NewGuid(), new OrderFormViewModel(), null),
            _ => throw new InvalidOperationException("boom"),
            CancellationToken.None));
    }
}
