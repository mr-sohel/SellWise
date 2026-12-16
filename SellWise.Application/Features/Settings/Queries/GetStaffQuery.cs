using Cortex.Mediator.Queries;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Settings.Queries;

public sealed record GetStaffQuery(Guid StoreId)
    : IQuery<Result<IReadOnlyList<StaffMemberDto>>>;

public sealed class GetStaffQueryHandler
    : IQueryHandler<GetStaffQuery, Result<IReadOnlyList<StaffMemberDto>>>
{
    private readonly IIdentityService _identity;

    public GetStaffQueryHandler(IIdentityService identity) => _identity = identity;

    public async Task<Result<IReadOnlyList<StaffMemberDto>>> HandleAsync(
        GetStaffQuery query,
        CancellationToken cancellationToken)
    {
        var staff = await _identity.GetStaffAsync(query.StoreId, cancellationToken);
        return Result<IReadOnlyList<StaffMemberDto>>.Success(staff);
    }
}
