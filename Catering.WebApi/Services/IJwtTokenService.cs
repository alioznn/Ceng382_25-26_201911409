using Catering.WebApi.Models;

namespace Catering.WebApi.Services;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateToken(AppUser user);
}
