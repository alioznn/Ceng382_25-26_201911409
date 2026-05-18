using System.Text.Json;
using Catering.MvcClient.Infrastructure;
using Catering.MvcClient.Models.Api;
using Catering.MvcClient.Models.ViewModels;
using Catering.MvcClient.Services;
using Microsoft.AspNetCore.Mvc;

namespace Catering.MvcClient.Controllers;

public class AccountController : Controller
{
    private readonly ICateringApiClient _api;

    public AccountController(ICateringApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _api.LoginAsync(new LoginRequestDto(model.Email.Trim(), model.Password), ct);
        if (!result.Ok || result.Data is null)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Login failed.");
            return View(model);
        }

        HttpContext.Session.SetString(SessionKeys.JwtToken, result.Data.Token);
        HttpContext.Session.SetString(SessionKeys.CurrentUserJson,
            JsonSerializer.Serialize(result.Data.User, ApiJson.Options));

        TempData["Success"] = $"Welcome, {result.Data.User.DisplayName}!";
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _api.RegisterAsync(
            new RegisterRequestDto(model.Email.Trim(), model.Password, model.DisplayName.Trim()), ct);

        if (!result.Ok || result.Data is null)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Registration failed.");
            return View(model);
        }

        HttpContext.Session.SetString(SessionKeys.JwtToken, result.Data.Token);
        HttpContext.Session.SetString(SessionKeys.CurrentUserJson,
            JsonSerializer.Serialize(result.Data.User, ApiJson.Options));

        TempData["Success"] = "Account created. You're signed in.";
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        TempData["Success"] = "You have been signed out.";
        return RedirectToAction("Index", "Home");
    }
}
