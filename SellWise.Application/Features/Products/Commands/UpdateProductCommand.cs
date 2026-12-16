using Cortex.Mediator.Commands;
using FluentValidation;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Products.Commands;

public sealed record UpdateProductCommand(
    Guid StoreId,
    Guid Id,
    int Version,
    ProductDetailsData Details) : ICommand<Result<UpdateOutcome>>;

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.StoreId).NotEmpty();
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Details.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Details.CostPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Details.SellingPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Details.LowStockThreshold).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateProductCommandHandler
    : ICommandHandler<UpdateProductCommand, Result<UpdateOutcome>>
{
    private readonly IUnitOfWork _uow;

    public UpdateProductCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<UpdateOutcome>> HandleAsync(
        UpdateProductCommand command,
        CancellationToken cancellationToken)
    {
        var details = command.Details;

        var outcome = await _uow.Products.UpdateDetailsAsync(
            command.StoreId,
            command.Id,
            command.Version,
            new ProductDetailsData(
                details.Name.Trim(),
                details.Sku?.Trim(),
                details.Category?.Trim(),
                details.CostPrice,
                details.SellingPrice,
                details.LowStockThreshold,
                string.IsNullOrWhiteSpace(details.Unit) ? "pcs" : details.Unit.Trim()),
            cancellationToken);

        return Result<UpdateOutcome>.Success(outcome);
    }
}
