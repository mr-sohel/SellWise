using Cortex.Mediator.Commands;
using FluentValidation;
using Microsoft.Extensions.Logging;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Domain.Entities;
using SellWise.Domain.Security;

namespace SellWise.Application.Features.Settings.Commands;

public sealed record AddStaffCommand(
    Guid StoreId,
    string Email,
    string FullName,
    string? Password) : ICommand<Result>;

public sealed class AddStaffCommandValidator : AbstractValidator<AddStaffCommand>
{
    public AddStaffCommandValidator()
    {
        RuleFor(x => x.StoreId).NotEmpty();
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.FullName).NotEmpty().MinimumLength(2);
        RuleFor(x => x.Password)
            .MinimumLength(8)
            .When(x => !string.IsNullOrEmpty(x.Password))
            .WithMessage("The Password must be at least 8 characters long.");
    }
}

public sealed class AddStaffCommandHandler : ICommandHandler<AddStaffCommand, Result>
{
    private readonly IIdentityService _identity;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<AddStaffCommandHandler> _logger;

    public AddStaffCommandHandler(
        IIdentityService identity,
        IUnitOfWork uow,
        ILogger<AddStaffCommandHandler> logger)
    {
        _identity = identity;
        _uow = uow;
        _logger = logger;
    }

    public async Task<Result> HandleAsync(
        AddStaffCommand command,
        CancellationToken cancellationToken)
    {
        var user = await _identity.FindByEmailAsync(command.Email, cancellationToken);

        if (user != null &&
            await _uow.Stores.ExistsMemberAsync(command.StoreId, user.Id, cancellationToken))
        {
            return Result.Failure(Error.Validation(
                "This user is already a member of your store."));
        }

        if (user == null && string.IsNullOrEmpty(command.Password))
        {
            return Result.Failure(Error.Validation(
                "A password is required to create a new account."));
        }

        // UserManager shares this DbContext, so one transaction covers the new user and the membership.
        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);
        try
        {
            if (user == null)
            {
                var created = await _identity.CreateUserAsync(
                    command.Email,
                    command.Password!,
                    command.FullName,
                    cancellationToken);

                if (!created.Succeeded)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return Result.Failure(created.Errors.Select(message => Error.Validation(message)));
                }

                user = await _identity.FindByEmailAsync(command.Email, cancellationToken);
                if (user == null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return Result.Failure(Error.Failure(
                        "Staff.Create", "Could not add the staff member. Please try again."));
                }
            }

            _uow.Stores.AddMember(new StoreMember
            {
                StoreId = command.StoreId,
                UserId = user.Id,
                Role = StoreRoles.Staff
            });

            await _uow.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result.Success();
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Failed to add {Email} to store {StoreId}", command.Email, command.StoreId);
            return Result.Failure(Error.Failure(
                "Staff.Create", "Could not add the staff member. Please try again."));
        }
    }
}
