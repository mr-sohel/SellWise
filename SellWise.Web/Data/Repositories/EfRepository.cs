using Microsoft.EntityFrameworkCore;

namespace SellWise.Web.Data.Repositories;

public sealed class EfRepository<T> : IRepository<T> where T : class
{
    private readonly DbSet<T> _set;

    public EfRepository(AppDbContext db) => _set = db.Set<T>();

    public IQueryable<T> Query => _set;

    public void Add(T entity) => _set.Add(entity);

    public void AddRange(IEnumerable<T> entities) => _set.AddRange(entities);

    public void Remove(T entity) => _set.Remove(entity);
}
