using Microsoft.EntityFrameworkCore;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Features.Alerts;
using SellWise.Domain.Alerts;
using SellWise.Domain.Entities;

namespace SellWise.Infrastructure.Persistence.Repositories;

public sealed class AlertRepository : IAlertRepository
{
    private readonly AppDbContext _db;

    public AlertRepository(AppDbContext db) => _db = db;

    public void Add(InventoryAlert alert) => _db.Alerts.Add(alert);

    public void RemoveRange(IEnumerable<InventoryAlert> alerts) => _db.Alerts.RemoveRange(alerts);

    public async Task<IReadOnlyList<AlertDto>> GetActiveAsync(
        Guid storeId,
        bool unreadOnly,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Alerts.AsNoTracking()
            .Where(a => a.StoreId == storeId && a.Type == AlertTypes.LowStock);

        if (unreadOnly)
            query = query.Where(a => !a.IsRead);

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AlertDto(
                a.Id,
                a.ProductId,
                a.Product.Name,
                a.Type,
                a.Message,
                a.Severity,
                a.IsRead,
                a.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountUnreadAsync(Guid storeId, CancellationToken cancellationToken = default) =>
        _db.Alerts.CountAsync(a => a.StoreId == storeId && !a.IsRead, cancellationToken);

    public async Task<IReadOnlyList<InventoryAlert>> GetLowStockAlertsAsync(
        Guid storeId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Alerts
            .Where(a => a.StoreId == storeId && a.Type == AlertTypes.LowStock)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<InventoryAlert>> GetAlertsForRemovalAsync(
        Guid storeId,
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default)
    {
        return await _db.Alerts
            .Where(a => a.StoreId == storeId
                && (productIds.Contains(a.ProductId) || a.Type.Contains("Resolved")))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> MarkReadAsync(
        Guid storeId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var rows = await _db.Alerts
            .Where(a => a.Id == id && a.StoreId == storeId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.IsRead, true), cancellationToken);

        return rows > 0;
    }

    public Task MarkAllReadAsync(Guid storeId, CancellationToken cancellationToken = default) =>
        _db.Alerts
            .Where(a => a.StoreId == storeId && !a.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.IsRead, true), cancellationToken);

    public Task DeleteForProductAsync(
        Guid storeId,
        Guid productId,
        CancellationToken cancellationToken = default) =>
        _db.Alerts
            .Where(a => a.StoreId == storeId && a.ProductId == productId)
            .ExecuteDeleteAsync(cancellationToken);
}
