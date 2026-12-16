using Cortex.Mediator.Queries;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Products.Queries;

public sealed record GetProductForEditQuery(Guid StoreId, Guid Id)
    : IQuery<Result<ProductEditDto>>;

public sealed class GetProductForEditQueryHandler
    : IQueryHandler<GetProductForEditQuery, Result<ProductEditDto>>
{
    private readonly IUnitOfWork _uow;

    public GetProductForEditQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<ProductEditDto>> HandleAsync(
        GetProductForEditQuery query,
        CancellationToken cancellationToken)
    {
        var product = await _uow.Products.GetForEditAsync(
            query.StoreId, query.Id, cancellationToken);

        return product == null
            ? Result<ProductEditDto>.Failure(Error.NotFound("Product not found."))
            : Result<ProductEditDto>.Success(product);
    }
}
