using Cortex.Mediator.Commands;
using FluentValidation;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Domain.Products;

namespace SellWise.Application.Features.Products.Commands;

public sealed record RestockProductCommand(Guid StoreId, Guid ProductId, int Quantity)
    : ICommand<Result<RestockResultDto>>;

public sealed class RestockProductCommandValidator : AbstractValidator<RestockProductCommand>
{
    public RestockProductCommandValidator()
    {
        RuleFor(x => x.StoreId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity)
            .InclusiveBetween(1, ProductLimits.MaxRestockQuantity)
            .WithMessage($"Restock quantity must be between 1 and {ProductLimits.MaxRestockQuantity:N0}.");
    }
}

public sealed class RestockProductCommandHandler
    : ICommandHandler<RestockProductCommand, Result<RestockResultDto>>
{
    private readonly IUnitOfWork _uow;

    public RestockProductCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<RestockResultDto>> HandleAsync(
        RestockProductCommand command,
        CancellationToken cancellationToken)
    {
        if (command.Quantity is <= 0 or > ProductLimits.MaxRestockQuantity)
        {
            return Result<RestockResultDto>.Failure(Error.Validation(
                $"Restock quantity must be between 1 and {ProductLimits.MaxRestockQuantity:N0}."));
        }

        // Atomic increment; the cap is enforced in the UPDATE so a sale cannot race past it.
        var restocked = await _uow.Products.TryRestockAsync(
            command.StoreId, command.ProductId, command.Quantity, ProductLimits.MaxStock, cancellationToken);

        if (!restocked)
        {
            return Result<RestockResultDto>.Failure(Error.Validation(
                $"Product not found, or stock would exceed {ProductLimits.MaxStock:N0}."));
        }

        var product = await _uow.Products.GetByIdAsync(
            command.StoreId, command.ProductId, cancellationToken);

        if (product == null)
            return Result<RestockResultDto>.Failure(Error.NotFound("Product not found."));

        if (product.StockQuantity > product.LowStockThreshold)
        {
            await _uow.Alerts.DeleteForProductAsync(
                command.StoreId, command.ProductId, cancellationToken);
        }

        return Result<RestockResultDto>.Success(new RestockResultDto(
            true,
            product.StockQuantity,
            $"Added {command.Quantity} {product.Unit}. New stock: {product.StockQuantity} {product.Unit}."));
    }
}
