using Cortex.Mediator.Commands;
using FluentValidation;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Settings.Commands;

public sealed record ChangePasswordCommand(
    string UserId,
    string CurrentPassword,
    string NewPassword) : ICommand<Result>;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.CurrentPassword).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8)
            .WithMessage("The New password must be at least 8 characters long.");
    }
}

public sealed class ChangePasswordCommandHandler
    : ICommandHandler<ChangePasswordCommand, Result>
{
    private readonly IIdentityService _identity;

    public ChangePasswordCommandHandler(IIdentityService identity) => _identity = identity;

    public async Task<Result> HandleAsync(
        ChangePasswordCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _identity.ChangePasswordAsync(
            command.UserId,
            command.CurrentPassword,
            command.NewPassword,
            cancellationToken);

        return result.Succeeded
            ? Result.Success()
            : Result.Failure(result.Errors.Select(message => Error.Validation(message)));
    }
}
