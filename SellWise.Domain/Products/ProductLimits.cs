namespace SellWise.Domain.Products;

/// <summary>Guard rails for stock quantities, shared by sales, restocks and the schema.</summary>
public static class ProductLimits {
    public const int MaxStock = 1_000_000;
    public const int MaxRestockQuantity = 100_000;
}
