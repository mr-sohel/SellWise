namespace SellWise.Application.Common.Interfaces;

/// <summary>
/// One unit of work over the aggregate repositories. Repositories stage changes and
/// <see cref="SaveChangesAsync"/> commits them together; atomic UPDATE operations run immediately.
/// </summary>
public interface IUnitOfWork
{
    IProductRepository Products { get; }
    IOrderRepository Orders { get; }
    ICustomerRepository Customers { get; }
    IAlertRepository Alerts { get; }
    IStoreRepository Stores { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Detaches tracked entities after a failed save so the request can continue safely.</summary>
    void ClearChanges();
}

public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);

    Task RollbackAsync(CancellationToken cancellationToken = default);
}
