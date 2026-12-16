using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Features.Reports;

namespace SellWise.Infrastructure.Persistence;

/// <summary>Renders the existing sales-report PDF; QuestPDF stays out of the Web layer.</summary>
public sealed class QuestPdfSalesReportGenerator : ISalesReportPdfGenerator
{
    private const int MaxRowsInPdf = 50;

    public byte[] Generate(SalesReportPdfModel model)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(11));

                page.Header().Element(ComposeHeader);
                page.Content().Element(ComposeContent);
                page.Footer().Element(ComposeFooter);

                void ComposeHeader(IContainer headerContainer)
                {
                    headerContainer.Row(row =>
                    {
                        row.RelativeItem().Column(column =>
                        {
                            column.Item().Text("SellWise Sales Report")
                                .FontSize(20)
                                .SemiBold()
                                .FontColor(Colors.Blue.Darken2);
                            column.Item().Text(
                                $"Period: Last {model.Days} Days ({model.StartDate:MMM dd, yyyy} - {model.GeneratedAt:MMM dd, yyyy})");
                        });
                        row.ConstantItem(100).AlignRight()
                            .Text($"Generated: {model.GeneratedAt:yyyy-MM-dd} (UTC)");
                    });
                }

                void ComposeContent(IContainer contentContainer)
                {
                    contentContainer.PaddingVertical(1, Unit.Centimetre).Column(column =>
                    {
                        column.Spacing(20);

                        column.Item().Row(row =>
                        {
                            row.RelativeItem().Text($"Total Orders: {model.Summary.TotalOrders}")
                                .FontSize(14)
                                .SemiBold();
                            row.RelativeItem().AlignRight().Text($"Total Revenue: ৳{model.Summary.TotalRevenue:N0}")
                                .FontSize(14)
                                .SemiBold();
                        });

                        column.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(120);
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                            });

                            table.Header(header =>
                            {
                                header.Cell().Text("Date").SemiBold();
                                header.Cell().Text("Customer Name").SemiBold();
                                header.Cell().Text("Status").SemiBold();
                                header.Cell().AlignRight().Text("Total").SemiBold();

                                header.Cell().ColumnSpan(4)
                                    .PaddingTop(5).BorderBottom(1).BorderColor(Colors.Black);
                            });

                            foreach (var order in model.Orders)
                            {
                                table.Cell().PaddingVertical(5).Text(order.OrderDate.ToString("MMM dd, yyyy HH:mm"));
                                table.Cell().PaddingVertical(5).Text(order.CustomerName ?? "Walk-in");
                                table.Cell().PaddingVertical(5).Text(order.Status);
                                table.Cell().PaddingVertical(5).AlignRight().Text($"৳{order.Total:N0}");
                            }
                        });

                        if (model.Summary.TotalOrders > MaxRowsInPdf)
                        {
                            column.Item().Text(
                                    $"* Showing the {MaxRowsInPdf} most recent orders out of {model.Summary.TotalOrders}.")
                                .FontSize(9)
                                .FontColor(Colors.Grey.Medium);
                        }
                    });
                }

                void ComposeFooter(IContainer footerContainer)
                {
                    footerContainer.AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                }
            });
        });

        return document.GeneratePdf();
    }
}
