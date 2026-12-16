using Cortex.Mediator.Commands;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Application.Features.Stores;

namespace SellWise.Application.Features.Auth.Commands;

public sealed record SwitchStoreCommand(string UserId, Guid StoreId)
    : ICommand<Result<AuthSessionDto>>;

public sealed class SwitchStoreCommandHandler
    : ICommandHandler<SwitchStoreCommand, Result<AuthSessionDto>>
{
    private readonly IUnitOfWork _uow;

    public SwitchStoreCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<AuthSessionDto>> HandleAsync(
        SwitchStoreCommand command,
        CancellationToken cancellationToken)
    {
        var membership = await _uow.Stores.GetMembershipAsync(
            command.UserId, command.StoreId, cancellationToken);

        return membership == null
            ? Result<AuthSessionDto>.Failure(Error.NotFound("Store not found."))
            : Result<AuthSessionDto>.Success(
                new AuthSessionDto(membership.StoreId, membership.Role));
    }
}
