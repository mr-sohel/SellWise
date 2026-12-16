using Cortex.Mediator.Queries;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Orders.Queries;

/// <summary>Products and customers embedded in the POS screen.</summary>
public sealed record GetOrderFormDataQuery(Guid StoreId)
    : IQuery<Result<OrderFormDataDto>>;

public sealed class GetOrderFormDataQueryHandler
    : IQueryHandler<GetOrderFormDataQuery, Result<OrderFormDataDto>> {
    private readonly IApplicationUnitOfWork _uow;

    public GetOrderFormDataQueryHandler(IApplicationUnitOfWork uow) => _uow = uow;

    public async Task<Result<OrderFormDataDto>> Handle(
        GetOrderFormDataQuery query,
        CancellationToken cancellationToken) {
        var products = await _uow.Products.GetOptionsAsync(query.StoreId, cancellationToken);
        var customers = await _uow.Customers.GetOptionsAsync(query.StoreId, cancellationToken);

        return Result<OrderFormDataDto>.Success(new OrderFormDataDto(products, customers));
    }
}
