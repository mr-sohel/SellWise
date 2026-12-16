using Microsoft.EntityFrameworkCore;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Application.Features.Products;
using SellWise.Domain.Entities;

namespace SellWise.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly AppDbContext _db;

    public ProductRepository(AppDbContext db) => _db = db;

    public void Add(Product product) => _db.Products.Add(product);

    public Task<Product?> GetByIdAsync(Guid storeId, Guid id, CancellationToken cancellationToken = default) =>
        _db.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.StoreId == storeId, cancellationToken);

    public async Task<IReadOnlyList<Product>> GetActiveByIdsAsync(
        Guid storeId,
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        return await _db.Products.AsNoTracking()
            .Where(p => ids.Contains(p.Id) && p.StoreId == storeId && p.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<ProductListItemDto>> GetPagedAsync(
        Guid storeId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Products.AsNoTracking()
            .Where(p => p.StoreId == storeId && p.IsActive);

        if (!string.IsNullOrEmpty(search))
            query = query.Where(p => p.Name.Contains(search) || (p.Sku != null && p.Sku.Contains(search)));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductListItemDto(
                p.Id, p.Name, p.Sku, p.SellingPrice, p.StockQuantity, p.LowStockThreshold, p.Unit))
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductListItemDto>(items, total, page, pageSize);
    }

    public Task<ProductEditDto?> GetForEditAsync(
        Guid storeId,
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.Products.AsNoTracking()
            .Where(p => p.Id == id && p.StoreId == storeId)
            .Select(p => new ProductEditDto(
                p.Id, p.Name, p.Sku, p.Category, p.CostPrice, p.SellingPrice,
                p.StockQuantity, p.LowStockThreshold, p.Unit, p.Version))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<ProductOptionDto>> GetOptionsAsync(
        Guid storeId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Products.AsNoTracking()
            .Where(p => p.StoreId == storeId && p.IsActive)
            .Select(p => new ProductOptionDto(
                p.Id, p.Name, p.Sku, p.Category ?? "Uncategorized", p.SellingPrice, p.StockQuantity))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Product>> GetLowStockAsync(
        Guid storeId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Products.AsNoTracking()
            .Where(p => p.StoreId == storeId && p.IsActive && p.StockQuantity <= p.LowStockThreshold)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountLowStockAsync(Guid storeId, CancellationToken cancellationToken = default) =>
        _db.Products.CountAsync(
            p => p.StoreId == storeId && p.IsActive && p.StockQuantity <= p.LowStockThreshold,
            cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetHealthyOrInactiveProductIdsAsync(
        Guid storeId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Products.AsNoTracking()
            .Where(p => p.StoreId == storeId && (!p.IsActive || p.StockQuantity > p.LowStockThreshold))
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<UpdateOutcome> UpdateDetailsAsync(
        Guid storeId,
        Guid id,
        int expectedVersion,
        ProductDetailsData details,
        CancellationToken cancellationToken = default)
    {
        // Optimistic concurrency without a read-modify-write: the UPDATE only matches when the
        // version the editor opened is still current.
        var rows = await _db.Products
            .Where(p => p.Id == id && p.StoreId == storeId && p.Version == expectedVersion)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.Name, details.Name)
                .SetProperty(p => p.Sku, details.Sku)
                .SetProperty(p => p.Category, details.Category)
                .SetProperty(p => p.CostPrice, details.CostPrice)
                .SetProperty(p => p.SellingPrice, details.SellingPrice)
                .SetProperty(p => p.LowStockThreshold, details.LowStockThreshold)
                .SetProperty(p => p.Unit, details.Unit)
                .SetProperty(p => p.Version, expectedVersion + 1)
                .SetProperty(p => p.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        if (rows > 0)
            return UpdateOutcome.Updated;

        var exists = await _db.Products.AnyAsync(
            p => p.Id == id && p.StoreId == storeId,
            cancellationToken);

        return exists ? UpdateOutcome.Conflict : UpdateOutcome.NotFound;
    }

    public async Task<bool> SoftDeleteAsync(
        Guid storeId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var rows = await _db.Products
            .Where(p => p.Id == id && p.StoreId == storeId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.IsActive, false), cancellationToken);

        return rows > 0;
    }

    public async Task<bool> TryDecrementStockAsync(
        Guid storeId,
        Guid id,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        // The database checks and decrements in one statement, so two cashiers can't both sell
        // the last unit.
        var rows = await _db.Products
            .Where(p => p.Id == id && p.StoreId == storeId && p.StockQuantity >= quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.StockQuantity, p => p.StockQuantity - quantity)
                .SetProperty(p => p.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        return rows > 0;
    }

    public async Task<bool> TryIncrementStockAsync(
        Guid storeId,
        Guid id,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        var rows = await _db.Products
            .Where(p => p.Id == id && p.StoreId == storeId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.StockQuantity, p => p.StockQuantity + quantity)
                .SetProperty(p => p.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        return rows > 0;
    }

    public async Task<bool> TryRestockAsync(
        Guid storeId,
        Guid id,
        int quantity,
        int maxStock,
        CancellationToken cancellationToken = default)
    {
        // The cap is enforced in the UPDATE so a concurrent sale can't push the value past it.
        var rows = await _db.Products
            .Where(p => p.Id == id && p.StoreId == storeId && p.IsActive
                && p.StockQuantity <= maxStock - quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.StockQuantity, p => p.StockQuantity + quantity)
                .SetProperty(p => p.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        return rows > 0;
    }
}
