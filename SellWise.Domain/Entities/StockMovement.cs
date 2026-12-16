using SellWise.Domain.Contracts;

namespace SellWise.Domain.Entities;

/// <summary>
/// Immutable stock ledger row. Every change to Product.StockQuantity writes one movement in the
/// same transaction, so the current stock can be reconciled from the history.
/// </summary>
public class StockMovement : IAggregateRoot<Guid> {
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    /// <summary>Signed change: negative for sales/re-opens, positive for restocks/cancels/returns.</summary>
    public int Delta { get; set; }
    public string Reason { get; set; } = string.Empty;

    /// <summary>Order id for sale/cancel/return/re-open; null for restocks and opening balances.</summary>
    public Guid? ReferenceId { get; set; }
    public string? UserId { get; set; }

    /// <summary>Product.StockQuantity immediately after this movement.</summary>
    public int BalanceAfter { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
