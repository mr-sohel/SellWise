using SellWise.Application.Common.Models;
using SellWise.Application.Features.Products;
using SellWise.Domain.Entities;

namespace SellWise.Application.Common.Interfaces;

/// <summary>
/// Reads and writes for the Product aggregate. Every method that touches store-owned data takes
/// the store id and filters by it. Stock changes use conditional UPDATE statements in the
/// implementation so two cashiers cannot oversell the last unit.
/// </summary>
public interface IProductRepository
{
    void Add(Product product);

    Task<Product?> GetByIdAsync(Guid storeId, Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Product>> GetActiveByIdsAsync(
        Guid storeId,
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ProductListItemDto>> GetPagedAsync(
        Guid storeId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ProductEditDto?> GetForEditAsync(Guid storeId, Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductOptionDto>> GetOptionsAsync(Guid storeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Product>> GetLowStockAsync(Guid storeId, CancellationToken cancellationToken = default);

    Task<int> CountLowStockAsync(Guid storeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetHealthyOrInactiveProductIdsAsync(
        Guid storeId,
        CancellationToken cancellationToken = default);

    Task<UpdateOutcome> UpdateDetailsAsync(
        Guid storeId,
        Guid id,
        int expectedVersion,
        ProductDetailsData details,
        CancellationToken cancellationToken = default);

    Task<bool> SoftDeleteAsync(Guid storeId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Conditional decrement: returns false when stock is insufficient.</summary>
    Task<bool> TryDecrementStockAsync(
        Guid storeId,
        Guid id,
        int quantity,
        CancellationToken cancellationToken = default);

    /// <summary>Unconditional increment used when a sale is cancelled or returned.</summary>
    Task<bool> TryIncrementStockAsync(
        Guid storeId,
        Guid id,
        int quantity,
        CancellationToken cancellationToken = default);

    /// <summary>Atomic restock with the stock cap enforced in the UPDATE.</summary>
    Task<bool> TryRestockAsync(
        Guid storeId,
        Guid id,
        int quantity,
        int maxStock,
        CancellationToken cancellationToken = default);
}
