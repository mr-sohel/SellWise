using Cortex.Mediator.Queries;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Products.Queries;

public sealed record GetProductsQuery(Guid StoreId, string? Search, int Page, int PageSize)
    : IQuery<Result<PagedResult<ProductListItemDto>>>;

public sealed class GetProductsQueryHandler
    : IQueryHandler<GetProductsQuery, Result<PagedResult<ProductListItemDto>>>
{
    private readonly IUnitOfWork _uow;

    public GetProductsQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<PagedResult<ProductListItemDto>>> HandleAsync(
        GetProductsQuery query,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var result = await _uow.Products.GetPagedAsync(
            query.StoreId, query.Search, page, query.PageSize, cancellationToken);

        return Result<PagedResult<ProductListItemDto>>.Success(result);
    }
}
