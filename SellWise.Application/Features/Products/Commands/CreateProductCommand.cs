using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;
using SellWise.Domain.Entities;
using SellWise.Domain.Inventory;

namespace SellWise.Application.Features.Products.Commands;

public sealed record CreateProductCommand(
    Guid StoreId,
    ProductDetailsData Details,
    int StockQuantity,
    string? UserId = null) : ICommand<Result<Guid>>;

public sealed class CreateProductCommandHandler : ICommandHandler<CreateProductCommand, Result<Guid>> {
    private readonly IApplicationUnitOfWork _uow;

    public CreateProductCommandHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result<Guid>> Handle(
        CreateProductCommand command,
        CancellationToken cancellationToken) {
        var details = command.Details;

        var product = new Product {
            StoreId = command.StoreId,
            Name = details.Name.Trim(),
            Sku = details.Sku?.Trim(),
            Category = details.Category?.Trim(),
            CostPrice = details.CostPrice,
            SellingPrice = details.SellingPrice,
            StockQuantity = command.StockQuantity,
            LowStockThreshold = details.LowStockThreshold,
            Unit = string.IsNullOrWhiteSpace(details.Unit) ? "pcs" : details.Unit.Trim()
        };

        _uow.Products.Add(product);
        _uow.StockMovements.Add(new StockMovement {
            StoreId = command.StoreId,
            ProductId = product.Id,
            Product = product,
            Delta = product.StockQuantity,
            Reason = StockMovementReasons.Opening,
            UserId = command.UserId,
            BalanceAfter = product.StockQuantity
        });
        await _uow.SaveAsync(cancellationToken);

        return Result<Guid>.Success(product.Id);
    }
}
