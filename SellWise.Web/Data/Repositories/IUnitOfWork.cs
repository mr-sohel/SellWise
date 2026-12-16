using SellWise.Web.Models;

namespace SellWise.Web.Data.Repositories;

/// <summary>
/// Unit of Work over <see cref="AppDbContext"/>: the repositories only stage changes, and one
/// <see cref="SaveChangesAsync"/> call commits them together.
///
/// Applied where plain CRUD is enough (see <c>CustomerService</c>). The order/product services
/// deliberately stay on <see cref="AppDbContext"/> directly: they rely on atomic
/// <c>ExecuteUpdateAsync</c> statements and explicit transactions, which a generic repository
/// would only obscure. For those paths the DbContext itself is the unit of work.
/// </summary>
public interface IUnitOfWork
{
    IRepository<Product> Products { get; }
    IRepository<Customer> Customers { get; }
    IRepository<Order> Orders { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
