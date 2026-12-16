using Cortex.Mediator.Commands;
using Microsoft.Extensions.Logging;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Domain.Orders;

namespace SellWise.Application.Features.Orders.Commands;

/// <summary>Write side: move an order to a new status, adjusting stock and customer totals.</summary>
public sealed record ChangeOrderStatusCommand(Guid OrderId, Guid StoreId, string NewStatus)
    : ICommand<Result>;

public sealed class ChangeOrderStatusCommandHandler : ICommandHandler<ChangeOrderStatusCommand, Result>
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<ChangeOrderStatusCommandHandler> _logger;

    public ChangeOrderStatusCommandHandler(
        IUnitOfWork uow,
        ILogger<ChangeOrderStatusCommandHandler> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task<Result> HandleAsync(
        ChangeOrderStatusCommand command,
        CancellationToken cancellationToken)
    {
        var status = command.NewStatus?.Trim().ToLowerInvariant() ?? string.Empty;

        var order = await _uow.Orders.GetWithItemsAsync(
            command.StoreId, command.OrderId, cancellationToken);

        if (order == null)
            return Result.Failure(Error.NotFound("Order not found."));

        if (order.Status == status)
            return Result.Success();

        if (!OrderStatus.CanChange(order.Status, status))
        {
            return Result.Failure(Error.Validation(
                $"An order that is {order.Status} can't be changed to {status}."));
        }

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);
        try
        {
            // Compare-and-swap: if two people cancel at once, the second UPDATE matches 0 rows,
            // so stock is restored exactly once.
            var claimed = await _uow.Orders.TryChangeStatusAsync(
                command.StoreId, command.OrderId, order.Status, status, cancellationToken);

            if (!claimed)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result.Failure(Error.Conflict(
                    "This order was just changed by someone else. Refresh and try again."));
            }

            var wasSale = OrderStatus.CountsAsSale(order.Status);
            var isSale = OrderStatus.CountsAsSale(status);

            if (wasSale && !isSale)
            {
                foreach (var item in order.Items.Where(i => i.ProductId.HasValue))
                {
                    await _uow.Products.TryIncrementStockAsync(
                        command.StoreId, item.ProductId!.Value, item.Quantity, cancellationToken);
                }

                await _uow.Customers.AdjustTotalsAsync(
                    order.CustomerId, ordersDelta: -1, spentDelta: -order.Total,
                    lastOrderDate: null, cancellationToken: cancellationToken);
            }
            else if (!wasSale && isSale)
            {
                foreach (var item in order.Items.Where(i => i.ProductId.HasValue))
                {
                    var decreased = await _uow.Products.TryDecrementStockAsync(
                        command.StoreId, item.ProductId!.Value, item.Quantity, cancellationToken);

                    if (!decreased)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return Result.Failure(Error.Validation(
                            $"Not enough stock for {item.ProductName} to re-open this order."));
                    }
                }

                await _uow.Customers.AdjustTotalsAsync(
                    order.CustomerId, ordersDelta: +1, spentDelta: order.Total,
                    lastOrderDate: null, cancellationToken: cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return Result.Success();
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Failed to change status of order {OrderId}", command.OrderId);
            return Result.Failure(Error.Failure(
                "Order.Status", "An error occurred while updating the order status."));
        }
    }
}
