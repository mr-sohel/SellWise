using Cortex.Mediator.Commands;
using FluentValidation;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Application.Features.Stores;
using SellWise.Domain.Entities;
using SellWise.Domain.Security;

namespace SellWise.Application.Features.Auth.Commands;

public sealed record CreateStoreCommand(string UserId, string StoreName)
    : ICommand<Result<AuthSessionDto>>;

public sealed class CreateStoreCommandValidator : AbstractValidator<CreateStoreCommand>
{
    public CreateStoreCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.StoreName).NotEmpty().MaximumLength(100)
            .WithMessage("Store name must be at most 100 characters.");
    }
}

public sealed class CreateStoreCommandHandler
    : ICommandHandler<CreateStoreCommand, Result<AuthSessionDto>>
{
    private readonly IUnitOfWork _uow;

    public CreateStoreCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<AuthSessionDto>> HandleAsync(
        CreateStoreCommand command,
        CancellationToken cancellationToken)
    {
        var ownsAStore = await _uow.Stores.IsOwnerAsync(command.UserId, cancellationToken);
        if (!ownsAStore)
        {
            return Result<AuthSessionDto>.Failure(Error.Failure(
                "Auth.NotOwner", "Only store owners can create new stores."));
        }

        if (string.IsNullOrWhiteSpace(command.StoreName))
        {
            return Result<AuthSessionDto>.Failure(Error.Validation("Store name is required."));
        }

        var store = new Store { Name = command.StoreName.Trim() };
        _uow.Stores.Add(store);
        _uow.Stores.AddMember(new StoreMember
        {
            StoreId = store.Id,
            UserId = command.UserId,
            Role = StoreRoles.Owner
        });

        await _uow.SaveChangesAsync(cancellationToken);

        return Result<AuthSessionDto>.Success(
            new AuthSessionDto(store.Id, StoreRoles.Owner));
    }
}
