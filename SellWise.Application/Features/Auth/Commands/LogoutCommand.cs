using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Auth.Commands;

public sealed record LogoutCommand : ICommand<Result>;

public sealed class LogoutCommandHandler : ICommandHandler<LogoutCommand, Result> {
    private readonly IIdentityService _identity;

    public LogoutCommandHandler(IIdentityService identity) => _identity = identity;

    public async Task<Result> Handle(LogoutCommand command, CancellationToken cancellationToken) {
        await _identity.SignOutAsync(cancellationToken);
        return Result.Success();
    }
}
