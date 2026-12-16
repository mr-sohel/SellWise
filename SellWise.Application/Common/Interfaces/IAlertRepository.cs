using SellWise.Application.Features.Alerts;
using SellWise.Domain.Entities;

namespace SellWise.Application.Common.Interfaces;

/// <summary>Reads and writes for the InventoryAlert aggregate.</summary>
public interface IAlertRepository
{
    void Add(InventoryAlert alert);

    void RemoveRange(IEnumerable<InventoryAlert> alerts);

    Task<IReadOnlyList<AlertDto>> GetActiveAsync(
        Guid storeId,
        bool unreadOnly,
        CancellationToken cancellationToken = default);

    Task<int> CountUnreadAsync(Guid storeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryAlert>> GetLowStockAlertsAsync(
        Guid storeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryAlert>> GetAlertsForRemovalAsync(
        Guid storeId,
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default);

    Task<bool> MarkReadAsync(Guid storeId, Guid id, CancellationToken cancellationToken = default);

    Task MarkAllReadAsync(Guid storeId, CancellationToken cancellationToken = default);

    /// <summary>Removes every alert for one product (used after a restock makes it healthy).</summary>
    Task DeleteForProductAsync(
        Guid storeId,
        Guid productId,
        CancellationToken cancellationToken = default);
}
