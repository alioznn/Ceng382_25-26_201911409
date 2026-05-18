using System.Net;
using System.Net.Mail;
using System.Text;
using Catering.WebApi.Data;
using Catering.WebApi.Dtos.Email;
using Catering.WebApi.Helpers;
using Catering.WebApi.Models;
using Catering.WebApi.Models.Enums;
using Catering.WebApi.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Catering.WebApi.Services;

public sealed class EmailService : IEmailService
{
    private readonly AppDbContext _db;
    private readonly EmailSettings _settings;

    public EmailService(AppDbContext db, IOptions<EmailSettings> options)
    {
        _db = db;
        _settings = options.Value;
    }

    public async Task SendCheckoutOrderNotificationsAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders
            .Include(o => o.AppUser)
            .Include(o => o.CatererProfile)
                .ThenInclude(cp => cp.AppUser)
            .Include(o => o.Items)
            .ThenInclude(i => i.MenuItem)
            .Include(o => o.Items)
            .ThenInclude(i => i.SelectedOptions)
            .ThenInclude(s => s.MenuItemOption)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
            return;

        var commonBodySegment = FormatOrderPlainText(order);

        if (!string.IsNullOrWhiteSpace(order.AppUser.Email))
        {
            var customerSubject = $"Order #{order.Id} confirmed – {order.CatererProfile.BusinessName}";
            var customerBody =
                $"Hi {order.AppUser.DisplayName},\n\n" +
                $"Thank you for your order. Here are the details:\n\n{commonBodySegment}";
            await SendAsync(new EmailMessageDto
            {
                ToAddress = order.AppUser.Email,
                ToName = order.AppUser.DisplayName,
                Subject = customerSubject,
                Body = customerBody
            }, order.AppUserId, cancellationToken);
        }
        else
        {
            SystemLogAudit.Append(_db, LogEventType.Email,
                $"Checkout customer email skipped: user {order.AppUserId} has no email address.",
                $"orderId={orderId}",
                order.AppUserId);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var catererEmail = order.CatererProfile.AppUser?.Email;
        if (string.IsNullOrWhiteSpace(catererEmail))
            catererEmail = null;

        if (!string.IsNullOrWhiteSpace(catererEmail))
        {
            var catererSubject = $"New catering order #{order.Id} ({order.AppUser.DisplayName})";
            var catererBody =
                $"Restaurant: {order.CatererProfile.BusinessName}\n\n" +
                $"Customer: {order.AppUser.DisplayName} <{order.AppUser.Email}>\n\n" +
                $"{commonBodySegment}";
            await SendAsync(new EmailMessageDto
            {
                ToAddress = catererEmail!,
                ToName = order.CatererProfile.BusinessName,
                Subject = catererSubject,
                Body = catererBody
            }, order.AppUserId, cancellationToken);
        }
        else
        {
            SystemLogAudit.Append(_db, LogEventType.Email,
                $"Checkout email skipped: caterer profile {order.CatererProfileId} has no linked user email.",
                $"orderId={orderId}",
                order.AppUserId);
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<EmailSendOutcomeDto> SendAsync(
        EmailMessageDto message,
        int? initiatingAppUserId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_settings.UseFakeEmailSenderForDevelopment)
            {
                var capture = FormatFakeCapture(message);
                SystemLogAudit.Append(_db, LogEventType.Email,
                    $"Fake email captured (SMTP bypassed): {message.Subject}",
                    capture,
                    initiatingAppUserId);
                await _db.SaveChangesAsync(cancellationToken);
                return new EmailSendOutcomeDto(true,
                    $"Fake sender logged to SystemLog. Recipient: {message.ToAddress}");
            }

            await SendViaSmtpAsync(message, cancellationToken);

            SystemLogAudit.Append(_db, LogEventType.Email,
                $"Email sent successfully: {message.Subject}",
                $"to={message.ToAddress}",
                initiatingAppUserId);
            await _db.SaveChangesAsync(cancellationToken);
            return new EmailSendOutcomeDto(true, $"Delivered via SMTP to {message.ToAddress}.");
        }
        catch (Exception ex)
        {
            SystemLogAudit.Append(_db, LogEventType.Email,
                $"Email send FAILED: {message.Subject}",
                $"to={message.ToAddress};error={ex.Message}",
                initiatingAppUserId);
            await _db.SaveChangesAsync(cancellationToken);
            return new EmailSendOutcomeDto(false, ex.Message);
        }
    }

    private static string FormatFakeCapture(EmailMessageDto message)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"To: {(string.IsNullOrEmpty(message.ToName) ? "" : $"{message.ToName} ")}<{message.ToAddress}>");
        sb.AppendLine($"Subject: {message.Subject}");
        sb.AppendLine(new string('-', 40));
        sb.Append(message.Body);
        return sb.ToString();
    }

    private static string FormatOrderPlainText(Order o)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Order ID: {o.Id}");
        sb.AppendLine($"Purchase time (UTC): {o.CreatedAtUtc:O}");
        sb.AppendLine($"Order status: {o.Status}");
        sb.AppendLine($"Payment status: {o.PaymentStatus}");
        sb.AppendLine($"Subtotal: {o.Subtotal:F2}");
        sb.AppendLine($"Tax: {o.TaxAmount:F2}");
        sb.AppendLine($"Total: {o.Total:F2}");
        if (!string.IsNullOrWhiteSpace(o.CheckoutNotes))
            sb.AppendLine($"Customer notes: {o.CheckoutNotes}");
        sb.AppendLine();
        sb.AppendLine("Items:");
        foreach (var line in o.Items.OrderBy(li => li.Id))
        {
            sb.AppendLine(
                $"  • {line.MenuItem.Title} x{line.Quantity} @ unit {line.UnitPrice:F2} = line total {line.LineTotal:F2}");
            foreach (var opt in line.SelectedOptions.OrderBy(s => s.MenuItemOption.DisplayOrder))
                sb.AppendLine($"      · {opt.MenuItemOption.Name} (Δ {opt.MenuItemOption.PriceChange:F2})");
        }

        return sb.ToString();
    }

    private async Task SendViaSmtpAsync(EmailMessageDto message, CancellationToken cancellationToken)
    {
        using var mail = new MailMessage();
        mail.From = new MailAddress(_settings.FromAddress, _settings.FromName);
        mail.To.Add(new MailAddress(message.ToAddress, message.ToName ?? string.Empty));
        mail.Subject = message.Subject;
        mail.Body = message.Body;
        mail.IsBodyHtml = false;

        using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
        {
            EnableSsl = _settings.EnableSsl,
            Credentials = string.IsNullOrEmpty(_settings.Username)
                ? CredentialCache.DefaultNetworkCredentials
                : new NetworkCredential(_settings.Username, _settings.Password)
        };

        await client.SendMailAsync(mail, cancellationToken);
    }
}
