using Cortex.Mediator.Commands;
using FluentValidation;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Domain.Entities;

namespace SellWise.Application.Features.Customers.Commands;

public sealed record CreateCustomerCommand(
    Guid StoreId,
    string Name,
    string? Phone,
    string? Email,
    string? Address) : ICommand<Result<Guid>>;

public sealed class CreateCustomerCommandValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerCommandValidator()
    {
        RuleFor(x => x.StoreId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}

public sealed class CreateCustomerCommandHandler : ICommandHandler<CreateCustomerCommand, Result<Guid>>
{
    private readonly IUnitOfWork _uow;

    public CreateCustomerCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<Guid>> HandleAsync(
        CreateCustomerCommand command,
        CancellationToken cancellationToken)
    {
        var customer = new Customer
        {
            StoreId = command.StoreId,
            Name = command.Name.Trim(),
            Phone = command.Phone?.Trim(),
            Email = command.Email?.Trim(),
            Address = command.Address?.Trim(),
            TotalOrders = 0,
            TotalSpent = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _uow.Customers.Add(customer);
        await _uow.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(customer.Id);
    }
}
