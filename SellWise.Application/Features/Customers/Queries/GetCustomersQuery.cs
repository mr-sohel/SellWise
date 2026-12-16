using Cortex.Mediator.Queries;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Customers.Queries;

public sealed record GetCustomersQuery(
    Guid StoreId,
    string? Search,
    string? Sort,
    int Page,
    int PageSize) : IQuery<Result<PagedResult<CustomerListItemDto>>>;

public sealed class GetCustomersQueryHandler
    : IQueryHandler<GetCustomersQuery, Result<PagedResult<CustomerListItemDto>>> {
    private readonly IApplicationUnitOfWork _uow;

    public GetCustomersQueryHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result<PagedResult<CustomerListItemDto>>> Handle(
        GetCustomersQuery query,
        CancellationToken cancellationToken) {
        var page = Math.Max(1, query.Page);
        var result = await _uow.Customers.GetPagedAsync(
            query.StoreId, query.Search, query.Sort, page, query.PageSize, cancellationToken);

        return Result<PagedResult<CustomerListItemDto>>.Success(result);
    }
}
