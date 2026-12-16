namespace SellWise.Application.Features.Reports;

public sealed record ProfitReportDto(
    int Days,
    DateTime StartDate,
    DateTime GeneratedAt,
    int Orders,
    int UnitsSold,
    decimal Revenue,
    decimal CostOfGoodsSold,
    decimal GrossProfit,
    decimal MarginPercent,
    decimal InventoryValueAtCost,
    decimal InventoryValueAtRetail,
    IReadOnlyList<ProductProfitDto> Products,
    IReadOnlyList<DeadStockDto> DeadStock);

public sealed record ProductProfitDto(
    string ProductName,
    int UnitsSold,
    decimal Revenue,
    decimal CostOfGoodsSold,
    decimal GrossProfit,
    decimal MarginPercent,
    int StockQuantity,
    decimal StockValueAtCost);

public sealed record DeadStockDto(
    string ProductName,
    int StockQuantity,
    decimal StockValueAtCost);
