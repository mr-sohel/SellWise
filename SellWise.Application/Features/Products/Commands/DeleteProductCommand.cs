using Cortex.Mediator.Commands;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Products.Commands;

public sealed record DeleteProductCommand(Guid StoreId, Guid Id) : ICommand<Result>;

public sealed class DeleteProductCommandHandler : ICommandHandler<DeleteProductCommand, Result> {
    private readonly IApplicationUnitOfWork _uow;

    public DeleteProductCommandHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result> Handle(
        DeleteProductCommand command,
        CancellationToken cancellationToken) {
        await _uow.Products.SoftDeleteAsync(command.StoreId, command.Id, cancellationToken);
        return Result.Success();
    }
}
