using Catering.WebApi.Dtos.Checkout;

namespace Catering.WebApi.Services;

public interface IPaymentSimulationService
{
    PaymentSimulationResultDto Simulate(PaymentSimulationRequestDto payment);
}
