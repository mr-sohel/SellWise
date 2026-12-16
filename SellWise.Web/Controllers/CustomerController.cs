using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using SellWise.Application.Features.Customers;
using SellWise.Application.Features.Customers.Commands;
using SellWise.Application.Features.Customers.Queries;
using SellWise.Web.Mapping;
using SellWise.Web.ViewModels.Customer;

namespace SellWise.Web.Controllers;

public class CustomerController : BaseController
{
    private const int PageSize = 20;
    private readonly IMediator _mediator;

    public CustomerController(IMediator mediator) : base(mediator) => _mediator = mediator;

    public async Task<IActionResult> Index(string search, string sort, int page = 1)
    {
        page = Math.Max(1, page);

        var result = await _mediator.SendAsync(
            new GetCustomersQuery(StoreId, search, sort, page, PageSize),
            HttpContext.RequestAborted);

        if (!result.IsSuccess)
        {
            AddErrors(result);
            TempData["ErrorMessage"] = result.Errors.FirstOrDefault()?.Message;
        }

        var pageResult = result.IsSuccess
            ? result.Value
            : new SellWise.Application.Common.Models.PagedResult<CustomerListItemDto>(
                Array.Empty<CustomerListItemDto>(), 0, page, PageSize);

        ViewData["CurrentPage"] = pageResult.Page;
        ViewData["TotalPages"] = pageResult.TotalPages;
        ViewData["Search"] = search;
        ViewData["Sort"] = sort;
        ViewData["TotalItems"] = pageResult.TotalCount;

        return View(pageResult.Items.Select(item => item.ToViewModel()).ToList());
    }

    [HttpGet]
    public IActionResult Create() => View(new CustomerCreateViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CustomerCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _mediator.SendAsync(
            new CreateCustomerCommand(StoreId, model.Name, model.Phone, model.Email, model.Address),
            HttpContext.RequestAborted);

        if (!result.IsSuccess)
        {
            AddErrors(result);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Customer \"{model.Name}\" created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var result = await _mediator.SendAsync(
            new GetCustomerForEditQuery(StoreId, id), HttpContext.RequestAborted);

        return result.IsSuccess
            ? View(result.Value.ToEditViewModel())
            : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, CustomerEditViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var result = await _mediator.SendAsync(
            new UpdateCustomerCommand(
                StoreId,
                id,
                new CustomerDetailsData(model.Name, model.Phone, model.Email, model.Address)),
            HttpContext.RequestAborted);

        if (!result.IsSuccess)
        {
            if (result.Errors.Any(error => error.Code == "NotFound"))
                return NotFound();

            AddErrors(result);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Customer \"{model.Name}\" updated successfully.";
        return RedirectToAction(nameof(Index));
    }
}
