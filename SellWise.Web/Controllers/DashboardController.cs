using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SellWise.Application.Features.Dashboard;
using SellWise.Application.Features.Dashboard.Queries;
using SellWise.Web.Authorization;
using SellWise.Web.Mapping;
using SellWise.Web.RateLimiting;
using SellWise.Web.ViewModels.Dashboard;

namespace SellWise.Web.Controllers;

[OwnerOnly]
[EnableRateLimiting(RateLimitPolicies.ExpensivePolicy)]
public class DashboardController : BaseController {
    private readonly IMediator _mediator;

    public DashboardController(IMediator mediator) : base(mediator) => _mediator = mediator;

    public async Task<IActionResult> Index(string range = "30d") {
        range = DashboardRange.Normalize(range);

        var result = await _mediator.QueryAsync(
            new GetDashboardOverviewQuery(StoreId, range), HttpContext.RequestAborted);

        ViewData["Range"] = range;
        return View(result.IsSuccess ? result.Value.ToViewModel() : new DashboardViewModel());
    }
}
