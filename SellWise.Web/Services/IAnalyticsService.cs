using SellWise.Web.ViewModels.Dashboard;

namespace SellWise.Web.Services;

public interface IAnalyticsService
{
    Task<DashboardViewModel> GetOverview(Guid storeId, string range);
}
