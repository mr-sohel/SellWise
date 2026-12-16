namespace SellWise.Application.Features.Dashboard;

public sealed record DashboardOverviewDto(
    decimal TotalRevenue,
    int TotalOrders,
    decimal AvgOrderValue,
    decimal RevenueGrowth,
    int LowStockCount,
    IReadOnlyList<RevenuePointDto> RevenueTrend,
    IReadOnlyList<CategorySalesPointDto> CategorySales,
    IReadOnlyList<ProductPerformancePointDto> TopPerformers,
    IReadOnlyList<ProductAttentionPointDto> NeedsAttention);

public sealed record RevenuePointDto(DateTime Date, decimal Revenue);

public sealed record CategorySalesPointDto(string Category, decimal Revenue, double Percentage);

public sealed record ProductPerformancePointDto(string ProductName, decimal Revenue, int Rank);

public sealed record ProductAttentionPointDto(
    Guid ProductId,
    string ProductName,
    int Stock,
    int Threshold,
    decimal Revenue,
    int Rank,
    string Unit,
    int SuggestedRestockQty);
