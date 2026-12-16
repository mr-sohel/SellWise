using Cortex.Mediator.Commands;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Alerts.Commands;

public sealed record MarkAlertReadCommand(Guid StoreId, Guid Id) : ICommand<Result>;

public sealed class MarkAlertReadCommandHandler : ICommandHandler<MarkAlertReadCommand, Result>
{
    private readonly IUnitOfWork _uow;

    public MarkAlertReadCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result> HandleAsync(
        MarkAlertReadCommand command,
        CancellationToken cancellationToken)
    {
        await _uow.Alerts.MarkReadAsync(command.StoreId, command.Id, cancellationToken);
        return Result.Success();
    }
}
