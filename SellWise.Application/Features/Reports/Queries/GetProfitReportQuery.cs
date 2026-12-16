using Cortex.Mediator.Queries;
using SellWise.Application.Common.Models;
using SellWise.Application.Contracts;

namespace SellWise.Application.Features.Reports.Queries;

public sealed record GetProfitReportQuery(Guid StoreId, int Days)
    : IQuery<Result<ProfitReportDto>>;

public sealed class GetProfitReportQueryHandler
    : IQueryHandler<GetProfitReportQuery, Result<ProfitReportDto>> {
    private readonly IProfitReportReader _reader;

    public GetProfitReportQueryHandler(IProfitReportReader reader) => _reader = reader;

    public async Task<Result<ProfitReportDto>> Handle(
        GetProfitReportQuery query,
        CancellationToken cancellationToken) {
        var days = ReportPeriods.Normalize(query.Days);
        var since = DateTime.UtcNow.AddDays(-days);
        var report = await _reader.GetAsync(query.StoreId, since, days, cancellationToken);

        return Result<ProfitReportDto>.Success(report);
    }
}
