using Cortex.Mediator.Queries;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Dashboard.Queries;

public sealed record GetDashboardOverviewQuery(Guid StoreId, string Range)
    : IQuery<Result<DashboardOverviewDto>>;

public sealed class GetDashboardOverviewQueryHandler
    : IQueryHandler<GetDashboardOverviewQuery, Result<DashboardOverviewDto>>
{
    private readonly IDashboardReader _dashboard;

    public GetDashboardOverviewQueryHandler(IDashboardReader dashboard) => _dashboard = dashboard;

    public async Task<Result<DashboardOverviewDto>> HandleAsync(
        GetDashboardOverviewQuery query,
        CancellationToken cancellationToken)
    {
        var range = DashboardRange.Normalize(query.Range);
        var overview = await _dashboard.GetOverviewAsync(
            query.StoreId, range, cancellationToken);

        return Result<DashboardOverviewDto>.Success(overview);
    }
}
