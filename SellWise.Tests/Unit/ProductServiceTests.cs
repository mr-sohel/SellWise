using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SellWise.Application.Features.Products;
using SellWise.Application.Features.Products.Commands;
using SellWise.Application.Features.Products.Queries;
using SellWise.Domain.Inventory;
using SellWise.Domain.Products;
using SellWise.Infrastructure.Data;

namespace SellWise.Tests.Unit;

public class ProductCommandHandlerTests : IDisposable {
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private UpdateProductCommandHandler UpdateHandler() =>
        new(_db.CreateUnitOfWork());

    private RestockProductCommandHandler RestockHandler() =>
        new(_db.CreateUnitOfWork(), NullLogger<RestockProductCommandHandler>.Instance);

    private CreateProductCommandHandler CreateHandler() =>
        new(_db.CreateUnitOfWork());

    private GetProductStockHistoryQueryHandler HistoryHandler() =>
        new(_db.CreateUnitOfWork());

    private static ProductDetailsData Details(decimal price) => new(
        "Widget", null, "General", 10m, price, 5, "pcs");

    [Fact]
    public async Task Update_WithAStaleVersion_ReportsAConflictInsteadOfOverwriting() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5);

        // Two owners open the edit form at version 0; the first one saves.
        var first = await UpdateHandler().Handle(
            new UpdateProductCommand(store.Id, product.Id, 0, Details(150m)), CancellationToken.None);
        var second = await UpdateHandler().Handle(
            new UpdateProductCommand(store.Id, product.Id, 0, Details(999m)), CancellationToken.None);

        Assert.Equal(UpdateOutcome.Updated, first.Value);
        Assert.Equal(UpdateOutcome.Conflict, second.Value);
        using var ctx = _db.CreateContext();
        Assert.Equal(150m, ctx.Products.Single().SellingPrice);
    }

    [Fact]
    public async Task Update_IsNotBlockedBySalesThatChangedStock() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5);
        await RestockHandler().Handle(
            new RestockProductCommand(store.Id, product.Id, 3), CancellationToken.None);   // stock changes, version doesn't

        var result = await UpdateHandler().Handle(
            new UpdateProductCommand(store.Id, product.Id, 0, Details(150m)), CancellationToken.None);

        Assert.Equal(UpdateOutcome.Updated, result.Value);
        Assert.Equal(8, _db.StockOf(product.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(ProductLimits.MaxRestockQuantity + 1)]
    public async Task Restock_RejectsOutOfRangeQuantities(int quantity) {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5);

        var result = await RestockHandler().Handle(
            new RestockProductCommand(store.Id, product.Id, quantity), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(5, _db.StockOf(product.Id));
    }

    [Fact]
    public async Task Restock_CannotPushStockPastTheCap() {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: ProductLimits.MaxStock - 10);

        var result = await RestockHandler().Handle(
            new RestockProductCommand(store.Id, product.Id, 50), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ProductLimits.MaxStock - 10, _db.StockOf(product.Id));
    }

    [Fact]
    public async Task CreateProduct_WritesOpeningStockMovement() {
        var store = _db.AddStore();

        var result = await CreateHandler().Handle(
            new CreateProductCommand(store.Id, Details(100m), 5, "user-1"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        using var ctx = _db.CreateContext();
        var movement = await ctx.StockMovements.SingleAsync(m => m.ProductId == result.Value);
        Assert.Equal(5, movement.Delta);
        Assert.Equal(5, movement.BalanceAfter);
        Assert.Equal(StockMovementReasons.Opening, movement.Reason);
        Assert.Equal("user-1", movement.UserId);
    }

    [Fact]
    public async Task Restock_WritesMovement_AndLedgerReconciles() {
        var store = _db.AddStore();
        var created = await CreateHandler().Handle(
            new CreateProductCommand(store.Id, Details(100m), 5), CancellationToken.None);

        await RestockHandler().Handle(
            new RestockProductCommand(store.Id, created.Value, 3, "user-1"), CancellationToken.None);

        var history = await HistoryHandler().Handle(
            new GetProductStockHistoryQuery(store.Id, created.Value), CancellationToken.None);

        Assert.True(history.IsSuccess);
        Assert.Equal(8, history.Value.CurrentStock);
        Assert.Equal(8, history.Value.LedgerBalance);
        Assert.Equal(2, history.Value.Movements.Count);
        Assert.Contains(history.Value.Movements, m =>
            m.Reason == StockMovementReasons.Restock && m.Delta == 3);
    }
}
