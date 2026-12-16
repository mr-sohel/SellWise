using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Settings.Commands;

public sealed record RemoveStaffCommand(Guid StoreId, string UserId) : ICommand<Result<bool>>;

public sealed class RemoveStaffCommandHandler
    : ICommandHandler<RemoveStaffCommand, Result<bool>> {
    private readonly IApplicationUnitOfWork _uow;

    public RemoveStaffCommandHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result<bool>> Handle(
        RemoveStaffCommand command,
        CancellationToken cancellationToken) {
        var removed = await _uow.Stores.RemoveMemberAsync(
            command.StoreId, command.UserId, cancellationToken);

        return Result<bool>.Success(removed > 0);
    }
}
