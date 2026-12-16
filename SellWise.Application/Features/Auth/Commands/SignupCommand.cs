using Cortex.Mediator.Commands;
using FluentValidation;
using Microsoft.Extensions.Logging;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Application.Features.Stores;
using SellWise.Domain.Entities;
using SellWise.Domain.Security;

namespace SellWise.Application.Features.Auth.Commands;

public sealed record SignupCommand(
    string Email,
    string Password,
    string StoreName,
    string OwnerName) : ICommand<Result<AuthSessionDto>>;

public sealed class SignupCommandValidator : AbstractValidator<SignupCommand>
{
    public SignupCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8)
            .WithMessage("The Password must be at least 8 characters long.");
        RuleFor(x => x.StoreName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.OwnerName).NotEmpty().MaximumLength(100);
    }
}

public sealed class SignupCommandHandler : ICommandHandler<SignupCommand, Result<AuthSessionDto>>
{
    private readonly IIdentityService _identity;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<SignupCommandHandler> _logger;

    public SignupCommandHandler(
        IIdentityService identity,
        IUnitOfWork uow,
        ILogger<SignupCommandHandler> logger)
    {
        _identity = identity;
        _uow = uow;
        _logger = logger;
    }

    public async Task<Result<AuthSessionDto>> HandleAsync(
        SignupCommand command,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);
        try
        {
            var created = await _identity.CreateUserAsync(
                command.Email,
                command.Password,
                command.OwnerName,
                cancellationToken);

            if (!created.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result<AuthSessionDto>.Failure(
                    created.Errors.Select(message => Error.Validation(message)));
            }

            var user = await _identity.FindByEmailAsync(command.Email, cancellationToken);
            if (user == null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result<AuthSessionDto>.Failure(
                    Error.Failure("Auth.Signup", "An error occurred during signup."));
            }

            var store = new Store { Name = command.StoreName.Trim() };
            _uow.Stores.Add(store);
            _uow.Stores.AddMember(new StoreMember
            {
                StoreId = store.Id,
                UserId = user.Id,
                Role = StoreRoles.Owner
            });

            await _uow.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await _identity.SignInAsync(user.Id, persistent: true, cancellationToken);

            return Result<AuthSessionDto>.Success(
                new AuthSessionDto(store.Id, StoreRoles.Owner));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Signup failed for {Email}", command.Email);
            return Result<AuthSessionDto>.Failure(
                Error.Failure("Auth.Signup", "An error occurred during signup."));
        }
    }
}
