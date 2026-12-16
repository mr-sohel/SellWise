using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;
using SellWise.Application.Features.Settings;
using SellWise.Application.Features.Stores;

namespace SellWise.Application.Features.Auth.Commands;

public sealed record LoginCommand(string Email, string Password) : ICommand<Result<AuthSessionDto?>>;

public sealed class LoginCommandHandler : ICommandHandler<LoginCommand, Result<AuthSessionDto?>> {
    private readonly IIdentityService _identity;
    private readonly IApplicationUnitOfWork _uow;

    public LoginCommandHandler(IIdentityService identity, IApplicationUnitOfWork uow) {
        _identity = identity;
        _uow = uow;
    }

    public async Task<Result<AuthSessionDto?>> Handle(
        LoginCommand command,
        CancellationToken cancellationToken) {
        var outcome = await _identity.PasswordSignInAsync(
            command.Email, command.Password, persistent: true, cancellationToken);

        if (outcome == SignInOutcome.LockedOut) {
            return Result<AuthSessionDto?>.Failure(Error.Failure(
                "Auth.LockedOut", "Too many failed attempts. Try again in 15 minutes."));
        }

        if (outcome != SignInOutcome.Success) {
            return Result<AuthSessionDto?>.Failure(Error.Failure(
                "Auth.Invalid", "Invalid email or password."));
        }

        var user = await _identity.FindByEmailAsync(command.Email, cancellationToken);
        if (user == null) {
            return Result<AuthSessionDto?>.Failure(Error.Failure(
                "Auth.Invalid", "Invalid email or password."));
        }

        var membership = await _uow.Stores.GetFirstMembershipAsync(user.Id, cancellationToken);
        if (membership == null)
            return Result<AuthSessionDto?>.Success(null);

        return Result<AuthSessionDto?>.Success(
            new AuthSessionDto(membership.StoreId, membership.Role));
    }
}
