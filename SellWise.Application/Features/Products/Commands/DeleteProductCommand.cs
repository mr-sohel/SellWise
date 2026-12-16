using Cortex.Mediator.Commands;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Products.Commands;

public sealed record DeleteProductCommand(Guid StoreId, Guid Id) : ICommand<Result>;

public sealed class DeleteProductCommandHandler : ICommandHandler<DeleteProductCommand, Result>
{
    private readonly IUnitOfWork _uow;

    public DeleteProductCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result> HandleAsync(
        DeleteProductCommand command,
        CancellationToken cancellationToken)
    {
        await _uow.Products.SoftDeleteAsync(command.StoreId, command.Id, cancellationToken);
        return Result.Success();
    }
}
