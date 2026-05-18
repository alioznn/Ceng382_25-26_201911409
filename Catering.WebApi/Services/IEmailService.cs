using Catering.WebApi.Dtos.Email;

namespace Catering.WebApi.Services;

public interface IEmailService
{
    /// <summary>Sends checkout notifications (customer + caterer). Failures are logged; throws only on unexpected errors.</summary>
    Task SendCheckoutOrderNotificationsAsync(int orderId, CancellationToken cancellationToken = default);

    /// <summary>Sends arbitrary message (SMTP or fake). Writes SystemLog for success/failure.</summary>
    Task<EmailSendOutcomeDto> SendAsync(EmailMessageDto message, int? initiatingAppUserId, CancellationToken cancellationToken = default);
}
