using Cortex.Mediator.Queries;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Customers.Queries;

public sealed record GetCustomerForEditQuery(Guid StoreId, Guid Id)
    : IQuery<Result<CustomerEditDto>>;

public sealed class GetCustomerForEditQueryHandler
    : IQueryHandler<GetCustomerForEditQuery, Result<CustomerEditDto>>
{
    private readonly IUnitOfWork _uow;

    public GetCustomerForEditQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<CustomerEditDto>> HandleAsync(
        GetCustomerForEditQuery query,
        CancellationToken cancellationToken)
    {
        var customer = await _uow.Customers.GetForEditAsync(
            query.StoreId, query.Id, cancellationToken);

        return customer == null
            ? Result<CustomerEditDto>.Failure(Error.NotFound("Customer not found."))
            : Result<CustomerEditDto>.Success(customer);
    }
}
