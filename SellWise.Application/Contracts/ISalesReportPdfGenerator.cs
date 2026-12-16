using SellWise.Application.Features.Reports;

namespace SellWise.Application.Contracts;

/// <summary>Renders the sales report PDF. QuestPDF stays in Infrastructure.</summary>
public interface ISalesReportPdfGenerator {
    byte[] Generate(SalesReportPdfModel model);
}
