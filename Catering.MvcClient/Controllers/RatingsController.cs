using Catering.MvcClient.Filters;
using Catering.MvcClient.Models.Api;
using Catering.MvcClient.Models.Enums;
using Catering.MvcClient.Models.ViewModels;
using Catering.MvcClient.Services;
using Microsoft.AspNetCore.Mvc;

namespace Catering.MvcClient.Controllers;

[RequireRole(UserRole.User)]
public class RatingsController : Controller
{
    private readonly ICateringApiClient _api;

    public RatingsController(ICateringApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> MyRatings(CancellationToken ct)
    {
        var result = await _api.GetMyRatingsAsync(ct);
        if (!result.Ok)
        {
            TempData["Error"] = result.ErrorMessage;
            return View((IReadOnlyList<RatingDto>?)null);
        }

        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int orderId, CancellationToken ct)
    {
        var order = await _api.GetOrderAsync(orderId, ct);
        if (!order.Ok || order.Data is null)
        {
            TempData["Error"] = order.ErrorMessage ?? "Order not found.";
            return RedirectToAction("MyOrders", "Orders");
        }

        if (order.Data.Status != OrderStatus.Completed)
        {
            TempData["Error"] = "You can rate only completed orders.";
            return RedirectToAction("Details", "Orders", new { id = orderId });
        }

        var vm = new RatingCreateViewModel { OrderId = orderId, TargetType = RatingTargetType.Caterer };
        ViewBag.Order = order.Data;
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RatingCreateViewModel model, CancellationToken ct)
    {
        var order = await _api.GetOrderAsync(model.OrderId, ct);
        ViewBag.Order = order.Data;
        if (!order.Ok || order.Data is null)
        {
            ModelState.AddModelError(string.Empty, "Order not found.");
            return View(model);
        }

        if (order.Data.Status != OrderStatus.Completed)
        {
            TempData["Error"] = "You can rate only completed orders.";
            return RedirectToAction("Details", "Orders", new { id = model.OrderId });
        }

        if (!ModelState.IsValid)
            return View(model);

        var dto = new CreateRatingRequestDto
        {
            OrderId = model.OrderId,
            TargetType = model.TargetType,
            MenuItemId = model.TargetType == RatingTargetType.MenuItem ? model.MenuItemId : null,
            Stars = model.Stars,
            Comment = string.IsNullOrWhiteSpace(model.Comment) ? null : model.Comment.Trim()
        };

        var result = await _api.CreateRatingAsync(dto, ct);
        if (!result.Ok)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not submit rating.");
            return View(model);
        }

        TempData["Success"] = "Thank you for your feedback!";
        return RedirectToAction(nameof(MyRatings));
    }
}
