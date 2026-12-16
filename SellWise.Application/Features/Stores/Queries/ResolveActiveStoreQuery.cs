using Cortex.Mediator.Queries;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Stores.Queries;

/// <summary>
/// Resolves the store the current request is working in. Falls back to the user's first store
/// when the session expired, so a valid login cookie does not bounce the user to /Login.
/// </summary>
public sealed record ResolveActiveStoreQuery(string UserId, Guid? PreferredStoreId)
    : IQuery<Result<ActiveStoreDto?>>;

public sealed class ResolveActiveStoreQueryHandler
    : IQueryHandler<ResolveActiveStoreQuery, Result<ActiveStoreDto?>>
{
    private readonly IUnitOfWork _uow;

    public ResolveActiveStoreQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<ActiveStoreDto?>> HandleAsync(
        ResolveActiveStoreQuery query,
        CancellationToken cancellationToken)
    {
        if (query.PreferredStoreId.HasValue)
        {
            var preferred = await _uow.Stores.GetMembershipAsync(
                query.UserId, query.PreferredStoreId.Value, cancellationToken);

            if (preferred != null)
                return Result<ActiveStoreDto?>.Success(
                    new ActiveStoreDto(preferred.StoreId, preferred.Role));
        }

        var fallback = await _uow.Stores.GetFirstMembershipAsync(
            query.UserId, cancellationToken);

        return Result<ActiveStoreDto?>.Success(
            fallback == null ? null : new ActiveStoreDto(fallback.StoreId, fallback.Role));
    }
}
