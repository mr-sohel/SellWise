using Microsoft.EntityFrameworkCore;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Application.Features.Orders;
using SellWise.Application.Features.Reports;
using SellWise.Domain.Entities;
using SellWise.Domain.Orders;

namespace SellWise.Infrastructure.Persistence.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _db;

    public OrderRepository(AppDbContext db) => _db = db;

    public void Add(Order order) => _db.Orders.Add(order);

    public Task<Guid?> FindIdByKeyAsync(
        Guid storeId,
        Guid idempotencyKey,
        CancellationToken cancellationToken = default) =>
        _db.Orders.AsNoTracking()
            .Where(o => o.StoreId == storeId && o.IdempotencyKey == idempotencyKey)
            .Select(o => (Guid?)o.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Order?> GetWithItemsAsync(
        Guid storeId,
        Guid orderId,
        CancellationToken cancellationToken = default) =>
        _db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.StoreId == storeId, cancellationToken);

    public async Task<bool> TryChangeStatusAsync(
        Guid storeId,
        Guid orderId,
        string expectedStatus,
        string newStatus,
        CancellationToken cancellationToken = default)
    {
        // Compare-and-swap: only one of two simultaneous cancels can match the old status.
        var rows = await _db.Orders
            .Where(o => o.Id == orderId && o.StoreId == storeId && o.Status == expectedStatus)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(o => o.Status, newStatus)
                .SetProperty(o => o.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        return rows > 0;
    }

    public async Task<PagedResult<OrderListItemDto>> GetPagedAsync(
        Guid storeId,
        string? search,
        string? status,
        string? dateRange,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Orders.AsNoTracking().Where(o => o.StoreId == storeId);
        var today = DateTime.UtcNow.Date;

        query = dateRange switch
        {
            "today" => query.Where(o => o.OrderDate >= today),
            "yesterday" => query.Where(o => o.OrderDate >= today.AddDays(-1) && o.OrderDate < today),
            "week" => query.Where(o => o.OrderDate >= today.AddDays(-7)),
            "month" => query.Where(o => o.OrderDate >= today.AddMonths(-1)),
            _ => query
        };

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(o =>
                o.OrderNumber.Contains(search) ||
                (o.Customer != null && o.Customer.Name.Contains(search)));
        }

        if (!string.IsNullOrEmpty(status) && status != "all")
        {
            var normalized = status.ToLowerInvariant();
            query = query.Where(o => o.Status == normalized);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(o => o.OrderDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderListItemDto(
                o.Id,
                o.OrderNumber,
                o.Customer != null ? o.Customer.Name : null,
                o.Customer != null ? o.Customer.Phone : null,
                o.OrderDate,
                o.Total,
                o.Status,
                o.OrderType,
                o.SalespersonName))
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderListItemDto>(items, total, page, pageSize);
    }

    public Task<OrderDetailsDto?> GetDetailsAsync(
        Guid storeId,
        Guid orderId,
        CancellationToken cancellationToken = default) =>
        _db.Orders.AsNoTracking()
            .Where(o => o.Id == orderId && o.StoreId == storeId)
            .Select(o => new OrderDetailsDto(
                o.Id,
                o.OrderNumber,
                o.Status,
                o.OrderType,
                o.SalespersonName,
                o.OrderDate,
                o.Total,
                o.DeliveryCharge,
                o.Discount,
                o.Notes,
                o.Customer != null ? o.Customer.Name : null,
                o.Customer != null ? o.Customer.Phone : null,
                o.Customer != null ? o.Customer.Email : null,
                o.Customer != null ? o.Customer.Address : null,
                o.Store.Name,
                o.Store.Currency,
                o.Items.Select(i => new OrderDetailItemDto(
                    i.ProductName,
                    i.Quantity,
                    i.UnitPrice,
                    i.Quantity * i.UnitPrice)).ToList()))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<DashboardKpisDto> GetKpisAsync(
        Guid storeId,
        CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;
        var kpis = await _db.Orders.AsNoTracking()
            .Where(o => o.StoreId == storeId)
            .GroupBy(o => 1)
            .Select(g => new
            {
                TodayRevenue = g
                    .Where(o => o.OrderDate >= today
                        && o.Status != OrderStatus.Cancelled
                        && o.Status != OrderStatus.Returned)
                    .Sum(o => o.Total),
                TodayOrdersCount = g.Count(o => o.OrderDate >= today),
                PendingOrdersCount = g.Count(o =>
                    o.Status == OrderStatus.Pending || o.Status == OrderStatus.Processing)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return kpis == null
            ? new DashboardKpisDto(0m, 0, 0)
            : new DashboardKpisDto(kpis.TodayRevenue, kpis.TodayOrdersCount, kpis.PendingOrdersCount);
    }

    public async Task<IReadOnlyList<SalesReportOrderDto>> GetRecentForReportAsync(
        Guid storeId,
        DateTime since,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _db.Orders.AsNoTracking()
            .Where(o => o.StoreId == storeId && o.OrderDate >= since
                && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Returned)
            .OrderByDescending(o => o.OrderDate)
            .Take(take)
            .Select(o => new SalesReportOrderDto(
                o.OrderDate,
                o.Customer != null ? o.Customer.Name : null,
                o.Status,
                o.Total))
            .ToListAsync(cancellationToken);
    }
}
