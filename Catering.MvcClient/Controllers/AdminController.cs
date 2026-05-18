using Catering.MvcClient.Filters;
using Catering.MvcClient.Models.Enums;
using Catering.MvcClient.Services;
using Microsoft.AspNetCore.Mvc;

namespace Catering.MvcClient.Controllers;

[RequireRole(UserRole.Admin)]
public class AdminController : Controller
{
    private readonly ICateringApiClient _api;

    public AdminController(ICateringApiClient api)
    {
        _api = api;
    }

    /// <summary>System activity log (latest entries from admin dashboard API).</summary>
    public async Task<IActionResult> Logs(CancellationToken ct)
    {
        var dash = await _api.GetAdminDashboardAsync(ct);
        if (!dash.Ok || dash.Data is null)
        {
            TempData["Error"] = dash.ErrorMessage;
            return View((Models.Api.AdminDashboardDto?)null);
        }

        return View(dash.Data);
    }
}
