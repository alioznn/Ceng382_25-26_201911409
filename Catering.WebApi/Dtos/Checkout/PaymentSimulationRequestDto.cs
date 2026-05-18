using System.ComponentModel.DataAnnotations;

namespace Catering.WebApi.Dtos.Checkout;

public sealed class PaymentSimulationRequestDto
{
    [Required]
    public string CardHolderName { get; set; } = string.Empty;

    [Required]
    public string CardNumber { get; set; } = string.Empty;

    [Range(1, 12)]
    public int ExpiryMonth { get; set; }

    [Required]
    public int ExpiryYear { get; set; }

    [Required]
    public string Cvv { get; set; } = string.Empty;
}
