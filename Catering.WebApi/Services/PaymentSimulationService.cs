using Catering.WebApi.Dtos.Checkout;
using System.Text.RegularExpressions;

namespace Catering.WebApi.Services;

public sealed class PaymentSimulationService : IPaymentSimulationService
{
    public PaymentSimulationResultDto Simulate(PaymentSimulationRequestDto payment)
    {
        if (string.IsNullOrWhiteSpace(payment.CardHolderName) || payment.CardHolderName.Trim().Length < 3)
            return new PaymentSimulationResultDto(false, "Invalid card holder name.", null);

        var digitsOnly = Regex.Replace(payment.CardNumber ?? string.Empty, @"\D", "");
        if (digitsOnly.Length is < 13 or > 22)
            return new PaymentSimulationResultDto(false, "Card number format is invalid.", null);

        if (payment.Cvv.Trim().Length is < 3 or > 4 || !Regex.IsMatch(payment.Cvv.Trim(), @"^\d{3,4}$"))
            return new PaymentSimulationResultDto(false, "CVV format is invalid.", null);

        if (payment is { ExpiryMonth: < 1 or > 12 })
            return new PaymentSimulationResultDto(false, "Expiry month is invalid.", null);

        if (payment.ExpiryYear < DateTime.UtcNow.Year ||
            payment.ExpiryYear == DateTime.UtcNow.Year && payment.ExpiryMonth < DateTime.UtcNow.Month)
            return new PaymentSimulationResultDto(false, "Expiry date appears to be in the past.", null);

        var last4 = digitsOnly[^4..];
        if (digitsOnly.EndsWith("0000", StringComparison.Ordinal))
            return new PaymentSimulationResultDto(false, "Simulated decline: cards ending with 0000 are rejected.", last4);

        return new PaymentSimulationResultDto(true, "Simulated payment succeeded.", last4);
    }
}
