namespace Catering.WebApi.Options;

public sealed class EmailSettings
{
    public const string SectionName = "Email";

    public string SmtpHost { get; set; } = "localhost";
    public int SmtpPort { get; set; } = 587;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromAddress { get; set; } = "noreply@catering.local";
    public string FromName { get; set; } = "CENG 382 Catering";
    public bool EnableSsl { get; set; } = true;
    /// <summary>When true, emails are not sent via SMTP — content is appended to SystemLog.</summary>
    public bool UseFakeEmailSenderForDevelopment { get; set; } = true;
}
