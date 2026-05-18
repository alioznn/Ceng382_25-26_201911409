namespace Catering.WebApi.Dtos;

public sealed record LoginResponseDto(string Token, DateTime ExpiresAtUtc, CurrentUserDto User);
