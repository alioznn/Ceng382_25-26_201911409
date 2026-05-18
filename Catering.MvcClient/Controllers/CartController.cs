using Catering.MvcClient.Filters;
using Catering.MvcClient.Models.Api;
using Catering.MvcClient.Models.Enums;
using Catering.MvcClient.Services;
using Microsoft.AspNetCore.Mvc;

namespace Catering.MvcClient.Controllers;

[RequireRole(UserRole.User)]
public class CartController : Controller
{
    private readonly ICateringApiClient _api;

    public CartController(ICateringApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await _api.GetCartAsync(ct);
        if (!result.Ok)
        {
            TempData["Error"] = result.ErrorMessage;
            return View((CartDto?)null);
        }

        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int cartItemId, int quantity, [FromForm] int[] selectedMenuItemOptionIds,
        CancellationToken ct)
    {
        var dto = new UpdateCartItemRequestDto
        {
            Quantity = quantity < 1 ? 1 : quantity,
            SelectedMenuItemOptionIds = selectedMenuItemOptionIds?.Distinct().ToList() ?? []
        };

        var result = await _api.UpdateCartItemAsync(cartItemId, dto, ct);
        if (!result.Ok)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Cart updated.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int cartItemId, CancellationToken ct)
    {
        var result = await _api.RemoveCartItemAsync(cartItemId, ct);
        if (!result.Ok)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Item removed.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear(CancellationToken ct)
    {
        var result = await _api.ClearCartAsync(ct);
        if (!result.Ok)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Cart cleared.";

        return RedirectToAction(nameof(Index));
    }
}
