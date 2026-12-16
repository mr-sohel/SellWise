using System.Text.Json;
using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using SellWise.Application.Features.Orders;
using SellWise.Application.Features.Orders.Commands;
using SellWise.Application.Features.Orders.Queries;
using SellWise.Web.Mapping;
using SellWise.Web.ViewModels.Order;

namespace SellWise.Web.Controllers;

public class OrderController : BaseController
{
    private const int PageSize = 20;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IMediator _mediator;

    public OrderController(IMediator mediator) : base(mediator) => _mediator = mediator;

    public async Task<IActionResult> Index(string search, string status, string dateRange, int page = 1)
    {
        page = Math.Max(1, page);

        var kpis = await _mediator.SendAsync(
            new GetDashboardKpisQuery(StoreId), HttpContext.RequestAborted);

        if (kpis.IsSuccess)
        {
            ViewBag.TodayRevenue = kpis.Value.TodayRevenue;
            ViewBag.TodayOrdersCount = kpis.Value.TodayOrdersCount;
            ViewBag.PendingOrdersCount = kpis.Value.PendingOrdersCount;
        }

        var result = await _mediator.SendAsync(
            new GetOrdersQuery(StoreId, search, status, dateRange, page, PageSize),
            HttpContext.RequestAborted);

        if (!result.IsSuccess)
        {
            AddErrors(result);
            TempData["ErrorMessage"] = result.Errors.FirstOrDefault()?.Message;
        }

        var pageResult = result.IsSuccess
            ? result.Value
            : new SellWise.Application.Common.Models.PagedResult<OrderListItemDto>(
                Array.Empty<OrderListItemDto>(), 0, page, PageSize);

        ViewData["CurrentPage"] = pageResult.Page;
        ViewData["TotalPages"] = pageResult.TotalPages;
        ViewData["Search"] = search;
        ViewData["Status"] = status ?? "all";
        ViewData["DateRange"] = dateRange ?? "all";
        ViewData["TotalItems"] = pageResult.TotalCount;

        return View(pageResult.Items.Select(item => item.ToViewModel()).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var result = await _mediator.SendAsync(
            new GetOrderDetailsQuery(StoreId, id), HttpContext.RequestAborted);

        return result.IsSuccess
            ? View(result.Value.ToViewModel())
            : RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Invoice(Guid id)
    {
        var result = await _mediator.SendAsync(
            new GetOrderDetailsQuery(StoreId, id), HttpContext.RequestAborted);

        return result.IsSuccess
            ? View(result.Value.ToViewModel())
            : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var result = await _mediator.SendAsync(
            new ChangeOrderStatusCommand(id, StoreId, "cancelled"),
            HttpContext.RequestAborted);

        if (result.IsFailure)
            TempData["ErrorMessage"] = result.Errors.FirstOrDefault()?.Message;
        else
            TempData["SuccessMessage"] = "Order cancelled successfully.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ChangeStatus(Guid id, string status)
    {
        var result = await _mediator.SendAsync(
            new ChangeOrderStatusCommand(id, StoreId, status),
            HttpContext.RequestAborted);

        if (result.IsFailure)
            TempData["ErrorMessage"] = result.Errors.FirstOrDefault()?.Message;
        else
            TempData["SuccessMessage"] = $"Order status changed to {status}.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new OrderFormViewModel { IdempotencyKey = Guid.NewGuid() };
        return View(await PopulateOrderFormAsync(model));
    }

    [HttpPost]
    public async Task<IActionResult> Create(OrderFormViewModel model)
    {
        if (!model.Items.Any(i => i.ProductId != Guid.Empty))
            ModelState.AddModelError("", "Please add at least one product to the order.");

        if (ModelState.IsValid)
        {
            var salesperson = await _mediator.SendAsync(
                new GetSalespersonNameQuery(UserId!),
                HttpContext.RequestAborted);

            var command = new CreateOrderCommand(
                StoreId,
                model.CustomerId,
                model.IdempotencyKey,
                model.OrderType,
                model.DeliveryCharge,
                model.Discount,
                model.Notes,
                salesperson.IsSuccess ? salesperson.Value : null,
                model.Items
                    .Select(i => new OrderLineInput(i.ProductId, i.Quantity))
                    .ToList(),
                string.IsNullOrWhiteSpace(model.NewCustomerName)
                    ? null
                    : new NewCustomerInput(
                        model.NewCustomerName!,
                        model.NewCustomerPhone,
                        model.NewCustomerAddress));

            var result = await _mediator.SendAsync(command, HttpContext.RequestAborted);
            if (result.IsSuccess)
                return RedirectToAction(nameof(Index));

            AddErrors(result);
        }

        return View(await PopulateOrderFormAsync(model));
    }

    /// <summary>The POS screen is a client-side app; products and customers are embedded as JSON.</summary>
    private async Task<OrderFormViewModel> PopulateOrderFormAsync(OrderFormViewModel model)
    {
        var result = await _mediator.SendAsync(
            new GetOrderFormDataQuery(StoreId), HttpContext.RequestAborted);

        if (result.IsSuccess)
        {
            model.ProductsJson = JsonSerializer.Serialize(result.Value.Products, JsonOptions);
            model.CustomersJson = JsonSerializer.Serialize(result.Value.Customers, JsonOptions);
        }
        else
        {
            model.ProductsJson = "[]";
            model.CustomersJson = "[]";
        }

        return model;
    }
}
