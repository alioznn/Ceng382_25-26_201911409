using Catering.MvcClient.Models.Enums;

namespace Catering.MvcClient.Models.Api;

public sealed record LoginRequestDto(string Email, string Password);

public sealed record RegisterRequestDto(string Email, string Password, string DisplayName);

public sealed record CurrentUserDto(int Id, string Email, string DisplayName, UserRole Role);

public sealed record LoginResponseDto(string Token, DateTime ExpiresAtUtc, CurrentUserDto User);
