using SellWise.Application.Features.Reports;

namespace SellWise.Application.Contracts;

/// <summary>Read-only sales aggregate, implemented with plain ADO.NET in Infrastructure.</summary>
public interface ISalesReportReader {
    Task<SalesSummaryDto> GetSummaryAsync(
        Guid storeId,
        DateTime since,
        CancellationToken cancellationToken = default);
}
