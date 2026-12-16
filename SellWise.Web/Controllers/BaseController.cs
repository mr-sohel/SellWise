using System.Security.Claims;
using Cortex.Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SellWise.Application.Common.Models;
using SellWise.Application.Features.Stores.Queries;
using SellWise.Web.Authorization;

namespace SellWise.Web.Controllers;

/// <summary>
/// Base class for every store-scoped controller. Before each action it resolves the
/// user's active store and role, so actions can rely on <see cref="StoreId"/> and
/// <see cref="IsOwner"/> instead of re-querying memberships. The layout data is loaded only
/// when the action actually renders a view.
/// </summary>
[Authorize]
[AutoValidateAntiforgeryToken]
public abstract class BaseController : Controller
{
    public const string ActiveStoreSessionKey = "ActiveStoreId";

    private readonly IMediator _mediator;

    protected BaseController(IMediator mediator) => _mediator = mediator;

    /// <summary>The store the current user is working in. Every query must filter by it.</summary>
    protected Guid StoreId { get; private set; }

    protected string? UserId { get; private set; }

    protected string Role { get; private set; } = StoreRoles.Staff;

    protected bool IsOwner => Role == StoreRoles.Owner;

    public override async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (UserId == null)
        {
            context.Result = RedirectToAction("Login", "Auth");
            return;
        }

        Guid? preferredStoreId = Guid.TryParse(
            HttpContext.Session.GetString(ActiveStoreSessionKey), out var sessionStoreId)
            ? sessionStoreId
            : null;

        var resolved = await _mediator.SendAsync(
            new ResolveActiveStoreQuery(UserId, preferredStoreId),
            HttpContext.RequestAborted);

        var active = resolved.IsSuccess ? resolved.Value : null;
        if (active == null)
        {
            HttpContext.Session.Remove(ActiveStoreSessionKey);
            context.Result = RedirectToAction("Login", "Auth");
            return;
        }

        StoreId = active.StoreId;
        Role = active.Role;

        // Refresh the session when it had expired or was missing; the cookie is still valid.
        if (!string.Equals(
                HttpContext.Session.GetString(ActiveStoreSessionKey),
                StoreId.ToString(),
                StringComparison.Ordinal))
        {
            HttpContext.Session.SetString(ActiveStoreSessionKey, StoreId.ToString());
        }

        ViewData["CurrentStoreRole"] = Role;
        ViewData["ActiveStoreId"] = StoreId.ToString();

        var ownerOnly = context.ActionDescriptor.EndpointMetadata
            .OfType<OwnerOnlyAttribute>()
            .Any();

        if (ownerOnly && !IsOwner)
        {
            context.Result = IsAjaxRequest()
                ? StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = "Only the store owner can do this." })
                : DenyAndRedirect();
            return;
        }

        await base.OnActionExecutionAsync(context, next);
    }

    public override async Task OnResultExecutionAsync(
        ResultExecutingContext context,
        ResultExecutionDelegate next)
    {
        // The shared layout needs the store switcher and unread-alert badge, but redirects and
        // JSON responses should not pay for those queries.
        if (context.Result is ViewResult && UserId != null)
        {
            var layout = await _mediator.SendAsync(
                new GetLayoutContextQuery(UserId, StoreId),
                context.HttpContext.RequestAborted);

            if (layout.IsSuccess)
            {
                ViewData["LayoutStores"] = layout.Value.Stores;
                ViewData["UnreadAlerts"] = layout.Value.UnreadAlertCount;
            }
        }

        await base.OnResultExecutionAsync(context, next);
    }

    protected void AddErrors(Result result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(error.PropertyName ?? string.Empty, error.Message);
    }

    protected void AddErrors<T>(Result<T> result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(error.PropertyName ?? string.Empty, error.Message);
    }

    private bool IsAjaxRequest() =>
        Request.Headers.XRequestedWith == "XMLHttpRequest";

    private IActionResult DenyAndRedirect()
    {
        TempData["ErrorMessage"] = "Only the store owner can access that page.";
        return RedirectToAction("Index", "Order");
    }
}
