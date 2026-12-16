using System.Security.Claims;
using Cortex.Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SellWise.Application.Common.Models;
using SellWise.Application.Features.Auth.Commands;
using SellWise.Application.Features.Auth.Queries;
using SellWise.Application.Features.Stores;
using SellWise.Web.Authorization;
using SellWise.Web.Infrastructure;
using SellWise.Web.ViewModels.Auth;

namespace SellWise.Web.Controllers;

[AutoValidateAntiforgeryToken]
public class AuthController : Controller
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> Login()
    {
        var redirect = await RedirectIfAuthenticatedAsync();
        return redirect ?? View();
    }

    [HttpPost, EnableRateLimiting(RateLimiting.AuthPolicy)]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _mediator.SendAsync(
            new LoginCommand(model.Email!, model.Password!),
            HttpContext.RequestAborted);

        if (!result.IsSuccess)
        {
            AddErrors(result);
            return View(model);
        }

        if (result.Value is { } session)
        {
            SetActiveStore(session.StoreId);
            return RedirectToHome(session.Role);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public async Task<IActionResult> Signup()
    {
        var redirect = await RedirectIfAuthenticatedAsync();
        return redirect ?? View();
    }

    /// <summary>Creates a user and their first store in one transaction; the user becomes its owner.</summary>
    [HttpPost, EnableRateLimiting(RateLimiting.AuthPolicy)]
    public async Task<IActionResult> Signup(SignupViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _mediator.SendAsync(
            new SignupCommand(
                model.Email!,
                model.Password!,
                model.StoreName!,
                model.OwnerName!),
            HttpContext.RequestAborted);

        if (!result.IsSuccess)
        {
            AddErrors(result);
            return View(model);
        }

        SetActiveStore(result.Value.StoreId);
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _mediator.SendAsync(new LogoutCommand(), HttpContext.RequestAborted);
        HttpContext.Session.Clear();
        return RedirectToAction(nameof(Login));
    }

    /// <summary>Only users who already own a store may create additional stores.</summary>
    [HttpPost, Authorize]
    public async Task<IActionResult> CreateStore(CreateStoreViewModel model, string returnUrl = "/")
    {
        var userId = CurrentUserId();
        if (userId == null)
            return RedirectToAction(nameof(Login));

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Store name is required.";
            return RedirectToAction("Index", "Dashboard");
        }

        var result = await _mediator.SendAsync(
            new CreateStoreCommand(userId, model.StoreName!),
            HttpContext.RequestAborted);

        if (!result.IsSuccess)
        {
            TempData["ErrorMessage"] = result.Errors.FirstOrDefault()?.Message;
            return result.Errors.Any(error => error.Code == "Auth.NotOwner")
                ? RedirectToAction("Index", "Order")
                : RedirectToAction("Index", "Dashboard");
        }

        SetActiveStore(result.Value.StoreId);
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> SwitchStore(Guid storeId, string returnUrl = "/")
    {
        var userId = CurrentUserId();
        if (userId == null)
            return RedirectToAction(nameof(Login));

        var result = await _mediator.SendAsync(
            new SwitchStoreCommand(userId, storeId),
            HttpContext.RequestAborted);

        if (!result.IsSuccess)
            return RedirectToAction("Index", "Dashboard");

        SetActiveStore(result.Value.StoreId);

        // Staff can't open owner pages, so send them to the POS instead of the page they were on.
        if (result.Value.Role != StoreRoles.Owner || !Url.IsLocalUrl(returnUrl))
            return RedirectToHome(result.Value.Role);

        return LocalRedirect(returnUrl);
    }

    private async Task<IActionResult?> RedirectIfAuthenticatedAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
            return null;

        var userId = CurrentUserId();
        if (userId == null)
            return null;

        var result = await _mediator.SendAsync(
            new RedirectIfAuthenticatedQuery(userId),
            HttpContext.RequestAborted);

        if (!result.IsSuccess || result.Value == null)
        {
            await _mediator.SendAsync(new LogoutCommand(), HttpContext.RequestAborted);
            return null;
        }

        SetActiveStore(result.Value.StoreId);
        return RedirectToHome(result.Value.Role);
    }

    private string? CurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier);

    private void SetActiveStore(Guid storeId) =>
        HttpContext.Session.SetString(BaseController.ActiveStoreSessionKey, storeId.ToString());

    private IActionResult RedirectToHome(string role) =>
        role == StoreRoles.Owner
            ? RedirectToAction("Index", "Dashboard")
            : RedirectToAction("Index", "Order");

    private void AddErrors(Result result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(error.PropertyName ?? string.Empty, error.Message);
    }

    private void AddErrors<T>(Result<T> result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(error.PropertyName ?? string.Empty, error.Message);
    }
}
