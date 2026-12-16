using Cortex.Mediator.Queries;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Orders.Queries;

/// <summary>The display name stored on an order (owner name, falling back to the user name).</summary>
public sealed record GetSalespersonNameQuery(string UserId)
    : IQuery<Result<string?>>;

public sealed class GetSalespersonNameQueryHandler
    : IQueryHandler<GetSalespersonNameQuery, Result<string?>> {
    private readonly IIdentityService _identity;

    public GetSalespersonNameQueryHandler(IIdentityService identity) => _identity = identity;

    public async Task<Result<string?>> Handle(
        GetSalespersonNameQuery query,
        CancellationToken cancellationToken) {
        var name = await _identity.GetDisplayNameAsync(query.UserId, cancellationToken);
        return Result<string?>.Success(name);
    }
}
