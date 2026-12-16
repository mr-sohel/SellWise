using SellWise.Web.Models;

namespace SellWise.Web.Data.Repositories;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public EfUnitOfWork(AppDbContext db)
    {
        _db = db;
        Products = new EfRepository<Product>(db);
        Customers = new EfRepository<Customer>(db);
        Orders = new EfRepository<Order>(db);
    }

    public IRepository<Product> Products { get; }
    public IRepository<Customer> Customers { get; }
    public IRepository<Order> Orders { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
