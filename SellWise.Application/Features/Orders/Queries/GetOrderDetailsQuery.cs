using Cortex.Mediator.Queries;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Orders.Queries;

public sealed record GetOrderDetailsQuery(Guid StoreId, Guid OrderId)
    : IQuery<Result<OrderDetailsDto>>;

public sealed class GetOrderDetailsQueryHandler
    : IQueryHandler<GetOrderDetailsQuery, Result<OrderDetailsDto>> {
    private readonly IApplicationUnitOfWork _uow;

    public GetOrderDetailsQueryHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result<OrderDetailsDto>> Handle(
        GetOrderDetailsQuery query,
        CancellationToken cancellationToken) {
        var details = await _uow.Orders.GetDetailsAsync(
            query.StoreId, query.OrderId, cancellationToken);

        return details == null
            ? Result<OrderDetailsDto>.Failure(Error.NotFound("Order not found."))
            : Result<OrderDetailsDto>.Success(details);
    }
}
