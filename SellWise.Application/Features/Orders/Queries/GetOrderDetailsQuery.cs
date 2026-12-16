using Cortex.Mediator.Queries;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Orders.Queries;

public sealed record GetOrderDetailsQuery(Guid StoreId, Guid OrderId)
    : IQuery<Result<OrderDetailsDto>>;

public sealed class GetOrderDetailsQueryHandler
    : IQueryHandler<GetOrderDetailsQuery, Result<OrderDetailsDto>>
{
    private readonly IUnitOfWork _uow;

    public GetOrderDetailsQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<OrderDetailsDto>> HandleAsync(
        GetOrderDetailsQuery query,
        CancellationToken cancellationToken)
    {
        var details = await _uow.Orders.GetDetailsAsync(
            query.StoreId, query.OrderId, cancellationToken);

        return details == null
            ? Result<OrderDetailsDto>.Failure(Error.NotFound("Order not found."))
            : Result<OrderDetailsDto>.Success(details);
    }
}
