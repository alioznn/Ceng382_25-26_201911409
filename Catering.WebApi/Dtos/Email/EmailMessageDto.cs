namespace Catering.WebApi.Dtos.Email;

public sealed class EmailMessageDto
{
    public string ToAddress { get; set; } = string.Empty;

    /// <summary>Optional display name.</summary>
    public string? ToName { get; set; }

    public string Subject { get; set; } = string.Empty;

    /// <summary>Plain text body (HTML not used in current templates).</summary>
    public string Body { get; set; } = string.Empty;
}
