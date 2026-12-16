namespace SellWise.Application.Features.Products;

public sealed record ProductListItemDto(
    Guid Id,
    string Name,
    string? Sku,
    decimal SellingPrice,
    int StockQuantity,
    int LowStockThreshold,
    string Unit);

public sealed record ProductEditDto(
    Guid Id,
    string Name,
    string? Sku,
    string? Category,
    decimal CostPrice,
    decimal SellingPrice,
    int StockQuantity,
    int LowStockThreshold,
    string Unit,
    int Version);

public sealed record ProductOptionDto(
    Guid Id,
    string Name,
    string? Sku,
    string Category,
    decimal SellingPrice,
    int StockQuantity);

public sealed record ProductDetailsData(
    string Name,
    string? Sku,
    string? Category,
    decimal CostPrice,
    decimal SellingPrice,
    int LowStockThreshold,
    string Unit);

public sealed record RestockResultDto(bool Success, int NewStock, string Message);

public enum UpdateOutcome
{
    Updated,
    NotFound,
    Conflict
}
