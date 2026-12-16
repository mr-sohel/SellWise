using Cortex.Mediator.Queries;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Orders.Queries;

/// <summary>Products and customers embedded in the POS screen.</summary>
public sealed record GetOrderFormDataQuery(Guid StoreId)
    : IQuery<Result<OrderFormDataDto>>;

public sealed class GetOrderFormDataQueryHandler
    : IQueryHandler<GetOrderFormDataQuery, Result<OrderFormDataDto>>
{
    private readonly IUnitOfWork _uow;

    public GetOrderFormDataQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<OrderFormDataDto>> HandleAsync(
        GetOrderFormDataQuery query,
        CancellationToken cancellationToken)
    {
        var products = await _uow.Products.GetOptionsAsync(query.StoreId, cancellationToken);
        var customers = await _uow.Customers.GetOptionsAsync(query.StoreId, cancellationToken);

        return Result<OrderFormDataDto>.Success(new OrderFormDataDto(products, customers));
    }
}
