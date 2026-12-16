using Cortex.Mediator.Commands;
using Microsoft.Extensions.Logging;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;
using SellWise.Domain.Entities;
using SellWise.Domain.Inventory;
using SellWise.Domain.Products;

namespace SellWise.Application.Features.Products.Commands;

public sealed record RestockProductCommand(
    Guid StoreId,
    Guid ProductId,
    int Quantity,
    string? UserId = null) : ICommand<Result<RestockResultDto>>;

public sealed class RestockProductCommandHandler
    : ICommandHandler<RestockProductCommand, Result<RestockResultDto>> {
    private readonly IApplicationUnitOfWork _uow;
    private readonly ILogger<RestockProductCommandHandler> _logger;

    public RestockProductCommandHandler(
        IApplicationUnitOfWork uow,
        ILogger<RestockProductCommandHandler> logger) {
        _uow = uow;
        _logger = logger;
    }

    public async Task<Result<RestockResultDto>> Handle(
        RestockProductCommand command,
        CancellationToken cancellationToken) {
        if (command.Quantity is <= 0 or > ProductLimits.MaxRestockQuantity) {
            return Result<RestockResultDto>.Failure(Error.Validation(
                $"Restock quantity must be between 1 and {ProductLimits.MaxRestockQuantity:N0}."));
        }

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);
        try {
            // Atomic increment; the cap is enforced in the UPDATE so a sale cannot race past it.
            var restocked = await _uow.Products.TryRestockAsync(
                command.StoreId, command.ProductId, command.Quantity,
                ProductLimits.MaxStock, cancellationToken);

            if (!restocked) {
                await transaction.RollbackAsync(cancellationToken);
                return Result<RestockResultDto>.Failure(Error.Validation(
                    $"Product not found, or stock would exceed {ProductLimits.MaxStock:N0}."));
            }

            var product = await _uow.Products.GetByIdAsync(
                command.StoreId, command.ProductId, cancellationToken);

            if (product == null) {
                await transaction.RollbackAsync(cancellationToken);
                return Result<RestockResultDto>.Failure(Error.NotFound("Product not found."));
            }

            _uow.StockMovements.Add(new StockMovement {
                StoreId = command.StoreId,
                ProductId = command.ProductId,
                Delta = command.Quantity,
                Reason = StockMovementReasons.Restock,
                UserId = command.UserId,
                BalanceAfter = product.StockQuantity
            });

            if (product.StockQuantity > product.LowStockThreshold) {
                await _uow.Alerts.DeleteForProductAsync(
                    command.StoreId, command.ProductId, cancellationToken);
            }

            await _uow.SaveAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result<RestockResultDto>.Success(new RestockResultDto(
                true,
                product.StockQuantity,
                $"Added {command.Quantity} {product.Unit}. New stock: {product.StockQuantity} {product.Unit}."));
        } catch (Exception ex) {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Failed to restock product {ProductId}", command.ProductId);
            return Result<RestockResultDto>.Failure(Error.Failure(
                "Product.Restock", "An error occurred while restocking the product."));
        }
    }
}
