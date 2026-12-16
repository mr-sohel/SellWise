using SellWise.Application.Features.Stores;
using SellWise.Domain.Entities;

namespace SellWise.Application.Common.Interfaces;

/// <summary>Reads and writes for the Store aggregate, including memberships.</summary>
public interface IStoreRepository
{
    void Add(Store store);

    void AddMember(StoreMember member);

    Task<StoreMember?> GetMembershipAsync(
        string userId,
        Guid storeId,
        CancellationToken cancellationToken = default);

    Task<StoreMember?> GetFirstMembershipAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StoreOptionDto>> GetMembershipsAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<string?> GetNameAsync(Guid storeId, CancellationToken cancellationToken = default);

    Task<bool> UpdateNameAsync(Guid storeId, string name, CancellationToken cancellationToken = default);

    Task<bool> IsOwnerAsync(string userId, CancellationToken cancellationToken = default);

    Task<bool> ExistsMemberAsync(Guid storeId, string userId, CancellationToken cancellationToken = default);

    Task<int> RemoveMemberAsync(Guid storeId, string userId, CancellationToken cancellationToken = default);
}
