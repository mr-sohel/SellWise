using Cortex.Mediator.Queries;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Orders.Queries;

public sealed record GetOrdersQuery(
    Guid StoreId,
    string? Search,
    string? Status,
    string? DateRange,
    int Page,
    int PageSize) : IQuery<Result<PagedResult<OrderListItemDto>>>;

public sealed class GetOrdersQueryHandler
    : IQueryHandler<GetOrdersQuery, Result<PagedResult<OrderListItemDto>>>
{
    private readonly IUnitOfWork _uow;

    public GetOrdersQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<PagedResult<OrderListItemDto>>> HandleAsync(
        GetOrdersQuery query,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var result = await _uow.Orders.GetPagedAsync(
            query.StoreId,
            query.Search,
            query.Status,
            query.DateRange,
            page,
            query.PageSize,
            cancellationToken);

        return Result<PagedResult<OrderListItemDto>>.Success(result);
    }
}
