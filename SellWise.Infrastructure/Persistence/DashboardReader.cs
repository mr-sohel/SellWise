using Microsoft.EntityFrameworkCore;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Features.Dashboard;
using SellWise.Domain.Orders;

namespace SellWise.Infrastructure.Persistence;

/// <summary>Cross-aggregate read model behind the owner dashboard.</summary>
public sealed class DashboardReader : IDashboardReader
{
    private readonly AppDbContext _db;

    public DashboardReader(AppDbContext db) => _db = db;

    public async Task<DashboardOverviewDto> GetOverviewAsync(
        Guid storeId,
        string range,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var startDate = GetRangeStart(range, now);

        var sales = _db.Orders.AsNoTracking()
            .Where(o => o.StoreId == storeId
                && o.Status != OrderStatus.Cancelled
                && o.Status != OrderStatus.Returned
                && o.OrderDate >= startDate);

        var totalRevenue = await sales.SumAsync(o => o.Total, cancellationToken);
        var orderCount = await sales.CountAsync(cancellationToken);

        var revenueTrend = (await sales
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new { Date = g.Key, Revenue = g.Sum(o => o.Total) })
                .OrderBy(g => g.Date)
                .ToListAsync(cancellationToken))
            .Select(g => new RevenuePointDto(g.Date, g.Revenue))
            .ToList();

        var soldItems = _db.OrderItems.AsNoTracking()
            .Where(oi => oi.Order.StoreId == storeId
                && oi.Order.Status != OrderStatus.Cancelled
                && oi.Order.Status != OrderStatus.Returned
                && oi.Order.OrderDate >= startDate);

        var itemRevenue = await soldItems.SumAsync(oi => oi.Quantity * oi.UnitPrice, cancellationToken);

        var categorySales = (await soldItems
                .Where(oi => oi.Product != null)
                .GroupBy(oi => oi.Product!.Category)
                .Select(g => new
                {
                    Category = g.Key,
                    Revenue = g.Sum(oi => oi.Quantity * oi.UnitPrice)
                })
                .ToListAsync(cancellationToken))
            .Select(g => new CategorySalesPointDto(
                string.IsNullOrEmpty(g.Category) ? "Other" : g.Category,
                g.Revenue,
                itemRevenue > 0 ? (double)Math.Round(g.Revenue / itemRevenue * 100, 1) : 0))
            .OrderByDescending(c => c.Revenue)
            .ToList();

        var topPerformers = (await soldItems
                .GroupBy(oi => oi.ProductName)
                .Select(g => new
                {
                    ProductName = g.Key,
                    Revenue = g.Sum(oi => oi.Quantity * oi.UnitPrice)
                })
                .OrderByDescending(p => p.Revenue)
                .Take(50)
                .ToListAsync(cancellationToken))
            .Select((p, index) => new ProductPerformancePointDto(p.ProductName, p.Revenue, index + 1))
            .ToList();

        var lowestStock = await _db.Products.AsNoTracking()
            .Where(p => p.StoreId == storeId && p.IsActive)
            .OrderBy(p => p.StockQuantity)
            .Take(50)
            .Select(p => new { p.Id, p.Name, p.StockQuantity, p.LowStockThreshold, p.SellingPrice, p.Unit })
            .ToListAsync(cancellationToken);

        var needsAttention = lowestStock
            .Select((p, index) => new ProductAttentionPointDto(
                p.Id,
                p.Name,
                p.StockQuantity,
                p.LowStockThreshold,
                p.SellingPrice * p.StockQuantity,
                index + 1,
                string.IsNullOrWhiteSpace(p.Unit) ? "pcs" : p.Unit,
                Math.Max(10, p.LowStockThreshold * 2 - p.StockQuantity)))
            .ToList();

        return new DashboardOverviewDto(
            totalRevenue,
            orderCount,
            orderCount > 0 ? totalRevenue / orderCount : 0,
            await CalculateRevenueGrowthAsync(storeId, totalRevenue, startDate, now, cancellationToken),
            await _db.Products.CountAsync(
                p => p.StoreId == storeId && p.IsActive && p.StockQuantity <= p.LowStockThreshold,
                cancellationToken),
            revenueTrend,
            categorySales,
            topPerformers,
            needsAttention);
    }

    private async Task<decimal> CalculateRevenueGrowthAsync(
        Guid storeId,
        decimal currentTotal,
        DateTime startDate,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var periodDays = (now - startDate).Days;
        if (periodDays <= 0)
            return 0;

        var previousStart = startDate.AddDays(-periodDays);
        var previousTotal = await _db.Orders.AsNoTracking()
            .Where(o => o.StoreId == storeId
                && o.Status != OrderStatus.Cancelled
                && o.Status != OrderStatus.Returned
                && o.OrderDate >= previousStart
                && o.OrderDate < startDate)
            .SumAsync(o => o.Total, cancellationToken);

        if (previousTotal == 0)
            return currentTotal > 0 ? 100 : 0;

        return Math.Round((currentTotal - previousTotal) / previousTotal * 100, 1);
    }

    private static DateTime GetRangeStart(string range, DateTime now) => range switch
    {
        "7d" => now.AddDays(-7),
        "15d" => now.AddDays(-15),
        "30d" => now.AddDays(-30),
        "90d" => now.AddDays(-90),
        "1y" => now.AddYears(-1),
        _ => now.AddDays(-30)
    };
}
