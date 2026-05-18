using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Catering.WebApi.Data;
using Catering.WebApi.Dtos.Dashboard;
using Catering.WebApi.Models;
using Catering.WebApi.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Catering.WebApi.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("admin")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<AdminDashboardDto>> Admin(CancellationToken ct)
    {
        var viewerId = TryGetUserId();
        if (viewerId is null)
            return Unauthorized();

        var totalUsers = await _db.AppUsers.CountAsync(ct);
        var totalCaterers = await _db.AppUsers.CountAsync(u => u.Role == UserRole.Caterer, ct);
        var totalNormalUsers = await _db.AppUsers.CountAsync(u => u.Role == UserRole.User, ct);
        var totalMenuItems = await _db.MenuItems.CountAsync(ct);
        var totalOrders = await _db.Orders.CountAsync(ct);
        var completedOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Completed, ct);
        var pendingOrders = await _db.Orders.CountAsync(
            o => o.Status != OrderStatus.Completed && o.Status != OrderStatus.Cancelled,
            ct);
        var totalLogs = await _db.SystemLogs.CountAsync(ct);

        var latestLogs = await _db.SystemLogs
            .AsNoTracking()
            .OrderByDescending(l => l.CreatedAtUtc)
            .Take(10)
            .Select(l => new SystemLogSummaryDto(
                l.Id,
                l.EventType,
                l.Message,
                l.Details,
                l.AppUserId,
                l.CreatedAtUtc))
            .ToListAsync(ct);

        await LogDashboardViewAsync(LogEventType.AdminAction, "Admin dashboard viewed.", viewerId.Value, ct);

        return Ok(new AdminDashboardDto(
            totalUsers,
            totalCaterers,
            totalNormalUsers,
            totalMenuItems,
            totalOrders,
            completedOrders,
            pendingOrders,
            totalLogs,
            latestLogs));
    }

    [HttpGet("caterer")]
    [Authorize(Roles = nameof(UserRole.Caterer))]
    public async Task<ActionResult<CatererDashboardDto>> Caterer(CancellationToken ct)
    {
        var userId = TryGetUserId();
        if (userId is null)
            return Unauthorized();

        var profile = await _db.CatererProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.AppUserId == userId.Value, ct);

        if (profile is null)
            return NotFound(new { message = "Caterer profile not found for this account." });

        var profileId = profile.Id;

        var totalMenuItems = await _db.MenuItems.CountAsync(m => m.CatererProfileId == profileId, ct);
        var totalReceived = await _db.Orders.CountAsync(o => o.CatererProfileId == profileId, ct);
        var completed = await _db.Orders.CountAsync(
            o => o.CatererProfileId == profileId && o.Status == OrderStatus.Completed,
            ct);
        var pending = await _db.Orders.CountAsync(
            o => o.CatererProfileId == profileId
                 && o.Status != OrderStatus.Completed
                 && o.Status != OrderStatus.Cancelled,
            ct);

        var catererRatings = _db.Ratings.Where(r =>
            r.TargetType == RatingTargetType.Caterer && r.CatererProfileId == profileId);
        double? avgCatererRating = await AverageStarsAsync(catererRatings, ct);

        var menuItemRatings = _db.Ratings.Where(r =>
            r.TargetType == RatingTargetType.MenuItem
            && r.MenuItem != null
            && r.MenuItem.CatererProfileId == profileId);
        double? avgMenuItemRating = await AverageStarsAsync(menuItemRatings, ct);

        var revenue = await _db.Orders
            .Where(o => o.CatererProfileId == profileId && o.Status == OrderStatus.Completed)
            .SumAsync(o => o.Total, ct);

        var latestOrders = await _db.Orders
            .AsNoTracking()
            .Where(o => o.CatererProfileId == profileId)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(10)
            .Select(o => new OrderSummaryDto(
                o.Id,
                o.Status,
                o.PaymentStatus,
                o.Total,
                o.CreatedAtUtc,
                o.CompletedAtUtc,
                o.Items.Count,
                o.CatererProfile.BusinessName,
                o.AppUser.DisplayName))
            .ToListAsync(ct);

        await LogDashboardViewAsync(LogEventType.CatererAction, "Caterer dashboard viewed.", userId.Value, ct);

        return Ok(new CatererDashboardDto(
            profileId,
            profile.BusinessName,
            totalMenuItems,
            totalReceived,
            completed,
            pending,
            avgCatererRating,
            avgMenuItemRating,
            revenue,
            latestOrders));
    }

    [HttpGet("user")]
    [Authorize(Roles = nameof(UserRole.User))]
    public async Task<ActionResult<UserDashboardDto>> UserDashboard(CancellationToken ct)
    {
        var userId = TryGetUserId();
        if (userId is null)
            return Unauthorized();

        var profile = await _db.AppUsers
            .AsNoTracking()
            .Where(u => u.Id == userId.Value)
            .Select(u => new { u.DisplayName })
            .FirstOrDefaultAsync(ct);

        if (profile is null)
            return NotFound(new { message = "User not found." });

        var totalPurchases = await _db.Orders.CountAsync(o => o.AppUserId == userId.Value, ct);
        var completedPurchases = await _db.Orders.CountAsync(
            o => o.AppUserId == userId.Value && o.Status == OrderStatus.Completed,
            ct);
        var pendingPurchases = await _db.Orders.CountAsync(
            o => o.AppUserId == userId.Value
                 && o.Status != OrderStatus.Completed
                 && o.Status != OrderStatus.Cancelled,
            ct);

        var totalSpent = await _db.Orders
            .Where(o => o.AppUserId == userId.Value && o.Status == OrderStatus.Completed)
            .SumAsync(o => o.Total, ct);

        var latestOrders = await _db.Orders
            .AsNoTracking()
            .Where(o => o.AppUserId == userId.Value)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(10)
            .Select(o => new OrderSummaryDto(
                o.Id,
                o.Status,
                o.PaymentStatus,
                o.Total,
                o.CreatedAtUtc,
                o.CompletedAtUtc,
                o.Items.Count,
                o.CatererProfile.BusinessName,
                null))
            .ToListAsync(ct);

        var latestRatings = await _db.Ratings
            .AsNoTracking()
            .Where(r => r.AppUserId == userId.Value)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Take(10)
            .Select(r => new UserRatingSummaryDto(
                r.Id,
                r.TargetType,
                r.Stars,
                r.Comment,
                r.CreatedAtUtc,
                r.MenuItem != null ? r.MenuItem.Title : null,
                r.MenuItem != null
                    ? r.MenuItem.CatererProfile.BusinessName
                    : r.CatererProfile != null
                        ? r.CatererProfile.BusinessName
                        : null))
            .ToListAsync(ct);

        await LogDashboardViewAsync(LogEventType.UserAction, "User dashboard viewed.", userId.Value, ct);

        return Ok(new UserDashboardDto(
            userId.Value,
            profile.DisplayName,
            totalPurchases,
            completedPurchases,
            pendingPurchases,
            totalSpent,
            latestOrders,
            latestRatings));
    }

    private int? TryGetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(raw, out var id) ? id : null;
    }

    private async Task<double?> AverageStarsAsync(IQueryable<Rating> query, CancellationToken ct)
    {
        if (!await query.AnyAsync(ct))
            return null;

        return await query.AverageAsync(r => (double)r.Stars, ct);
    }

    private async Task LogDashboardViewAsync(LogEventType eventType, string message, int appUserId, CancellationToken ct)
    {
        _db.SystemLogs.Add(new SystemLog
        {
            EventType = eventType,
            Message = message,
            Details = null,
            AppUserId = appUserId,
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
    }
}
