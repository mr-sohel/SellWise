using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using SellWise.Application.Features.Reports.Queries;
using SellWise.Web.Authorization;
using SellWise.Web.Mapping;
using SellWise.Web.ViewModels.Report;

namespace SellWise.Web.Controllers;

[OwnerOnly]
public class ReportController : BaseController
{
    private readonly IMediator _mediator;

    public ReportController(IMediator mediator) : base(mediator) => _mediator = mediator;

    public async Task<IActionResult> Index()
    {
        // Totals come from the ADO.NET report query; see AdoNetSalesReportReader.
        var result = await _mediator.SendAsync(
            new GetSalesSummaryQuery(StoreId, 30), HttpContext.RequestAborted);

        return View(result.IsSuccess
            ? result.Value.ToViewModel()
            : new ReportViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> ExportPdf(int days = 30)
    {
        var result = await _mediator.SendAsync(
            new ExportSalesReportQuery(StoreId, days), HttpContext.RequestAborted);

        return result.IsSuccess
            ? File(result.Value.Content, result.Value.ContentType, result.Value.FileName)
            : BadRequest();
    }
}
