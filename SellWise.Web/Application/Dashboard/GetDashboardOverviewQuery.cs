using MediatR;
using SellWise.Web.Services;
using SellWise.Web.ViewModels.Dashboard;

namespace SellWise.Web.Application.Dashboard;

/// <summary>Read side (query): the owner dashboard overview for an allow-listed range.</summary>
public sealed record GetDashboardOverviewQuery(Guid StoreId, string Range) : IRequest<DashboardViewModel>;

public sealed class GetDashboardOverviewQueryHandler : IRequestHandler<GetDashboardOverviewQuery, DashboardViewModel>
{
    private readonly IAnalyticsService _analytics;

    public GetDashboardOverviewQueryHandler(IAnalyticsService analytics) => _analytics = analytics;

    public Task<DashboardViewModel> Handle(GetDashboardOverviewQuery request, CancellationToken cancellationToken) =>
        _analytics.GetOverview(request.StoreId, request.Range);
}
