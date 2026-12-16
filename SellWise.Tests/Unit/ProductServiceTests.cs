using SellWise.Application.Features.Products;
using SellWise.Application.Features.Products.Commands;
using SellWise.Domain.Products;
using SellWise.Infrastructure.Persistence;

namespace SellWise.Tests.Unit;

public class ProductCommandHandlerTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private UpdateProductCommandHandler UpdateHandler() =>
        new(new UnitOfWork(_db.CreateContext()));

    private RestockProductCommandHandler RestockHandler() =>
        new(new UnitOfWork(_db.CreateContext()));

    private static ProductDetailsData Details(decimal price) => new(
        "Widget", null, "General", 10m, price, 5, "pcs");

    [Fact]
    public async Task Update_WithAStaleVersion_ReportsAConflictInsteadOfOverwriting()
    {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5);

        // Two owners open the edit form at version 0; the first one saves.
        var first = await UpdateHandler().HandleAsync(
            new UpdateProductCommand(store.Id, product.Id, 0, Details(150m)), CancellationToken.None);
        var second = await UpdateHandler().HandleAsync(
            new UpdateProductCommand(store.Id, product.Id, 0, Details(999m)), CancellationToken.None);

        Assert.Equal(UpdateOutcome.Updated, first.Value);
        Assert.Equal(UpdateOutcome.Conflict, second.Value);
        using var ctx = _db.CreateContext();
        Assert.Equal(150m, ctx.Products.Single().SellingPrice);
    }

    [Fact]
    public async Task Update_IsNotBlockedBySalesThatChangedStock()
    {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5);
        await RestockHandler().HandleAsync(
            new RestockProductCommand(store.Id, product.Id, 3), CancellationToken.None);   // stock changes, version doesn't

        var result = await UpdateHandler().HandleAsync(
            new UpdateProductCommand(store.Id, product.Id, 0, Details(150m)), CancellationToken.None);

        Assert.Equal(UpdateOutcome.Updated, result.Value);
        Assert.Equal(8, _db.StockOf(product.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(ProductLimits.MaxRestockQuantity + 1)]
    public async Task Restock_RejectsOutOfRangeQuantities(int quantity)
    {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: 5);

        var result = await RestockHandler().HandleAsync(
            new RestockProductCommand(store.Id, product.Id, quantity), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(5, _db.StockOf(product.Id));
    }

    [Fact]
    public async Task Restock_CannotPushStockPastTheCap()
    {
        var store = _db.AddStore();
        var product = _db.AddProduct(store.Id, stock: ProductLimits.MaxStock - 10);

        var result = await RestockHandler().HandleAsync(
            new RestockProductCommand(store.Id, product.Id, 50), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ProductLimits.MaxStock - 10, _db.StockOf(product.Id));
    }
}
