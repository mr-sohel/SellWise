using System.Globalization;
using System.Text;

namespace SellWise.Application.Features.Reports;

/// <summary>Writes the product table as CSV. No PDF/browser dependency, so it stays in Application.</summary>
public static class ProfitReportCsv {
    public static byte[] Generate(ProfitReportDto report) {
        var builder = new StringBuilder();
        builder.AppendLine(
            "Product,Units Sold,Revenue,COGS,Gross Profit,Margin %,Stock Quantity,Stock Value (Cost)");

        foreach (var row in report.Products) {
            builder.Append(Escape(row.ProductName)).Append(',')
                .Append(row.UnitsSold.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(Money(row.Revenue)).Append(',')
                .Append(Money(row.CostOfGoodsSold)).Append(',')
                .Append(Money(row.GrossProfit)).Append(',')
                .Append(row.MarginPercent.ToString("0.0", CultureInfo.InvariantCulture)).Append(',')
                .Append(row.StockQuantity.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(Money(row.StockValueAtCost))
                .AppendLine();
        }

        // A UTF-8 BOM lets Excel open non-ASCII product names correctly.
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(builder.ToString());
    }

    private static string Money(decimal value) =>
        value.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Escape(string value) {
        if (!value.Contains('"') && !value.Contains(',') && !value.Contains('\n') && !value.Contains('\r'))
            return value;

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
