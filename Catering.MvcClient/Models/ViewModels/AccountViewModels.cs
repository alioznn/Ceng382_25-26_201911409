using System.ComponentModel.DataAnnotations;

namespace Catering.MvcClient.Models.ViewModels;

public sealed class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public sealed class RegisterViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, MinLength(6)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required, Display(Name = "Display name")]
    public string DisplayName { get; set; } = "";
}
