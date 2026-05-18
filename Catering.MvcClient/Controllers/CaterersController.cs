using Catering.MvcClient.Models.ViewModels;
using Catering.MvcClient.Services;
using Microsoft.AspNetCore.Mvc;

namespace Catering.MvcClient.Controllers;

public class CaterersController : Controller
{
    private readonly ICateringApiClient _api;

    public CaterersController(ICateringApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Nearby(double? latitude, double? longitude, double? maxDistanceKm,
        CancellationToken ct)
    {
        var vm = new NearbyViewModel
        {
            Latitude = latitude,
            Longitude = longitude,
            MaxDistanceKm = maxDistanceKm
        };

        if (latitude is null || longitude is null)
            return View(vm);

        var result = await _api.GetNearbyCaterersAsync(latitude.Value, longitude.Value, maxDistanceKm, ct);
        if (!result.Ok)
        {
            TempData["Error"] = result.ErrorMessage;
            return View(vm);
        }

        vm.Caterers = result.Data;
        return View(vm);
    }
}
