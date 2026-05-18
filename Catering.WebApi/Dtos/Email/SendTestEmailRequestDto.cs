using System.ComponentModel.DataAnnotations;

namespace Catering.WebApi.Dtos.Email;

public sealed class SendTestEmailRequestDto
{
    [Required]
    [EmailAddress]
    public string Recipient { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    public string Message { get; set; } = string.Empty;
}
