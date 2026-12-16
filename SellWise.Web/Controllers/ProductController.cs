using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using SellWise.Application.Features.Products;
using SellWise.Application.Features.Products.Commands;
using SellWise.Application.Features.Products.Queries;
using SellWise.Web.Authorization;
using SellWise.Web.Mapping;
using SellWise.Web.ViewModels.Product;

namespace SellWise.Web.Controllers;

public class ProductController : BaseController {
    private const int PageSize = 20;
    private readonly IMediator _mediator;

    public ProductController(IMediator mediator) : base(mediator) => _mediator = mediator;

    public async Task<IActionResult> Index(string search, int page = 1) {
        page = Math.Max(1, page);

        var result = await _mediator.QueryAsync(
            new GetProductsQuery(StoreId, search, page, PageSize),
            HttpContext.RequestAborted);

        if (!result.IsSuccess) {
            AddErrors(result);
            TempData["ErrorMessage"] = result.Errors.FirstOrDefault()?.Message;
        }

        var pageResult = result.IsSuccess
            ? result.Value
            : new SellWise.Application.Common.Models.PagedResult<ProductListItemDto>(
                Array.Empty<ProductListItemDto>(), 0, page, PageSize);

        ViewData["CurrentPage"] = pageResult.Page;
        ViewData["TotalPages"] = pageResult.TotalPages;
        ViewData["Search"] = search;
        ViewData["TotalItems"] = pageResult.TotalCount;

        return View(pageResult.Items.Select(item => item.ToViewModel()).ToList());
    }

    [HttpGet, OwnerOnly]
    public IActionResult Create() => View(new ProductFormViewModel());

    [HttpPost, OwnerOnly]
    public async Task<IActionResult> Create(ProductFormViewModel model) {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _mediator.SendAsync(
            new CreateProductCommand(StoreId, ToDetails(model), model.StockQuantity, UserId),
            HttpContext.RequestAborted);

        if (result.IsSuccess)
            return RedirectToAction(nameof(Index));

        AddErrors(result);
        return View(model);
    }

    [HttpGet, OwnerOnly]
    public async Task<IActionResult> Edit(Guid id) {
        var result = await _mediator.QueryAsync(
            new GetProductForEditQuery(StoreId, id), HttpContext.RequestAborted);

        return result.IsSuccess
            ? View(result.Value.ToFormViewModel())
            : NotFound();
    }

    [HttpPost, OwnerOnly]
    public async Task<IActionResult> Edit(Guid id, ProductFormViewModel model) {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var result = await _mediator.SendAsync(
            new UpdateProductCommand(StoreId, id, model.Version, ToDetails(model)),
            HttpContext.RequestAborted);

        if (!result.IsSuccess) {
            AddErrors(result);
            return View(model);
        }

        return result.Value switch {
            UpdateOutcome.NotFound => NotFound(),
            UpdateOutcome.Conflict => ConflictView(model),
            _ => RedirectToAction(nameof(Index))
        };
    }

    [HttpGet]
    public async Task<IActionResult> StockHistory(Guid id) {
        var result = await _mediator.QueryAsync(
            new GetProductStockHistoryQuery(StoreId, id), HttpContext.RequestAborted);

        return result.IsSuccess
            ? View(result.Value.ToStockHistoryViewModel())
            : NotFound();
    }

    [HttpPost, OwnerOnly]
    public async Task<IActionResult> Delete(Guid id) {
        await _mediator.SendAsync(
            new DeleteProductCommand(StoreId, id), HttpContext.RequestAborted);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost, OwnerOnly]
    public async Task<IActionResult> Restock(Guid productId, int quantity) {
        var result = await _mediator.SendAsync(
            new RestockProductCommand(StoreId, productId, quantity, UserId),
            HttpContext.RequestAborted);

        if (!result.IsSuccess) {
            var message = result.Errors.FirstOrDefault()?.Message ?? "Restock failed.";
            return BadRequest(new { success = false, message });
        }

        return Json(new {
            success = true,
            productId,
            newStock = result.Value.NewStock,
            message = result.Value.Message
        });
    }

    private IActionResult ConflictView(ProductFormViewModel model) {
        ModelState.AddModelError(string.Empty,
            "Someone else saved this product while you were editing. Reload the page to see their changes, then edit again.");
        return View(model);
    }

    private static ProductDetailsData ToDetails(ProductFormViewModel model) => new(
        model.Name ?? string.Empty,
        model.Sku,
        model.Category,
        model.CostPrice,
        model.SellingPrice,
        model.LowStockThreshold,
        model.Unit ?? "pcs");
}
