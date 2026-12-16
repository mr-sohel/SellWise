using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Settings.Commands;

public sealed record UpdateProfileCommand(
    string UserId,
    Guid StoreId,
    bool IsOwner,
    string? StoreName,
    string? OwnerName) : ICommand<Result>;

public sealed class UpdateProfileCommandHandler : ICommandHandler<UpdateProfileCommand, Result> {
    private readonly IIdentityService _identity;
    private readonly IApplicationUnitOfWork _uow;

    public UpdateProfileCommandHandler(IIdentityService identity, IApplicationUnitOfWork uow) {
        _identity = identity;
        _uow = uow;
    }

    public async Task<Result> Handle(
        UpdateProfileCommand command,
        CancellationToken cancellationToken) {
        if (command.IsOwner && !string.IsNullOrWhiteSpace(command.StoreName)) {
            await _uow.Stores.UpdateNameAsync(
                command.StoreId, command.StoreName.Trim(), cancellationToken);
        }

        var updated = await _identity.UpdateDisplayNameAsync(
            command.UserId, command.OwnerName ?? string.Empty, cancellationToken);

        return updated.Succeeded
            ? Result.Success()
            : Result.Failure(updated.Errors.Select(message => Error.Validation(message)));
    }
}
