using MediatR;
using SellWise.Web.Services;

namespace SellWise.Web.Application.Orders;

/// <summary>Read side (query): the KPI strip shown above the orders list.</summary>
public sealed record DashboardKpis(decimal TodayRevenue, int TodayOrdersCount, int PendingOrdersCount);

public sealed record GetDashboardKpisQuery(Guid StoreId) : IRequest<DashboardKpis>;

public sealed class GetDashboardKpisQueryHandler : IRequestHandler<GetDashboardKpisQuery, DashboardKpis>
{
    private readonly IOrderService _orders;

    public GetDashboardKpisQueryHandler(IOrderService orders) => _orders = orders;

    public async Task<DashboardKpis> Handle(GetDashboardKpisQuery request, CancellationToken cancellationToken)
    {
        var (todayRevenue, todayOrdersCount, pendingOrdersCount) =
            await _orders.GetDashboardKpisAsync(request.StoreId);
        return new DashboardKpis(todayRevenue, todayOrdersCount, pendingOrdersCount);
    }
}
