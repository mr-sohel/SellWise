using Microsoft.EntityFrameworkCore;
using SellWise.Application.Contracts;
using SellWise.Application.Features.Reports;
using SellWise.Domain.Orders;

namespace SellWise.Infrastructure.Data;

/// <summary>
/// Profit and inventory aggregates. The rows are narrowed in SQL and totalled in memory so the
/// money math stays decimal on every provider (SQLite cannot SUM decimals).
/// </summary>
public sealed class ProfitReportReader : IProfitReportReader {
    private const int MaxDeadStockRows = 10;

    private readonly AppDbContext _db;

    public ProfitReportReader(AppDbContext db) => _db = db;

    public async Task<ProfitReportDto> GetAsync(
        Guid storeId,
        DateTime since,
        int days,
        CancellationToken cancellationToken = default) {
        var soldItems = await _db.OrderItems.AsNoTracking()
            .Where(oi => oi.Order.StoreId == storeId
                && oi.Order.OrderDate >= since
                && oi.Order.Status != OrderStatus.Cancelled
                && oi.Order.Status != OrderStatus.Returned)
            .Select(oi => new {
                oi.OrderId,
                oi.ProductId,
                oi.ProductName,
                oi.Quantity,
                oi.UnitPrice,
                oi.CostPrice
            })
            .ToListAsync(cancellationToken);

        var products = await _db.Products.AsNoTracking()
            .Where(p => p.StoreId == storeId && p.IsActive)
            .Select(p => new {
                p.Id,
                p.Name,
                p.StockQuantity,
                p.CostPrice,
                p.SellingPrice
            })
            .ToListAsync(cancellationToken);

        var productById = products.ToDictionary(p => p.Id);
        var soldProductIds = soldItems
            .Where(i => i.ProductId.HasValue)
            .Select(i => i.ProductId!.Value)
            .ToHashSet();

        var rows = soldItems
            .GroupBy(i => new { i.ProductId, i.ProductName })
            .Select(group => {
                var revenue = group.Sum(i => i.Quantity * i.UnitPrice);
                var costOfGoodsSold = group.Sum(i => i.Quantity * i.CostPrice);
                var grossProfit = revenue - costOfGoodsSold;

                var stock = 0;
                var stockValueAtCost = 0m;
                if (group.Key.ProductId is Guid productId
                    && productById.TryGetValue(productId, out var product)) {
                    stock = product.StockQuantity;
                    stockValueAtCost = stock * product.CostPrice;
                }

                return new ProductProfitDto(
                    group.Key.ProductName,
                    group.Sum(i => i.Quantity),
                    revenue,
                    costOfGoodsSold,
                    grossProfit,
                    Margin(revenue, grossProfit),
                    stock,
                    stockValueAtCost);
            })
            .OrderByDescending(r => r.Revenue)
            .ToList();

        var revenue = soldItems.Sum(i => i.Quantity * i.UnitPrice);
        var cogs = soldItems.Sum(i => i.Quantity * i.CostPrice);
        var grossProfit = revenue - cogs;
        var orders = soldItems.Select(i => i.OrderId).Distinct().Count();
        var unitsSold = soldItems.Sum(i => i.Quantity);

        var deadStock = products
            .Where(p => p.StockQuantity > 0 && !soldProductIds.Contains(p.Id))
            .Select(p => new DeadStockDto(
                p.Name, p.StockQuantity, p.StockQuantity * p.CostPrice))
            .OrderByDescending(d => d.StockValueAtCost)
            .Take(MaxDeadStockRows)
            .ToList();

        return new ProfitReportDto(
            days,
            since,
            DateTime.UtcNow,
            orders,
            unitsSold,
            revenue,
            cogs,
            grossProfit,
            Margin(revenue, grossProfit),
            products.Sum(p => p.StockQuantity * p.CostPrice),
            products.Sum(p => p.StockQuantity * p.SellingPrice),
            rows,
            deadStock);
    }

    private static decimal Margin(decimal revenue, decimal grossProfit) =>
        revenue == 0m
            ? 0m
            : Math.Round(grossProfit / revenue * 100m, 1, MidpointRounding.AwayFromZero);
}
