using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Alerts.Commands;

public sealed record MarkAlertReadCommand(Guid StoreId, Guid Id) : ICommand<Result>;

public sealed class MarkAlertReadCommandHandler : ICommandHandler<MarkAlertReadCommand, Result> {
    private readonly IApplicationUnitOfWork _uow;

    public MarkAlertReadCommandHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result> Handle(
        MarkAlertReadCommand command,
        CancellationToken cancellationToken) {
        await _uow.Alerts.MarkReadAsync(command.StoreId, command.Id, cancellationToken);
        return Result.Success();
    }
}
