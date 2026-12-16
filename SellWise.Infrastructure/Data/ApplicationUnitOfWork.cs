using Microsoft.EntityFrameworkCore.Storage;
using SellWise.Application.Contracts;
using SellWise.Application.Contracts.Repositories;

namespace SellWise.Infrastructure.Data;

public sealed class ApplicationUnitOfWork : UnitOfWork, IApplicationUnitOfWork {
    private readonly AppDbContext _db;

    public ApplicationUnitOfWork(
        AppDbContext context,
        IProductRepository products,
        IOrderRepository orders,
        ICustomerRepository customers,
        IAlertRepository alerts,
        IStoreRepository stores,
        IStockMovementRepository stockMovements) : base(context) {
        _db = context;
        Products = products;
        Orders = orders;
        Customers = customers;
        Alerts = alerts;
        Stores = stores;
        StockMovements = stockMovements;
    }

    public IProductRepository Products { get; }
    public IOrderRepository Orders { get; }
    public ICustomerRepository Customers { get; }
    public IAlertRepository Alerts { get; }
    public IStoreRepository Stores { get; }
    public IStockMovementRepository StockMovements { get; }

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default) {
        var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        return new UnitOfWorkTransaction(transaction);
    }

    public void ClearChanges() => _db.ChangeTracker.Clear();

    private sealed class UnitOfWorkTransaction : IUnitOfWorkTransaction {
        private readonly IDbContextTransaction _transaction;

        public UnitOfWorkTransaction(IDbContextTransaction transaction) => _transaction = transaction;

        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            _transaction.CommitAsync(cancellationToken);

        public Task RollbackAsync(CancellationToken cancellationToken = default) =>
            _transaction.RollbackAsync(cancellationToken);

        public ValueTask DisposeAsync() => _transaction.DisposeAsync();
    }
}
