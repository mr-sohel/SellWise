using Cortex.Mediator.Queries;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Settings.Queries;

public sealed record GetProfileQuery(string UserId, Guid StoreId, string Role)
    : IQuery<Result<ProfileDto>>;

public sealed class GetProfileQueryHandler
    : IQueryHandler<GetProfileQuery, Result<ProfileDto>> {
    private readonly IIdentityService _identity;
    private readonly IApplicationUnitOfWork _uow;

    public GetProfileQueryHandler(IIdentityService identity, IApplicationUnitOfWork uow) {
        _identity = identity;
        _uow = uow;
    }

    public async Task<Result<ProfileDto>> Handle(
        GetProfileQuery query,
        CancellationToken cancellationToken) {
        var user = await _identity.GetUserAsync(query.UserId, cancellationToken);
        if (user == null)
            return Result<ProfileDto>.Failure(Error.NotFound("User not found."));

        var storeName = await _uow.Stores.GetNameAsync(query.StoreId, cancellationToken);

        return Result<ProfileDto>.Success(new ProfileDto(
            user.Email,
            storeName ?? string.Empty,
            user.DisplayName ?? string.Empty,
            query.Role));
    }
}
