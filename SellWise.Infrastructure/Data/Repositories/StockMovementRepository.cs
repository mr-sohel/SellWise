using Microsoft.EntityFrameworkCore;
using SellWise.Application.Contracts.Repositories;
using SellWise.Application.Features.Products;
using SellWise.Domain.Entities;

namespace SellWise.Infrastructure.Data.Repositories;

public sealed class StockMovementRepository : IStockMovementRepository {
    private readonly AppDbContext _db;

    public StockMovementRepository(AppDbContext db) => _db = db;

    public void Add(StockMovement movement) => _db.StockMovements.Add(movement);

    public async Task<IReadOnlyList<StockMovementDto>> GetForProductAsync(
        Guid storeId,
        Guid productId,
        int take,
        CancellationToken cancellationToken = default) {
        return await _db.StockMovements.AsNoTracking()
            .Where(m => m.StoreId == storeId && m.ProductId == productId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(take)
            .Select(m => new StockMovementDto(
                m.Id,
                m.CreatedAt,
                m.Reason,
                m.Delta,
                m.BalanceAfter,
                m.ReferenceId,
                m.UserId))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> SumDeltaAsync(
        Guid storeId,
        Guid productId,
        CancellationToken cancellationToken = default) {
        return await _db.StockMovements
            .Where(m => m.StoreId == storeId && m.ProductId == productId)
            .SumAsync(m => (int?)m.Delta, cancellationToken) ?? 0;
    }
}
