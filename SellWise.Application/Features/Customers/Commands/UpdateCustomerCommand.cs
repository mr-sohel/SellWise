using Cortex.Mediator.Commands;
using FluentValidation;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Customers.Commands;

public sealed record UpdateCustomerCommand(
    Guid StoreId,
    Guid Id,
    CustomerDetailsData Details) : ICommand<Result>;

public sealed class UpdateCustomerCommandValidator : AbstractValidator<UpdateCustomerCommand>
{
    public UpdateCustomerCommandValidator()
    {
        RuleFor(x => x.StoreId).NotEmpty();
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Details.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Details.Email).EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.Details.Email));
    }
}

public sealed class UpdateCustomerCommandHandler : ICommandHandler<UpdateCustomerCommand, Result>
{
    private readonly IUnitOfWork _uow;

    public UpdateCustomerCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result> HandleAsync(
        UpdateCustomerCommand command,
        CancellationToken cancellationToken)
    {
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
