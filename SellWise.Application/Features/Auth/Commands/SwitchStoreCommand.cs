using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;
using SellWise.Application.Features.Stores;

namespace SellWise.Application.Features.Auth.Commands;

public sealed record SwitchStoreCommand(string UserId, Guid StoreId)
    : ICommand<Result<AuthSessionDto>>;

public sealed class SwitchStoreCommandHandler
    : ICommandHandler<SwitchStoreCommand, Result<AuthSessionDto>> {
    private readonly IApplicationUnitOfWork _uow;

    public SwitchStoreCommandHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result<AuthSessionDto>> Handle(
        SwitchStoreCommand command,
        CancellationToken cancellationToken) {
        var membership = await _uow.Stores.GetMembershipAsync(
            command.UserId, command.StoreId, cancellationToken);

        return membership == null
            ? Result<AuthSessionDto>.Failure(Error.NotFound("Store not found."))
            : Result<AuthSessionDto>.Success(
                new AuthSessionDto(membership.StoreId, membership.Role));
    }
}
