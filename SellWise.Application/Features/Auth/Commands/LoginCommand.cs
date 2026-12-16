using Cortex.Mediator.Commands;
using FluentValidation;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Application.Features.Settings;
using SellWise.Application.Features.Stores;

namespace SellWise.Application.Features.Auth.Commands;

public sealed record LoginCommand(string Email, string Password) : ICommand<Result<AuthSessionDto?>>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class LoginCommandHandler : ICommandHandler<LoginCommand, Result<AuthSessionDto?>>
{
    private readonly IIdentityService _identity;
    private readonly IUnitOfWork _uow;

    public LoginCommandHandler(IIdentityService identity, IUnitOfWork uow)
    {
        _identity = identity;
        _uow = uow;
    }

    public async Task<Result<AuthSessionDto?>> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken)
    {
        var outcome = await _identity.PasswordSignInAsync(
            command.Email, command.Password, persistent: true, cancellationToken);

        if (outcome == SignInOutcome.LockedOut)
        {
            return Result<AuthSessionDto?>.Failure(Error.Failure(
                "Auth.LockedOut", "Too many failed attempts. Try again in 15 minutes."));
        }

        if (outcome != SignInOutcome.Success)
        {
            return Result<AuthSessionDto?>.Failure(Error.Failure(
                "Auth.Invalid", "Invalid email or password."));
        }

        var user = await _identity.FindByEmailAsync(command.Email, cancellationToken);
        if (user == null)
        {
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
