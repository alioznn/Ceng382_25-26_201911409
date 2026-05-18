using Catering.WebApi.Models;
using Microsoft.AspNetCore.Identity;

namespace Catering.WebApi.Services;

public interface IPasswordHasherService
{
    string HashPassword(AppUser user, string password);
    PasswordVerificationResult Verify(AppUser user, string password);
}
