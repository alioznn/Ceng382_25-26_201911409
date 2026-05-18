using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Catering.WebApi.Data;
using Catering.WebApi.Dtos;
using Catering.WebApi.Models;
using Catering.WebApi.Models.Enums;
using Catering.WebApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Catering.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthController(
        AppDbContext db,
        IPasswordHasherService passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(request.Password))
            return BadRequest("Email and password are required.");

        var user = await _db.AppUsers.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
        {
            await LogAuthAsync(LogEventType.Authentication, "Login failed (unknown email).", email, null, ct);
            return Unauthorized(new { message = "Invalid email or password." });
        }

        var verify = _passwordHasher.Verify(user, request.Password);
        if (verify is PasswordVerificationResult.Failed)
        {
            await LogAuthAsync(LogEventType.Authentication, "Login failed (invalid password).", email, user.Id, ct);
            return Unauthorized(new { message = "Invalid email or password." });
        }

        if (verify is PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            await _db.SaveChangesAsync(ct);
        }

        await LogAuthAsync(LogEventType.Authentication, $"Login succeeded for user id {user.Id}.", email, user.Id, ct);

        var (token, expires) = _jwtTokenService.CreateToken(user);
        var dto = MapUser(user);
        return Ok(new LoginResponseDto(token, expires, dto));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Register([FromBody] RegisterRequestDto request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        if (string.IsNullOrWhiteSpace(email)
            || string.IsNullOrWhiteSpace(request.Password)
            || string.IsNullOrWhiteSpace(request.DisplayName))
            return BadRequest("Email, password, and display name are required.");

        if (await _db.AppUsers.AnyAsync(u => u.Email == email, ct))
            return Conflict(new { message = "Email is already registered." });

        var user = new AppUser
        {
            Email = email,
            DisplayName = request.DisplayName.Trim(),
            Role = UserRole.User,
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
        _db.AppUsers.Add(user);
        await _db.SaveChangesAsync(ct);

        await LogAuthAsync(LogEventType.Authentication, $"Registration succeeded for user id {user.Id}.", email, user.Id, ct);

        var (token, expires) = _jwtTokenService.CreateToken(user);
        var response = new LoginResponseDto(token, expires, MapUser(user));
        return StatusCode(StatusCodes.Status201Created, response);
    }

    [Authorize]
    [HttpGet("me")]
    public ActionResult<CurrentUserDto> Me()
    {
        var dto = CurrentUserFromClaims();
        return dto is null ? Unauthorized() : Ok(dto);
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpGet("admin-test")]
    public IActionResult AdminTest()
    {
        return Ok(new { message = "Admin access granted." });
    }

    [Authorize(Roles = nameof(UserRole.Caterer))]
    [HttpGet("caterer-test")]
    public IActionResult CatererTest()
    {
        return Ok(new { message = "Caterer access granted." });
    }

    [Authorize(Roles = nameof(UserRole.User))]
    [HttpGet("user-test")]
    public IActionResult UserTest()
    {
        return Ok(new { message = "User access granted." });
    }

    private CurrentUserDto? CurrentUserFromClaims()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrEmpty(idValue) || !int.TryParse(idValue, out var id))
            return null;

        var email = User.FindFirstValue(ClaimTypes.Email)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Email);
        var name = User.FindFirstValue(ClaimTypes.Name);
        var roleValue = User.FindFirstValue(ClaimTypes.Role);
        if (email is null || name is null || roleValue is null)
            return null;

        if (!Enum.TryParse<UserRole>(roleValue, out var role))
            return null;

        return new CurrentUserDto(id, email, name, role);
    }

    private static CurrentUserDto MapUser(AppUser user)
        => new(user.Id, user.Email, user.DisplayName, user.Role);

    private static string NormalizeEmail(string email)
        => email.Trim().ToLowerInvariant();

    private async Task LogAuthAsync(
        LogEventType eventType,
        string message,
        string email,
        int? userId,
        CancellationToken ct)
    {
        _db.SystemLogs.Add(new SystemLog
        {
            EventType = eventType,
            Message = message,
            Details = email,
            AppUserId = userId,
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
    }
}
