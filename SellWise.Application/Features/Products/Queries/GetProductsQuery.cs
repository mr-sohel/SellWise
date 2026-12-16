using Cortex.Mediator.Queries;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Products.Queries;

public sealed record GetProductsQuery(Guid StoreId, string? Search, int Page, int PageSize)
    : IQuery<Result<PagedResult<ProductListItemDto>>>;

public sealed class GetProductsQueryHandler
    : IQueryHandler<GetProductsQuery, Result<PagedResult<ProductListItemDto>>> {
    private readonly IApplicationUnitOfWork _uow;

    public GetProductsQueryHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result<PagedResult<ProductListItemDto>>> Handle(
        GetProductsQuery query,
        CancellationToken cancellationToken) {
        var page = Math.Max(1, query.Page);
        var result = await _uow.Products.GetPagedAsync(
            query.StoreId, query.Search, page, query.PageSize, cancellationToken);

        return Result<PagedResult<ProductListItemDto>>.Success(result);
    }
}
