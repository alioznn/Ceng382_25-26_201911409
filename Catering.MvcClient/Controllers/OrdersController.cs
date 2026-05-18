using Catering.MvcClient.Filters;
using Catering.MvcClient.Helpers;
using Catering.MvcClient.Models.Api;
using Catering.MvcClient.Models.Enums;
using Catering.MvcClient.Models.ViewModels;
using Catering.MvcClient.Services;
using Microsoft.AspNetCore.Mvc;

namespace Catering.MvcClient.Controllers;

public class OrdersController : Controller
{
    private readonly ICateringApiClient _api;

    public OrdersController(ICateringApiClient api)
    {
        _api = api;
    }

    [RequireRole(UserRole.User)]
    public async Task<IActionResult> MyOrders(int page = 1, CancellationToken ct = default)
    {
        var result = await _api.GetMyOrdersAsync(page < 1 ? 1 : page, 10, ct);
        if (!result.Ok)
        {
            TempData["Error"] = result.ErrorMessage;
            return View("MyOrders", (PagedResultDto<OrderDto>?)null);
        }

        return View("MyOrders", result.Data);
    }

    [RequireLogin]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var currentUser = HttpContext.GetCurrentUser();
        var result = await _api.GetOrderAsync(id, ct);
        if (!result.Ok || result.Data is null)
        {
            TempData["Error"] = result.ErrorMessage ?? "Order not found.";
            return currentUser?.Role switch
            {
                UserRole.User => RedirectToAction(nameof(MyOrders)),
                UserRole.Caterer => RedirectToAction(nameof(CatererOrders)),
                UserRole.Admin => RedirectToAction(nameof(AdminOrders)),
                _ => RedirectToAction("Index", "Dashboard")
            };
        }

        ViewBag.CanRate = currentUser?.Role == UserRole.User && result.Data.Status == OrderStatus.Completed;
        return View(result.Data);
    }

    [RequireLogin]
    public async Task<IActionResult> Receipt(int id, CancellationToken ct)
    {
        var streamResult = await _api.DownloadReceiptAsync(id, ct);
        if (!streamResult.Ok || streamResult.Stream is null)
        {
            TempData["Error"] = streamResult.ErrorMessage ?? "Could not download receipt.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return File(streamResult.Stream, "application/pdf", streamResult.FileName ?? $"receipt-{id}.pdf");
    }

    [RequireLogin]
    public async Task<IActionResult> Agreement(int id, CancellationToken ct)
    {
        var streamResult = await _api.DownloadAgreementAsync(id, ct);
        if (!streamResult.Ok || streamResult.Stream is null)
        {
            TempData["Error"] = streamResult.ErrorMessage ?? "Could not download agreement.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return File(streamResult.Stream, "application/pdf", streamResult.FileName ?? $"agreement-{id}.pdf");
    }

    [RequireRole(UserRole.Caterer)]
    public async Task<IActionResult> CatererOrders(int page = 1, CancellationToken ct = default)
    {
        var result = await _api.GetCatererOrdersAsync(page < 1 ? 1 : page, 10, ct);
        if (!result.Ok)
        {
            TempData["Error"] = result.ErrorMessage;
            return View((PagedResultDto<OrderDto>?)null);
        }

        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole(UserRole.Caterer)]
    public async Task<IActionResult> UpdateStatus(CatererOrderStatusViewModel model, CancellationToken ct)
    {
        var result = await _api.CatererUpdateOrderStatusAsync(model.OrderId, model.Status, ct);
        if (!result.Ok)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = $"Order #{model.OrderId} updated to {model.Status}.";

        return RedirectToAction(nameof(CatererOrders));
    }

    [RequireRole(UserRole.Admin)]
    public async Task<IActionResult> AdminOrders(int page = 1, CancellationToken ct = default)
    {
        var result = await _api.GetAdminOrdersAsync(page < 1 ? 1 : page, 10, ct);
        if (!result.Ok)
        {
            TempData["Error"] = result.ErrorMessage;
            return View((PagedResultDto<OrderDto>?)null);
        }

        return View(result.Data);
    }
}
