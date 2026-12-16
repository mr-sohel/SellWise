using SellWise.Application.Common.Models;
using SellWise.Application.Features.Customers;
using SellWise.Domain.Contracts;
using SellWise.Domain.Entities;

namespace SellWise.Application.Contracts.Repositories;

public interface ICustomerRepository : IRepository<Customer, Guid> {
    Task<Customer?> GetByIdAsync(Guid storeId, Guid id, CancellationToken cancellationToken = default);

    Task<Guid?> FindIdByPhoneAsync(
        Guid storeId,
        string phone,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateDetailsAsync(
        Guid storeId,
        Guid id,
        CustomerDetailsData details,
        CancellationToken cancellationToken = default);

    Task AdjustTotalsAsync(
        Guid? customerId,
        int ordersDelta,
        decimal spentDelta,
        DateTime? lastOrderDate,
        CancellationToken cancellationToken = default);

    Task<PagedResult<CustomerListItemDto>> GetPagedAsync(
        Guid storeId,
        string? search,
        string? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<CustomerEditDto?> GetForEditAsync(
        Guid storeId,
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomerOptionDto>> GetOptionsAsync(
        Guid storeId,
        CancellationToken cancellationToken = default);
}
