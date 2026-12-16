using MediatR;
using SellWise.Web.Services;

namespace SellWise.Web.Application.Orders;

/// <summary>
/// Write side (command): move an order to a new status. Returns an error message, or
/// <c>null</c> on success. The state machine and compare-and-swap update stay in
/// <see cref="IOrderService.ChangeOrderStatusAsync"/>.
/// </summary>
public sealed record ChangeOrderStatusCommand(Guid OrderId, Guid StoreId, string NewStatus) : IRequest<string?>;

public sealed class ChangeOrderStatusCommandHandler : IRequestHandler<ChangeOrderStatusCommand, string?>
{
    private readonly IOrderService _orders;

    public ChangeOrderStatusCommandHandler(IOrderService orders) => _orders = orders;

    public Task<string?> Handle(ChangeOrderStatusCommand request, CancellationToken cancellationToken) =>
        _orders.ChangeOrderStatusAsync(request.OrderId, request.StoreId, request.NewStatus);
}
