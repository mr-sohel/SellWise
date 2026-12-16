using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Customers.Commands;

public sealed record UpdateCustomerCommand(
    Guid StoreId,
    Guid Id,
    CustomerDetailsData Details) : ICommand<Result>;

public sealed class UpdateCustomerCommandHandler : ICommandHandler<UpdateCustomerCommand, Result> {
    private readonly IApplicationUnitOfWork _uow;

    public UpdateCustomerCommandHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result> Handle(
        UpdateCustomerCommand command,
        CancellationToken cancellationToken) {
        var details = command.Details;

        var updated = await _uow.Customers.UpdateDetailsAsync(
            command.StoreId,
            command.Id,
            new CustomerDetailsData(
                details.Name.Trim(),
                details.Phone?.Trim(),
                details.Email?.Trim(),
                details.Address?.Trim()),
            cancellationToken);

        return updated
            ? Result.Success()
            : Result.Failure(Error.NotFound("Customer not found."));
    }
}
