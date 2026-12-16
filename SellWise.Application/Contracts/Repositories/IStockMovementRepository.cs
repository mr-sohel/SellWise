using SellWise.Application.Features.Products;
using SellWise.Domain.Entities;

namespace SellWise.Application.Contracts.Repositories;

/// <summary>Focused repository for the stock ledger. Not a generic CRUD repository.</summary>
public interface IStockMovementRepository {
    void Add(StockMovement movement);

    Task<IReadOnlyList<StockMovementDto>> GetForProductAsync(
        Guid storeId,
        Guid productId,
        int take,
        CancellationToken cancellationToken = default);

    /// <summary>Sum of all movements for one product; should equal the current stock.</summary>
    Task<int> SumDeltaAsync(
        Guid storeId,
        Guid productId,
        CancellationToken cancellationToken = default);
}
