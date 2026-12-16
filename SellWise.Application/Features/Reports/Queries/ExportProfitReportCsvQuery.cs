using Cortex.Mediator.Queries;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Reports.Queries;

public sealed record ExportProfitReportCsvQuery(Guid StoreId, int Days)
    : IQuery<Result<ReportFileDto>>;

public sealed class ExportProfitReportCsvQueryHandler
    : IQueryHandler<ExportProfitReportCsvQuery, Result<ReportFileDto>> {
    private readonly IProfitReportReader _reader;

    public ExportProfitReportCsvQueryHandler(IProfitReportReader reader) => _reader = reader;

    public async Task<Result<ReportFileDto>> Handle(
        ExportProfitReportCsvQuery query,
        CancellationToken cancellationToken) {
        var days = ReportPeriods.Normalize(query.Days);
        var since = DateTime.UtcNow.AddDays(-days);
        var report = await _reader.GetAsync(query.StoreId, since, days, cancellationToken);

        var content = ProfitReportCsv.Generate(report);
        var fileName = $"SellWise_Profit_{days}Days.csv";

        return Result<ReportFileDto>.Success(
            new ReportFileDto(content, fileName, "text/csv"));
    }
}
