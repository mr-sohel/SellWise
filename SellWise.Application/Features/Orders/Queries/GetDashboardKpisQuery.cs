using Cortex.Mediator.Queries;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Orders.Queries;

public sealed record GetDashboardKpisQuery(Guid StoreId)
    : IQuery<Result<DashboardKpisDto>>;

public sealed class GetDashboardKpisQueryHandler
    : IQueryHandler<GetDashboardKpisQuery, Result<DashboardKpisDto>> {
    private readonly IApplicationUnitOfWork _uow;

    public GetDashboardKpisQueryHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result<DashboardKpisDto>> Handle(
        GetDashboardKpisQuery query,
        CancellationToken cancellationToken) {
        var kpis = await _uow.Orders.GetKpisAsync(query.StoreId, cancellationToken);
        return Result<DashboardKpisDto>.Success(kpis);
    }
}
