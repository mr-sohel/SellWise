using Cortex.Mediator.Commands;
using FluentValidation;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Domain.Entities;

namespace SellWise.Application.Features.Products.Commands;

public sealed record CreateProductCommand(Guid StoreId, ProductDetailsData Details, int StockQuantity)
    : ICommand<Result<Guid>>;

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.StoreId).NotEmpty();
        RuleFor(x => x.Details.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Details.CostPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Details.SellingPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Details.LowStockThreshold).GreaterThanOrEqualTo(0);
        RuleFor(x => x.StockQuantity).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateProductCommandHandler : ICommandHandler<CreateProductCommand, Result<Guid>>
{
    private readonly IUnitOfWork _uow;

    public CreateProductCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<Guid>> HandleAsync(
        CreateProductCommand command,
        CancellationToken cancellationToken)
    {
        var details = command.Details;

        var product = new Product
        {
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
        await _uow.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(product.Id);
    }
}
