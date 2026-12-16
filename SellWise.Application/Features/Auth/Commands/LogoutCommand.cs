using Cortex.Mediator.Commands;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Auth.Commands;

public sealed record LogoutCommand : ICommand<Result>;

public sealed class LogoutCommandHandler : ICommandHandler<LogoutCommand, Result>
{
    private readonly IIdentityService _identity;

    public LogoutCommandHandler(IIdentityService identity) => _identity = identity;

    public async Task<Result> HandleAsync(LogoutCommand command, CancellationToken cancellationToken)
    {
        await _identity.SignOutAsync(cancellationToken);
        return Result.Success();
    }
}
