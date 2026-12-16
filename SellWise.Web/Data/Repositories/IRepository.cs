namespace SellWise.Web.Data.Repositories;

/// <summary>
/// Generic read/write access to one entity set. <see cref="Query"/> is exposed as
/// <see cref="IQueryable{T}"/> on purpose: callers compose their own LINQ (including the
/// mandatory <c>StoreId</c> filter — there are deliberately no EF global query filters in
/// this app) instead of going through a fixed set of finder methods.
/// </summary>
public interface IRepository<T> where T : class
{
    IQueryable<T> Query { get; }

    void Add(T entity);

    void AddRange(IEnumerable<T> entities);

    void Remove(T entity);
}
