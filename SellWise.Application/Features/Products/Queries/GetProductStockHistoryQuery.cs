using Cortex.Mediator.Queries;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Products.Queries;

public sealed record GetProductStockHistoryQuery(Guid StoreId, Guid ProductId, int Take = 100)
    : IQuery<Result<ProductStockHistoryDto>>;

public sealed class GetProductStockHistoryQueryHandler
    : IQueryHandler<GetProductStockHistoryQuery, Result<ProductStockHistoryDto>> {
    private readonly IApplicationUnitOfWork _uow;

    public GetProductStockHistoryQueryHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result<ProductStockHistoryDto>> Handle(
        GetProductStockHistoryQuery query,
        CancellationToken cancellationToken) {
        var product = await _uow.Products.GetForEditAsync(
            query.StoreId, query.ProductId, cancellationToken);

        if (product == null)
            return Result<ProductStockHistoryDto>.Failure(Error.NotFound("Product not found."));

        var take = Math.Clamp(query.Take, 1, 500);
        var movements = await _uow.StockMovements.GetForProductAsync(
            query.StoreId, query.ProductId, take, cancellationToken);
        var ledgerBalance = await _uow.StockMovements.SumDeltaAsync(
            query.StoreId, query.ProductId, cancellationToken);

        return Result<ProductStockHistoryDto>.Success(new ProductStockHistoryDto(
            product.Id,
            product.Name,
            product.Unit,
            product.StockQuantity,
            ledgerBalance,
            movements));
    }
}
