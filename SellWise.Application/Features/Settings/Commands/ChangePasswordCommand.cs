using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Settings.Commands;

public sealed record ChangePasswordCommand(
    string UserId,
    string CurrentPassword,
    string NewPassword) : ICommand<Result>;

public sealed class ChangePasswordCommandHandler
    : ICommandHandler<ChangePasswordCommand, Result> {
    private readonly IIdentityService _identity;

    public ChangePasswordCommandHandler(IIdentityService identity) => _identity = identity;

    public async Task<Result> Handle(
        ChangePasswordCommand command,
        CancellationToken cancellationToken) {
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
