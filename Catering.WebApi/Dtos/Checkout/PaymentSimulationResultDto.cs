namespace Catering.WebApi.Dtos.Checkout;

public sealed record PaymentSimulationResultDto(
    bool Success,
    string Message,
    string? CardLastFour);
