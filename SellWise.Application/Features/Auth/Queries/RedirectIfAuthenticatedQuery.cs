using Cortex.Mediator.Queries;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;
using SellWise.Application.Features.Stores;

namespace SellWise.Application.Features.Auth.Queries;

/// <summary>GET /Login and /Signup redirect already-signed-in users to their first store.</summary>
public sealed record RedirectIfAuthenticatedQuery(string UserId)
    : IQuery<Result<AuthSessionDto?>>;

public sealed class RedirectIfAuthenticatedQueryHandler
    : IQueryHandler<RedirectIfAuthenticatedQuery, Result<AuthSessionDto?>> {
    private readonly IApplicationUnitOfWork _uow;

    public RedirectIfAuthenticatedQueryHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result<AuthSessionDto?>> Handle(
        RedirectIfAuthenticatedQuery query,
        CancellationToken cancellationToken) {
        var membership = await _uow.Stores.GetFirstMembershipAsync(
            query.UserId, cancellationToken);

        return Result<AuthSessionDto?>.Success(
            membership == null ? null : new AuthSessionDto(membership.StoreId, membership.Role));
    }
}
