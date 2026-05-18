using Catering.MvcClient.Filters;
using Catering.MvcClient.Models.Api;
using Catering.MvcClient.Models.Enums;
using Catering.MvcClient.Models.ViewModels;
using Catering.MvcClient.Services;
using Microsoft.AspNetCore.Mvc;

namespace Catering.MvcClient.Controllers;

public class MenuController : Controller
{
    private readonly ICateringApiClient _api;

    public MenuController(ICateringApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index(
        string? search,
        int? catererId,
        double? userLatitude,
        double? userLongitude,
        double? maxDistanceKm,
        int page = 1,
        CancellationToken ct = default)
    {
        var vm = new MenuIndexViewModel
        {
            Search = search,
            CatererId = catererId,
            UserLatitude = userLatitude,
            UserLongitude = userLongitude,
            MaxDistanceKm = maxDistanceKm,
            Page = page < 1 ? 1 : page,
            PageSize = 12
        };

        var result = await _api.GetMenuAsync(search, catererId, null, null, userLatitude, userLongitude,
            maxDistanceKm, vm.Page, vm.PageSize, ct);

        if (!result.Ok)
        {
            TempData["Error"] = result.ErrorMessage;
            return View(vm);
        }

        vm.Result = result.Data;
        return View(vm);
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var result = await _api.GetMenuItemAsync(id, ct);
        if (!result.Ok || result.Data is null)
        {
            TempData["Error"] = result.ErrorMessage ?? "Menu item not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole(UserRole.User)]
    public async Task<IActionResult> AddToCart(
        int id,
        int quantity,
        [FromForm] int[] selectedMenuItemOptionIds,
        CancellationToken ct)
    {
        var dto = new AddToCartRequestDto
        {
            MenuItemId = id,
            Quantity = quantity < 1 ? 1 : quantity,
            SelectedMenuItemOptionIds = selectedMenuItemOptionIds?.Distinct().ToList() ?? []
        };

        var result = await _api.AddToCartAsync(dto, ct);
        if (!result.Ok)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Success"] = "Added to your cart.";
        return RedirectToAction("Index", "Cart");
    }
}
