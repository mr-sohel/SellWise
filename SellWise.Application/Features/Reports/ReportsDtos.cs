namespace SellWise.Application.Features.Reports;

public sealed record SalesSummaryDto(int TotalOrders, decimal TotalRevenue);

public sealed record SalesReportOrderDto(
    DateTime OrderDate,
    string? CustomerName,
    string Status,
    decimal Total);

public sealed record SalesReportPdfModel(
    int Days,
    DateTime StartDate,
    DateTime GeneratedAt,
    SalesSummaryDto Summary,
    IReadOnlyList<SalesReportOrderDto> Orders);

public sealed record ReportFileDto(byte[] Content, string FileName, string ContentType);
