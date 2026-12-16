using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using SellWise.Application.Features.Settings.Commands;
using SellWise.Application.Features.Settings.Queries;
using SellWise.Web.Authorization;
using SellWise.Web.Mapping;
using SellWise.Web.ViewModels.Settings;

namespace SellWise.Web.Controllers;

public class SettingsController : BaseController
{
    private readonly IMediator _mediator;

    public SettingsController(IMediator mediator) : base(mediator) => _mediator = mediator;

    public async Task<IActionResult> Index()
    {
        if (UserId == null)
            return RedirectToAction("Login", "Auth");

        var result = await _mediator.SendAsync(
            new GetProfileQuery(UserId, StoreId, Role), HttpContext.RequestAborted);

        if (!result.IsSuccess)
            return RedirectToAction("Login", "Auth");

        return View("Index", result.Value.ToViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> UpdateProfile(ProfileViewModel model)
    {
        if (UserId == null)
            return RedirectToAction("Login", "Auth");

        var result = await _mediator.SendAsync(
            new UpdateProfileCommand(
                UserId,
                StoreId,
                IsOwner,
                model.StoreName,
                model.OwnerName),
            HttpContext.RequestAborted);

        if (!result.IsSuccess)
        {
            AddErrors(result);
            return await Index();
        }

        TempData["Success"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return await Index();

        if (UserId == null)
            return RedirectToAction("Login", "Auth");

        var result = await _mediator.SendAsync(
            new ChangePasswordCommand(UserId, model.CurrentPassword!, model.NewPassword!),
            HttpContext.RequestAborted);

        if (!result.IsSuccess)
        {
            AddErrors(result);
            return await Index();
        }

        TempData["Success"] = "Password changed successfully.";
        return RedirectToAction(nameof(Index));
    }

    [OwnerOnly]
    public async Task<IActionResult> Staff()
    {
        var result = await _mediator.SendAsync(
            new GetStaffQuery(StoreId), HttpContext.RequestAborted);

        var staff = result.IsSuccess
            ? result.Value.Select(member => member.ToViewModel()).ToList()
            : new List<StaffMemberViewModel>();

        return View("Staff", staff);
    }

    /// <summary>
    /// Adds a staff member to the active store. If the email already has an account it is
    /// linked to this store; otherwise a new account is created with the given password.
    /// </summary>
    [HttpPost, OwnerOnly]
    public async Task<IActionResult> AddStaff(AddStaffViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please fill in all required fields.";
            return RedirectToAction(nameof(Staff));
        }

        var result = await _mediator.SendAsync(
            new AddStaffCommand(StoreId, model.Email, model.FullName, model.Password),
            HttpContext.RequestAborted);

        if (!result.IsSuccess)
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(error => error.Message));
            return RedirectToAction(nameof(Staff));
        }

        TempData["Success"] = $"{model.FullName} was added as staff.";
        return RedirectToAction(nameof(Staff));
    }

    [HttpPost, OwnerOnly]
    public async Task<IActionResult> RemoveStaff(string userId)
    {
        var result = await _mediator.SendAsync(
            new RemoveStaffCommand(StoreId, userId), HttpContext.RequestAborted);

        var removed = result.IsSuccess && result.Value;
        TempData[removed ? "Success" : "Error"] = removed
            ? "Staff member removed from the store."
            : "That member could not be removed.";

        return RedirectToAction(nameof(Staff));
    }
}
