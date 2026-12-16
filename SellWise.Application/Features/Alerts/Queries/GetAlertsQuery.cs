using Cortex.Mediator.Queries;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Alerts.Queries;

public sealed record GetAlertsQuery(Guid StoreId, bool UnreadOnly)
    : IQuery<Result<IReadOnlyList<AlertDto>>>;

public sealed class GetAlertsQueryHandler
    : IQueryHandler<GetAlertsQuery, Result<IReadOnlyList<AlertDto>>>
{
    private readonly IUnitOfWork _uow;

    public GetAlertsQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<IReadOnlyList<AlertDto>>> HandleAsync(
        GetAlertsQuery query,
        CancellationToken cancellationToken)
    {
        var alerts = await _uow.Alerts.GetActiveAsync(
            query.StoreId, query.UnreadOnly, cancellationToken);

        return Result<IReadOnlyList<AlertDto>>.Success(alerts);
    }
}
