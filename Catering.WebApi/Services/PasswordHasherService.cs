using Catering.WebApi.Models;
using Microsoft.AspNetCore.Identity;

namespace Catering.WebApi.Services;

public sealed class PasswordHasherService : IPasswordHasherService
{
    private readonly PasswordHasher<AppUser> _hasher = new();

    public string HashPassword(AppUser user, string password)
        => _hasher.HashPassword(user, password);

    public PasswordVerificationResult Verify(AppUser user, string password)
        => _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
}
