using Catering.MvcClient.Filters;
using Catering.MvcClient.Models.Api;
using Catering.MvcClient.Models.Enums;
using Catering.MvcClient.Models.ViewModels;
using Catering.MvcClient.Services;
using Microsoft.AspNetCore.Mvc;

namespace Catering.MvcClient.Controllers;

[RequireRole(UserRole.User)]
public class CheckoutController : Controller
{
    private readonly ICateringApiClient _api;

    public CheckoutController(ICateringApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var cart = await _api.GetCartAsync(ct);
        if (!cart.Ok || cart.Data is null)
        {
            TempData["Error"] = cart.ErrorMessage ?? "Could not load cart.";
            return RedirectToAction("Index", "Cart");
        }

        if (cart.Data.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Index", "Cart");
        }

        var suggestedTax = Math.Round(cart.Data.Subtotal * 0.08m, 2);
        var vm = new CheckoutViewModel
        {
            CartSubtotal = cart.Data.Subtotal,
            TaxAmount = suggestedTax,
            CardHolderName = "Demo User",
            CardNumber = "4242424242424242",
            ExpiryMonth = DateTime.UtcNow.Month,
            ExpiryYear = DateTime.UtcNow.Year + 1,
            Cvv = "123"
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutViewModel model, CancellationToken ct)
    {
        var cart = await _api.GetCartAsync(ct);
        if (!cart.Ok || cart.Data is null)
        {
            ModelState.AddModelError(string.Empty, "Could not load cart.");
            return View(model);
        }

        model.CartSubtotal = cart.Data.Subtotal;
        if (cart.Data.Items.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Your cart is empty.");
            return View(model);
        }

        if (!ModelState.IsValid)
            return View(model);

        var checkout = new CheckoutRequestDto
        {
            TaxAmount = model.TaxAmount,
            CheckoutNotes = string.IsNullOrWhiteSpace(model.CheckoutNotes) ? null : model.CheckoutNotes.Trim(),
            Payment = new PaymentSimulationRequestDto
            {
                CardHolderName = model.CardHolderName.Trim(),
                CardNumber = model.CardNumber.Trim(),
                ExpiryMonth = model.ExpiryMonth,
                ExpiryYear = model.ExpiryYear,
                Cvv = model.Cvv.Trim()
            }
        };

        var result = await _api.CheckoutAsync(checkout, ct);
        if (!result.Ok || result.Data is null)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Checkout failed.");
            return View(model);
        }

        TempData["Success"] =
            $"Order #{result.Data.Id} placed successfully with {result.Data.CatererBusinessName}.";
        return RedirectToAction("Details", "Orders", new { id = result.Data.Id });
    }
}
