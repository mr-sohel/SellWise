using Cortex.Mediator.Commands;
using FluentValidation;
using Microsoft.Extensions.Logging;
using SellWise.Application.Common.Exceptions;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Application.Features.Orders;
using SellWise.Domain.Entities;
using SellWise.Domain.Orders;

namespace SellWise.Application.Features.Orders.Commands;

/// <summary>Write side: place an order and take the stock in one transaction.</summary>
public sealed record CreateOrderCommand(
    Guid StoreId,
    Guid? CustomerId,
    Guid? IdempotencyKey,
    string? OrderType,
    decimal DeliveryCharge,
    decimal Discount,
    string? Notes,
    string? SalespersonName,
    IReadOnlyList<OrderLineInput> Items,
    NewCustomerInput? NewCustomer) : ICommand<Result<Guid>>;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.StoreId).NotEmpty();
        RuleFor(x => x.DeliveryCharge).GreaterThanOrEqualTo(0)
            .WithMessage("Delivery charge cannot be negative.");
        RuleFor(x => x.Discount).GreaterThanOrEqualTo(0)
            .WithMessage("Discount cannot be negative.");

        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("Please add at least one product to the order.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Quantity)
                .InclusiveBetween(1, 10_000)
                .When(i => i.ProductId != Guid.Empty);
        });
    }
}

public sealed class CreateOrderCommandHandler : ICommandHandler<CreateOrderCommand, Result<Guid>>
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    public CreateOrderCommandHandler(
        IUnitOfWork uow,
        ILogger<CreateOrderCommandHandler> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task<Result<Guid>> HandleAsync(
        CreateOrderCommand command,
        CancellationToken cancellationToken)
    {
        // The same product may appear on several lines; combine them so the stock check cannot
        // be bypassed by splitting a quantity.
        var lines = command.Items
            .Where(i => i.ProductId != Guid.Empty && i.Quantity > 0)
            .GroupBy(i => i.ProductId)
            .Select(g => (ProductId: g.Key, Quantity: g.Sum(i => i.Quantity)))
            .ToList();

        if (lines.Count == 0)
            return Result<Guid>.Failure(Error.Validation("Please add at least one product to the order."));

        if (command.IdempotencyKey.HasValue)
        {
            var existingId = await _uow.Orders.FindIdByKeyAsync(
                command.StoreId, command.IdempotencyKey.Value, cancellationToken);

            if (existingId.HasValue)
                return Result<Guid>.Success(existingId.Value);
        }

        var isWalkIn = OrderType.IsWalkIn(command.OrderType);
        var deliveryCharge = isWalkIn ? 0m : command.DeliveryCharge;

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);
        try
        {
            var productIds = lines.Select(l => l.ProductId).ToList();
            var products = (await _uow.Products.GetActiveByIdsAsync(
                    command.StoreId, productIds, cancellationToken))
                .ToDictionary(p => p.Id);

            var order = new Order
            {
                StoreId = command.StoreId,
                IdempotencyKey = command.IdempotencyKey,
                OrderType = isWalkIn ? SellWise.Domain.Orders.OrderType.Offline : SellWise.Domain.Orders.OrderType.Online,
                Status = isWalkIn ? OrderStatus.Completed : OrderStatus.Pending,
                DeliveryCharge = deliveryCharge,
                Discount = command.Discount,
                Notes = command.Notes,
                SalespersonName = command.SalespersonName,
                OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}"
            };

            decimal subtotal = 0;
            foreach (var (productId, quantity) in lines)
            {
                if (!products.TryGetValue(productId, out var product))
                    return await FailAsync(
                        transaction,
                        Error.Validation("Product not found in your store."),
                        cancellationToken);

                // Check and decrement in one UPDATE so two checkouts cannot both sell the last unit.
                var decreased = await _uow.Products.TryDecrementStockAsync(
                    command.StoreId, productId, quantity, cancellationToken);

                if (!decreased)
                {
                    return await FailAsync(
                        transaction,
                        Error.Validation($"Insufficient stock for {product.Name}."),
                        cancellationToken);
                }

                order.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.SellingPrice,
                    CostPrice = product.CostPrice,
                    Quantity = quantity
                });

                subtotal += product.SellingPrice * quantity;
            }

            if (command.Discount > subtotal + order.DeliveryCharge)
            {
                return await FailAsync(
                    transaction,
                    Error.Validation("Discount cannot exceed the order total."),
                    cancellationToken);
            }

            order.Total = subtotal + order.DeliveryCharge - command.Discount;

            var customerError = await AttachCustomerAsync(
                command, order, cancellationToken);

            if (customerError != null)
                return await FailAsync(transaction, customerError, cancellationToken);

            _uow.Orders.Add(order);
            await _uow.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result<Guid>.Success(order.Id);
        }
        catch (PersistenceException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _uow.ClearChanges();

            // Two identical submissions raced past the pre-check; the unique index on
            // (StoreId, IdempotencyKey) let only one in. The repeat is not an error.
            if (command.IdempotencyKey.HasValue)
            {
                var existingId = await _uow.Orders.FindIdByKeyAsync(
                    command.StoreId, command.IdempotencyKey.Value, cancellationToken);

                if (existingId.HasValue)
                    return Result<Guid>.Success(existingId.Value);
            }

            _logger.LogError(ex, "Failed to save order for store {StoreId}", command.StoreId);
            return Result<Guid>.Failure(
                Error.Failure("Order.Persistence", "The order could not be saved. Please try again."));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Failed to create order for store {StoreId}", command.StoreId);
            return Result<Guid>.Failure(
                Error.Failure("Order.Unexpected", "An error occurred while creating the order."));
        }
    }

    private async Task<Error?> AttachCustomerAsync(
        CreateOrderCommand command,
        Order order,
        CancellationToken cancellationToken)
    {
        Guid? existingId = command.CustomerId;

        if (existingId.HasValue)
        {
            var customer = await _uow.Customers.GetByIdAsync(
                command.StoreId, existingId.Value, cancellationToken);

            if (customer == null)
                return Error.Validation("Customer not found in your store.");
        }
        else if (command.NewCustomer is { } newCustomer)
        {
            var name = newCustomer.Name.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return Error.Validation("Customer name is required.");

            // Reuse the customer if this phone number is already on file.
            var phone = newCustomer.Phone?.Trim();
            if (!string.IsNullOrEmpty(phone))
            {
                existingId = await _uow.Customers.FindIdByPhoneAsync(
                    command.StoreId, phone, cancellationToken);
            }

            if (existingId == null)
            {
                order.Customer = new Customer
                {
                    StoreId = command.StoreId,
                    Name = name,
                    Phone = phone,
                    Address = newCustomer.Address?.Trim(),
                    TotalOrders = 1,
                    TotalSpent = order.Total,
                    LastOrderDate = order.OrderDate
                };
                return null;
            }
        }

        if (existingId.HasValue)
        {
            order.CustomerId = existingId;
            await _uow.Customers.AdjustTotalsAsync(
                existingId, ordersDelta: +1, spentDelta: order.Total,
                lastOrderDate: order.OrderDate, cancellationToken: cancellationToken);
        }

        return null;
    }

    private static async Task<Result<Guid>> FailAsync(
        IUnitOfWorkTransaction transaction,
        Error error,
        CancellationToken cancellationToken)
    {
        await transaction.RollbackAsync(cancellationToken);
        return Result<Guid>.Failure(error);
    }
}
