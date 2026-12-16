using Microsoft.EntityFrameworkCore;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Features.Stores;
using SellWise.Domain.Entities;
using SellWise.Domain.Security;

namespace SellWise.Infrastructure.Persistence.Repositories;

public sealed class StoreRepository : IStoreRepository
{
    private readonly AppDbContext _db;

    public StoreRepository(AppDbContext db) => _db = db;

    public void Add(Store store) => _db.Stores.Add(store);

    public void AddMember(StoreMember member) => _db.StoreMembers.Add(member);

    public Task<StoreMember?> GetMembershipAsync(
        string userId,
        Guid storeId,
        CancellationToken cancellationToken = default) =>
        _db.StoreMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.StoreId == storeId && m.UserId == userId, cancellationToken);

    public Task<StoreMember?> GetFirstMembershipAsync(
        string userId,
        CancellationToken cancellationToken = default) =>
        _db.StoreMembers.AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<StoreOptionDto>> GetMembershipsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await _db.StoreMembers.AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new StoreOptionDto(m.StoreId, m.Store.Name))
            .ToListAsync(cancellationToken);
    }

    public Task<string?> GetNameAsync(Guid storeId, CancellationToken cancellationToken = default) =>
        _db.Stores.AsNoTracking()
            .Where(s => s.Id == storeId)
            .Select(s => s.Name)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> UpdateNameAsync(
        Guid storeId,
        string name,
        CancellationToken cancellationToken = default)
    {
        var rows = await _db.Stores
            .Where(s => s.Id == storeId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.Name, name), cancellationToken);

        return rows > 0;
    }

    public Task<bool> IsOwnerAsync(string userId, CancellationToken cancellationToken = default) =>
        _db.StoreMembers.AnyAsync(
            m => m.UserId == userId && m.Role == StoreRoles.Owner,
            cancellationToken);

    public Task<bool> ExistsMemberAsync(
        Guid storeId,
        string userId,
        CancellationToken cancellationToken = default) =>
        _db.StoreMembers.AnyAsync(
            m => m.StoreId == storeId && m.UserId == userId,
            cancellationToken);

    public Task<int> RemoveMemberAsync(
        Guid storeId,
        string userId,
        CancellationToken cancellationToken = default) =>
        _db.StoreMembers
            .Where(m => m.StoreId == storeId && m.UserId == userId && m.Role != StoreRoles.Owner)
            .ExecuteDeleteAsync(cancellationToken);
}
