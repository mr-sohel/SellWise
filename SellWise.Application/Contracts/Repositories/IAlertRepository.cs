using SellWise.Application.Features.Alerts;
using SellWise.Domain.Contracts;
using SellWise.Domain.Entities;

namespace SellWise.Application.Contracts.Repositories;

public interface IAlertRepository : IRepository<InventoryAlert, Guid> {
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

    Task DeleteForProductAsync(
        Guid storeId,
        Guid productId,
        CancellationToken cancellationToken = default);
}
