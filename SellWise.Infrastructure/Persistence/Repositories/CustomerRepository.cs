using Microsoft.EntityFrameworkCore;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Application.Features.Customers;
using SellWise.Domain.Entities;

namespace SellWise.Infrastructure.Persistence.Repositories;

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _db;

    public CustomerRepository(AppDbContext db) => _db = db;

    public void Add(Customer customer) => _db.Customers.Add(customer);

    public Task<Customer?> GetByIdAsync(
        Guid storeId,
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id && c.StoreId == storeId, cancellationToken);

    public Task<Guid?> FindIdByPhoneAsync(
        Guid storeId,
        string phone,
        CancellationToken cancellationToken = default) =>
        _db.Customers.AsNoTracking()
            .Where(c => c.StoreId == storeId && c.Phone == phone)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> UpdateDetailsAsync(
        Guid storeId,
        Guid id,
        CustomerDetailsData details,
        CancellationToken cancellationToken = default)
    {
        var rows = await _db.Customers
            .Where(c => c.Id == id && c.StoreId == storeId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(c => c.Name, details.Name)
                .SetProperty(c => c.Phone, details.Phone)
                .SetProperty(c => c.Email, details.Email)
                .SetProperty(c => c.Address, details.Address)
                .SetProperty(c => c.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        return rows > 0;
    }

    public async Task AdjustTotalsAsync(
        Guid? customerId,
        int ordersDelta,
        decimal spentDelta,
        DateTime? lastOrderDate,
        CancellationToken cancellationToken = default)
    {
        if (customerId == null)
            return;

        await _db.Customers
            .Where(c => c.Id == customerId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(c => c.TotalOrders, c => c.TotalOrders + ordersDelta)
                .SetProperty(c => c.TotalSpent, c => c.TotalSpent + spentDelta)
                .SetProperty(c => c.LastOrderDate, c => lastOrderDate ?? c.LastOrderDate)
                .SetProperty(c => c.UpdatedAt, DateTime.UtcNow),
                cancellationToken);
    }

    public async Task<PagedResult<CustomerListItemDto>> GetPagedAsync(
        Guid storeId,
        string? search,
        string? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Customers.AsNoTracking().Where(c => c.StoreId == storeId);

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(c => c.Name.Contains(search)
                || (c.Phone != null && c.Phone.Contains(search))
                || (c.Email != null && c.Email.Contains(search)));
        }

        query = sort?.ToLowerInvariant() switch
        {
            "name_asc" => query.OrderBy(c => c.Name),
            "name_desc" => query.OrderByDescending(c => c.Name),
            "spent_desc" => query.OrderByDescending(c => c.TotalSpent),
            "spent_asc" => query.OrderBy(c => c.TotalSpent),
            "orders_desc" => query.OrderByDescending(c => c.TotalOrders),
            "orders_asc" => query.OrderBy(c => c.TotalOrders),
            "recent_desc" => query.OrderByDescending(c => c.LastOrderDate),
            "recent_asc" => query.OrderBy(c => c.LastOrderDate),
            _ => query.OrderByDescending(c => c.CreatedAt)
        };

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CustomerListItemDto(
                c.Id, c.Name, c.Phone, c.Email, c.TotalOrders, c.TotalSpent, c.LastOrderDate))
            .ToListAsync(cancellationToken);

        return new PagedResult<CustomerListItemDto>(items, total, page, pageSize);
    }

    public Task<CustomerEditDto?> GetForEditAsync(
        Guid storeId,
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.Customers.AsNoTracking()
            .Where(c => c.Id == id && c.StoreId == storeId)
            .Select(c => new CustomerEditDto(c.Id, c.Name, c.Phone, c.Email, c.Address))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<CustomerOptionDto>> GetOptionsAsync(
        Guid storeId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Customers.AsNoTracking()
            .Where(c => c.StoreId == storeId)
            .Select(c => new CustomerOptionDto(c.Id, c.Name, c.Phone))
            .ToListAsync(cancellationToken);
    }
}
