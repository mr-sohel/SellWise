using Microsoft.EntityFrameworkCore;
using SellWise.Application.Common.Exceptions;
using SellWise.Domain.Contracts;

namespace SellWise.Infrastructure.Data;

public abstract class UnitOfWork : IUnitOfWork {
    private readonly AppDbContext _db;

    protected UnitOfWork(AppDbContext db) => _db = db;

    public void Save() => _db.SaveChanges();

    public async Task SaveAsync(CancellationToken cancellationToken) {
        try {
            await _db.SaveChangesAsync(cancellationToken);
        } catch (DbUpdateException ex) {
            // Translate EF/SQL exceptions into an Application-layer exception.
            throw new PersistenceException("A database conflict occurred while saving changes.", ex);
        }
    }
}
