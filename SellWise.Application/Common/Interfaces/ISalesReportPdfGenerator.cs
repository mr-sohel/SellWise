using SellWise.Application.Features.Reports;

namespace SellWise.Application.Common.Interfaces;

/// <summary>Renders the sales report PDF. QuestPDF stays in Infrastructure.</summary>
public interface ISalesReportPdfGenerator
{
    byte[] Generate(SalesReportPdfModel model);
}
