using SellWise.Application.Common.Models;
using SellWise.Application.Features.Products;
using SellWise.Domain.Contracts;
using SellWise.Domain.Entities;

namespace SellWise.Application.Contracts.Repositories;

/// <summary>
/// Product persistence. Store-scoped methods are the ones handlers should use; the generic
/// <see cref="IRepository{TAggregateRoot,TKey}"/> methods are shared CRUD primitives.
/// </summary>
public interface IProductRepository : IRepository<Product, Guid> {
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

    Task<bool> TryDecrementStockAsync(
        Guid storeId,
        Guid id,
        int quantity,
        CancellationToken cancellationToken = default);

    Task<bool> TryIncrementStockAsync(
        Guid storeId,
        Guid id,
        int quantity,
        CancellationToken cancellationToken = default);

    Task<bool> TryRestockAsync(
        Guid storeId,
        Guid id,
        int quantity,
        int maxStock,
        CancellationToken cancellationToken = default);
}
