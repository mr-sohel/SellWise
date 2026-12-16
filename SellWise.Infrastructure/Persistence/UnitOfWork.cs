using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SellWise.Application.Common.Exceptions;
using SellWise.Application.Common.Interfaces;

namespace SellWise.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public UnitOfWork(AppDbContext db)
    {
        _db = db;
        Products = new Repositories.ProductRepository(db);
        Orders = new Repositories.OrderRepository(db);
        Customers = new Repositories.CustomerRepository(db);
        Alerts = new Repositories.AlertRepository(db);
        Stores = new Repositories.StoreRepository(db);
    }

    public IProductRepository Products { get; }
    public IOrderRepository Orders { get; }
    public ICustomerRepository Customers { get; }
    public IAlertRepository Alerts { get; }
    public IStoreRepository Stores { get; }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            // Translate EF/SQL exceptions into an Application-layer exception. The order handler
            // uses this to recognise a duplicate idempotency key; the alert scan ignores it.
            throw new PersistenceException("A database conflict occurred while saving changes.", ex);
        }
    }

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        return new UnitOfWorkTransaction(transaction);
    }

    public void ClearChanges() => _db.ChangeTracker.Clear();

    private sealed class UnitOfWorkTransaction : IUnitOfWorkTransaction
    {
        private readonly IDbContextTransaction _transaction;

        public UnitOfWorkTransaction(IDbContextTransaction transaction) => _transaction = transaction;

        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            _transaction.CommitAsync(cancellationToken);

        public Task RollbackAsync(CancellationToken cancellationToken = default) =>
            _transaction.RollbackAsync(cancellationToken);

        public ValueTask DisposeAsync() => _transaction.DisposeAsync();
    }
}
