using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using SellWise.Application.Features.Alerts.Commands;
using SellWise.Application.Features.Alerts.Queries;
using SellWise.Web.Authorization;
using SellWise.Web.Mapping;

namespace SellWise.Web.Controllers;

[OwnerOnly]
public class AlertController : BaseController
{
    private readonly IMediator _mediator;

    public AlertController(IMediator mediator) : base(mediator) => _mediator = mediator;

    public async Task<IActionResult> Index(bool showUnreadOnly = false)
    {
        // Alerts are derived from current stock levels, so refresh them on every visit.
        await _mediator.SendAsync(
            new SyncInventoryAlertsCommand(StoreId), HttpContext.RequestAborted);

        var result = await _mediator.SendAsync(
            new GetAlertsQuery(StoreId, showUnreadOnly), HttpContext.RequestAborted);

        ViewData["ShowUnreadOnly"] = showUnreadOnly;

        var alerts = result.IsSuccess
            ? result.Value.Select(alert => alert.ToViewModel()).ToList()
            : new List<SellWise.Web.ViewModels.Alert.AlertViewModel>();

        return View(alerts);
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllRead()
    {
        await _mediator.SendAsync(
            new MarkAllAlertsReadCommand(StoreId), HttpContext.RequestAborted);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> MarkRead(Guid id)
    {
        await _mediator.SendAsync(
            new MarkAlertReadCommand(StoreId, id), HttpContext.RequestAborted);

        return RedirectToAction(nameof(Index));
    }
}
