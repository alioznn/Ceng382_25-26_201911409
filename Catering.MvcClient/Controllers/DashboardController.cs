using Catering.MvcClient.Filters;
using Catering.MvcClient.Helpers;
using Catering.MvcClient.Models.Enums;
using Catering.MvcClient.Models.ViewModels;
using Catering.MvcClient.Services;
using Microsoft.AspNetCore.Mvc;

namespace Catering.MvcClient.Controllers;

[RequireLogin]
public class DashboardController : Controller
{
    private readonly ICateringApiClient _api;

    public DashboardController(ICateringApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var user = HttpContext.GetCurrentUser();
        if (user is null)
            return RedirectToAction("Login", "Account");

        var vm = new DashboardViewModel { Role = user.Role };

        switch (user.Role)
        {
            case UserRole.Admin:
            {
                var r = await _api.GetAdminDashboardAsync(ct);
                if (!r.Ok)
                {
                    TempData["Error"] = r.ErrorMessage;
                    return View(vm);
                }

                vm.Admin = r.Data;
                return View(vm);
            }
            case UserRole.Caterer:
            {
                var r = await _api.GetCatererDashboardAsync(ct);
                if (!r.Ok)
                {
                    TempData["Error"] = r.ErrorMessage;
                    return View(vm);
                }

                vm.Caterer = r.Data;
                return View(vm);
            }
            case UserRole.User:
            {
                var r = await _api.GetUserDashboardAsync(ct);
                if (!r.Ok)
                {
                    TempData["Error"] = r.ErrorMessage;
                    return View(vm);
                }

                vm.User = r.Data;
                return View(vm);
            }
            default:
                return View(vm);
        }
    }
}
