using SellWise.Application.Features.Dashboard;

namespace SellWise.Application.Common.Interfaces;

/// <summary>Cross-aggregate dashboard projections (sales, products, categories).</summary>
public interface IDashboardReader
{
    Task<DashboardOverviewDto> GetOverviewAsync(
        Guid storeId,
        string range,
        CancellationToken cancellationToken = default);
}
