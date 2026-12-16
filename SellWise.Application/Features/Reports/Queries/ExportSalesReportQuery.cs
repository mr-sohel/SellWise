using Cortex.Mediator.Queries;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;
using SellWise.Application.Contracts.Repositories;

namespace SellWise.Application.Features.Reports.Queries;

public sealed record ExportSalesReportQuery(Guid StoreId, int Days)
    : IQuery<Result<ReportFileDto>>;

public sealed class ExportSalesReportQueryHandler
    : IQueryHandler<ExportSalesReportQuery, Result<ReportFileDto>> {
    private const int MaxRowsInPdf = 50;
    private readonly ISalesReportReader _reader;
    private readonly IOrderRepository _orders;
    private readonly ISalesReportPdfGenerator _pdf;

    public ExportSalesReportQueryHandler(
        ISalesReportReader reader,
        IApplicationUnitOfWork uow,
        ISalesReportPdfGenerator pdf) {
        _reader = reader;
        _orders = uow.Orders;
        _pdf = pdf;
    }

    public async Task<Result<ReportFileDto>> Handle(
        ExportSalesReportQuery query,
        CancellationToken cancellationToken) {
        var days = ReportPeriods.Normalize(query.Days);
        var startDate = DateTime.UtcNow.AddDays(-days);

        var summary = await _reader.GetSummaryAsync(
            query.StoreId, startDate, cancellationToken);

        var orders = await _orders.GetRecentForReportAsync(
            query.StoreId, startDate, MaxRowsInPdf, cancellationToken);

        var model = new SalesReportPdfModel(
            days,
            startDate,
            DateTime.UtcNow,
            summary,
            orders);

        var content = _pdf.Generate(model);
        var fileName = $"SellWise_Report_{days}Days.pdf";

        return Result<ReportFileDto>.Success(
            new ReportFileDto(content, fileName, "application/pdf"));
    }
}
