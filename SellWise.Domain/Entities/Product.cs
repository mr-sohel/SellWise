using SellWise.Domain.Contracts;

namespace SellWise.Domain.Entities;

public class Product : IAggregateRoot<Guid> {
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public string? Category { get; set; }

    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public int StockQuantity { get; set; }
    public int LowStockThreshold { get; set; } = 10;
    public string Unit { get; set; } = "pcs";
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Optimistic concurrency token for the edit form, bumped on every edit. Not a SQL rowversion on
    /// purpose: stock changes on every sale, and a rowversion would make every edit conflict.
    /// </summary>
    public int Version { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
