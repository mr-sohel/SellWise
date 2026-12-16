using MediatR;
using SellWise.Web.Services;
using SellWise.Web.ViewModels.Order;

namespace SellWise.Web.Application.Orders;

/// <summary>
/// Write side (command): place an order. Returns an error message, or <c>null</c> on success —
/// the same contract as <see cref="IOrderService.CreateOrderAsync"/>, whose transactional and
/// concurrency rules (atomic stock decrement, idempotency key) are unchanged.
/// </summary>
public sealed record CreateOrderCommand(Guid StoreId, OrderFormViewModel Model, string? SalespersonName)
    : IRequest<string?>;

public sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, string?>
{
    private readonly IOrderService _orders;

    public CreateOrderCommandHandler(IOrderService orders) => _orders = orders;

    public Task<string?> Handle(CreateOrderCommand request, CancellationToken cancellationToken) =>
        _orders.CreateOrderAsync(request.StoreId, request.Model, request.SalespersonName);
}
