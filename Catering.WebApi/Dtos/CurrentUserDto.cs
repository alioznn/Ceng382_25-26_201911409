using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Dtos;

public sealed record CurrentUserDto(int Id, string Email, string DisplayName, UserRole Role);
