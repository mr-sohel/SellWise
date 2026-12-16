using SellWise.Application.Features.Reports;

namespace SellWise.Application.Contracts;

/// <summary>Cross-aggregate read model for revenue, margin and inventory valuation.</summary>
public interface IProfitReportReader {
    Task<ProfitReportDto> GetAsync(
        Guid storeId,
        DateTime since,
        int days,
        CancellationToken cancellationToken = default);
}
