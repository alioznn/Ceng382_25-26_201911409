using System.ComponentModel.DataAnnotations;

namespace Catering.MvcClient.Models.ViewModels;

public sealed class CheckoutViewModel
{
    public decimal CartSubtotal { get; set; }

    [Display(Name = "Tax amount")]
    public decimal TaxAmount { get; set; }

    [Display(Name = "Delivery / notes")]
    public string? CheckoutNotes { get; set; }

    [Display(Name = "Card holder")]
    public string CardHolderName { get; set; } = "";

    [Display(Name = "Card number")]
    public string CardNumber { get; set; } = "";

    [Display(Name = "Expiry month")]
    [Range(1, 12)]
    public int ExpiryMonth { get; set; }

    [Display(Name = "Expiry year")]
    public int ExpiryYear { get; set; } = DateTime.UtcNow.Year + 2;

    [Display(Name = "CVV")]
    public string Cvv { get; set; } = "";
}
