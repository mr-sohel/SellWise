using Microsoft.EntityFrameworkCore;
using SellWise.Domain.Contracts;
using System.Linq.Expressions;

namespace SellWise.Infrastructure.Data.Repositories;

/// <summary>
/// Generic EF Core repository for one aggregate root. Aggregate-specific repositories inherit
/// this and add their store-scoped queries and atomic UPDATE operations.
/// </summary>
public abstract class Repository<TAggregateRoot, TKey> : IRepository<TAggregateRoot, TKey>
    where TAggregateRoot : class, IAggregateRoot<TKey>
    where TKey : IComparable<TKey> {
    protected readonly AppDbContext Context;
    protected readonly DbSet<TAggregateRoot> Set;

    protected Repository(AppDbContext context) {
        Context = context;
        Set = context.Set<TAggregateRoot>();
    }

    public virtual void Add(TAggregateRoot entity) => Set.Add(entity);

    public virtual async Task AddAsync(TAggregateRoot entity, CancellationToken cancellationToken) =>
        await Set.AddAsync(entity, cancellationToken);

    public virtual void Edit(TAggregateRoot entityToUpdate) {
        if (!Set.Local.Any(x => x == entityToUpdate)) {
            Set.Attach(entityToUpdate);
            Context.Entry(entityToUpdate).State = EntityState.Modified;
        }
    }

    public virtual Task EditAsync(TAggregateRoot entityToUpdate, CancellationToken cancellationToken) {
        Edit(entityToUpdate);
        return Task.CompletedTask;
    }

    public virtual IList<TAggregateRoot> GetAll() => Set.ToList();

    public virtual async Task<IList<TAggregateRoot>> GetAllAsync(CancellationToken cancellationToken) =>
        await Set.ToListAsync(cancellationToken);

    public virtual TAggregateRoot? GetById(TKey id) => Set.Find(id);

    public virtual async Task<TAggregateRoot?> GetByIdAsync(TKey id, CancellationToken cancellationToken) =>
        await Set.FindAsync(new object?[] { id }, cancellationToken);

    public virtual int GetCount(Expression<Func<TAggregateRoot, bool>>? filter = null) =>
        filter == null ? Set.Count() : Set.Count(filter);

    public virtual async Task<int> GetCountAsync(
        Expression<Func<TAggregateRoot, bool>>? filter = null,
        CancellationToken cancellationToken = default) =>
        filter == null
            ? await Set.CountAsync(cancellationToken)
            : await Set.CountAsync(filter, cancellationToken);

    public virtual void Remove(Expression<Func<TAggregateRoot, bool>> filter) =>
        Set.RemoveRange(Set.Where(filter));

    public virtual void Remove(TAggregateRoot entityToDelete) {
        if (Context.Entry(entityToDelete).State == EntityState.Detached)
            Set.Attach(entityToDelete);

        Set.Remove(entityToDelete);
    }

    public virtual void Remove(TKey id) {
        var entity = Set.Find(id);
        if (entity != null)
            Remove(entity);
    }

    public virtual void Update(TAggregateRoot entity) => Set.Update(entity);

    public virtual async Task RemoveAsync(
        Expression<Func<TAggregateRoot, bool>>? filter,
        CancellationToken cancellationToken) {
        Expression<Func<TAggregateRoot, bool>> predicate = filter ?? (_ => true);
        var entities = await Set.Where(predicate).ToListAsync(cancellationToken);
        Set.RemoveRange(entities);
    }

    public virtual Task RemoveAsync(TAggregateRoot entityToDelete, CancellationToken cancellationToken) {
        Remove(entityToDelete);
        return Task.CompletedTask;
    }

    public virtual async Task RemoveAsync(TKey id, CancellationToken cancellationToken) {
        var entity = await Set.FindAsync(new object?[] { id }, cancellationToken);
        if (entity != null)
            Remove(entity);
    }
}
