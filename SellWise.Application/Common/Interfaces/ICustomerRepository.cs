using SellWise.Application.Common.Models;
using SellWise.Application.Features.Customers;
using SellWise.Domain.Entities;

namespace SellWise.Application.Common.Interfaces;

/// <summary>Reads and writes for the Customer aggregate.</summary>
public interface ICustomerRepository
{
    void Add(Customer customer);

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

    /// <summary>
    /// Atomic increment/decrement of the customer counters. Loading the row, adding one and
    /// saving would lose updates when two orders for the same customer overlap.
    /// </summary>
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
