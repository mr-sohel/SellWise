namespace SellWise.Web.Services;

/// <summary>Order count and revenue for one store since a point in time.</summary>
public sealed record SalesSummary(int TotalOrders, decimal TotalRevenue);

public interface ISalesReportService
{
    /// <summary>Totals excluding cancelled/returned orders (see <c>OrderStatus.CountsAsSale</c>).</summary>
    Task<SalesSummary> GetSummaryAsync(Guid storeId, DateTime since, CancellationToken cancellationToken = default);
}
