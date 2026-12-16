using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Products.Commands;

public sealed record UpdateProductCommand(
    Guid StoreId,
    Guid Id,
    int Version,
    ProductDetailsData Details) : ICommand<Result<UpdateOutcome>>;

public sealed class UpdateProductCommandHandler
    : ICommandHandler<UpdateProductCommand, Result<UpdateOutcome>> {
    private readonly IApplicationUnitOfWork _uow;

    public UpdateProductCommandHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result<UpdateOutcome>> Handle(
        UpdateProductCommand command,
        CancellationToken cancellationToken) {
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
