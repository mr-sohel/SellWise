using SellWise.Application.Contracts.Repositories;
using SellWise.Domain.Contracts;

namespace SellWise.Application.Contracts;

/// <summary>
/// Application-level unit of work: the Domain save contract plus the aggregate repositories
/// and explicit transaction control.
/// </summary>
public interface IApplicationUnitOfWork : IUnitOfWork {
    IProductRepository Products { get; }
    IOrderRepository Orders { get; }
    ICustomerRepository Customers { get; }
    IAlertRepository Alerts { get; }
    IStoreRepository Stores { get; }
    IStockMovementRepository StockMovements { get; }

    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Detaches tracked entities after a failed save so the request can continue safely.</summary>
    void ClearChanges();
}

public interface IUnitOfWorkTransaction : IAsyncDisposable {
    Task CommitAsync(CancellationToken cancellationToken = default);

    Task RollbackAsync(CancellationToken cancellationToken = default);
}
