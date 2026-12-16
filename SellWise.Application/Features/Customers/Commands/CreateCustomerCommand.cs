using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;
using SellWise.Domain.Entities;

namespace SellWise.Application.Features.Customers.Commands;

public sealed record CreateCustomerCommand(
    Guid StoreId,
    string Name,
    string? Phone,
    string? Email,
    string? Address) : ICommand<Result<Guid>>;

public sealed class CreateCustomerCommandHandler : ICommandHandler<CreateCustomerCommand, Result<Guid>> {
    private readonly IApplicationUnitOfWork _uow;

    public CreateCustomerCommandHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result<Guid>> Handle(
        CreateCustomerCommand command,
        CancellationToken cancellationToken) {
        var customer = new Customer {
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
        await _uow.SaveAsync(cancellationToken);

        return Result<Guid>.Success(customer.Id);
    }
}
