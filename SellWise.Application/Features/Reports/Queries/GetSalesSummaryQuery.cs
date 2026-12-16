using Cortex.Mediator.Queries;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Features.Reports.Queries;

public static class ReportPeriods
{
    public static readonly IReadOnlyList<int> Allowed = new[] { 7, 30, 90, 365 };

    public static int Normalize(int days) => Allowed.Contains(days) ? days : 30;
}

public sealed record GetSalesSummaryQuery(Guid StoreId, int Days)
    : IQuery<Result<SalesSummaryDto>>;

public sealed class GetSalesSummaryQueryHandler
    : IQueryHandler<GetSalesSummaryQuery, Result<SalesSummaryDto>>
{
    private readonly ISalesReportReader _reader;

    public GetSalesSummaryQueryHandler(ISalesReportReader reader) => _reader = reader;

    public async Task<Result<SalesSummaryDto>> HandleAsync(
        GetSalesSummaryQuery query,
        CancellationToken cancellationToken)
    {
        var days = ReportPeriods.Normalize(query.Days);
        var since = DateTime.UtcNow.AddDays(-days);
        var summary = await _reader.GetSummaryAsync(query.StoreId, since, cancellationToken);

        return Result<SalesSummaryDto>.Success(summary);
    }
}
