using System.ComponentModel.DataAnnotations;

namespace Catering.WebApi.Dtos.Checkout;

public sealed class CheckoutRequestDto
{
    public decimal TaxAmount { get; set; }

    [MaxLength(2000)]
    public string? CheckoutNotes { get; set; }

    [Required]
    public PaymentSimulationRequestDto Payment { get; set; } = null!;
}
