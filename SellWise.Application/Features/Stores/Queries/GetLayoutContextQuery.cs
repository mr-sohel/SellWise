using Cortex.Mediator.Queries;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Stores.Queries;

/// <summary>Data the shared layout needs: the store switcher and the unread-alert badge.</summary>
public sealed record GetLayoutContextQuery(string UserId, Guid ActiveStoreId)
    : IQuery<Result<LayoutContextDto>>;

public sealed class GetLayoutContextQueryHandler
    : IQueryHandler<GetLayoutContextQuery, Result<LayoutContextDto>>
{
    private readonly IUnitOfWork _uow;

    public GetLayoutContextQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<LayoutContextDto>> HandleAsync(
        GetLayoutContextQuery query,
        CancellationToken cancellationToken)
    {
        var stores = await _uow.Stores.GetMembershipsAsync(query.UserId, cancellationToken);
        var unread = await _uow.Alerts.CountUnreadAsync(query.ActiveStoreId, cancellationToken);

        return Result<LayoutContextDto>.Success(new LayoutContextDto(stores, unread));
    }
}
