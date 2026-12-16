using Cortex.Mediator.Commands;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Alerts.Commands;

public sealed record MarkAllAlertsReadCommand(Guid StoreId) : ICommand<Result>;

public sealed class MarkAllAlertsReadCommandHandler
    : ICommandHandler<MarkAllAlertsReadCommand, Result>
{
    private readonly IUnitOfWork _uow;

    public MarkAllAlertsReadCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result> HandleAsync(
        MarkAllAlertsReadCommand command,
        CancellationToken cancellationToken)
    {
        await _uow.Alerts.MarkAllReadAsync(command.StoreId, cancellationToken);
        return Result.Success();
    }
}
