using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Alerts.Commands;

public sealed record MarkAllAlertsReadCommand(Guid StoreId) : ICommand<Result>;

public sealed class MarkAllAlertsReadCommandHandler
    : ICommandHandler<MarkAllAlertsReadCommand, Result> {
    private readonly IApplicationUnitOfWork _uow;

    public MarkAllAlertsReadCommandHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result> Handle(
        MarkAllAlertsReadCommand command,
        CancellationToken cancellationToken) {
        await _uow.Alerts.MarkAllReadAsync(command.StoreId, cancellationToken);
        return Result.Success();
    }
}
