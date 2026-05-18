using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Catering.WebApi.Data;
using Catering.WebApi.Dtos.Ratings;
using Catering.WebApi.Helpers;
using Catering.WebApi.Models;
using Catering.WebApi.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Catering.WebApi.Controllers;

[ApiController]
[Route("api/ratings")]
public class RatingsController : ControllerBase
{
    private const int MaxLatestComments = 50;
    private readonly AppDbContext _db;

    public RatingsController(AppDbContext db)
    {
        _db = db;
    }

    private int? TryGetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(raw, out var id) ? id : null;
    }

    [Authorize(Roles = nameof(UserRole.User))]
    [HttpPost]
    public async Task<ActionResult<RatingDto>> CreateRating([FromBody] CreateRatingRequestDto dto, CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return Unauthorized();

        if (dto.Stars is < 1 or > 5)
            return BadRequest(new { message = "Stars must be between 1 and 5." });

        if (!Enum.IsDefined(dto.TargetType))
        {
            SystemLogAudit.Append(_db, LogEventType.RatingInvalidAttempt,
                "Rating rejected: unknown target type.", $"target={(int)dto.TargetType}", uid.Value);
            await _db.SaveChangesAsync(ct);
            return BadRequest(new { message = "Invalid rating target type." });
        }

        switch (dto.TargetType)
        {
            case RatingTargetType.MenuItem:
                if (dto.MenuItemId is null)
                    return BadRequest(new { message = "MenuItemId is required for menu-item ratings." });
                break;
            case RatingTargetType.Caterer:
                break;
            default:
                return BadRequest(new { message = "Invalid target type." });
        }

        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == dto.OrderId, ct);

        if (order is null || order.AppUserId != uid.Value)
        {
            SystemLogAudit.Append(_db, LogEventType.RatingInvalidAttempt,
                "Rating rejected: order missing or does not belong to user.",
                $"orderId={dto.OrderId},target={dto.TargetType}",
                uid.Value);
            await _db.SaveChangesAsync(ct);
            return BadRequest(new { message = "Order not found or not eligible for ratings." });
        }

        if (order.Status != OrderStatus.Completed)
        {
            SystemLogAudit.Append(_db, LogEventType.RatingInvalidAttempt,
                $"Rating rejected: order {dto.OrderId} is not Completed (status={order.Status}).",
                null,
                uid.Value);
            await _db.SaveChangesAsync(ct);
            return BadRequest(new { message = "You can rate only completed orders." });
        }

        if (dto.TargetType == RatingTargetType.MenuItem)
        {
            var mid = dto.MenuItemId!.Value;

            var purchased = order.Items.Any(li => li.MenuItemId == mid);
            if (!purchased)
            {
                SystemLogAudit.Append(_db, LogEventType.RatingInvalidAttempt,
                    $"Rating rejected: menu item {mid} was not purchased in order {order.Id}.",
                    null,
                    uid.Value);
                await _db.SaveChangesAsync(ct);
                return BadRequest(new { message = "You did not purchase that menu item on this order." });
            }

            var duplicateMenu = await _db.Ratings.AnyAsync(r =>
                    r.AppUserId == uid.Value
                    && r.OrderId == order.Id
                    && r.TargetType == RatingTargetType.MenuItem
                    && r.MenuItemId == mid,
                ct);

            if (duplicateMenu)
            {
                SystemLogAudit.Append(_db, LogEventType.RatingDuplicateAttempt,
                    $"Duplicate menu-item rating (order {order.Id}, menuItem {mid}).",
                    null,
                    uid.Value);
                await _db.SaveChangesAsync(ct);
                return Conflict(new { message = "You have already rated this menu item on this order." });
            }

            var ratingEntity = new Rating
            {
                AppUserId = uid.Value,
                OrderId = order.Id,
                TargetType = RatingTargetType.MenuItem,
                MenuItemId = mid,
                CatererProfileId = order.CatererProfileId,
                Stars = dto.Stars,
                Comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim(),
                CreatedAtUtc = DateTime.UtcNow
            };

            _db.Ratings.Add(ratingEntity);
            await _db.SaveChangesAsync(ct);

            SystemLogAudit.Append(_db, LogEventType.RatingSubmitted,
                $"Menu-item rating submitted (id={ratingEntity.Id}).",
                $"orderId={order.Id},menuItemId={mid},stars={dto.Stars}",
                uid.Value);
            await _db.SaveChangesAsync(ct);

            return CreatedAtAction(nameof(GetMenuSummary), new { menuItemId = mid },
                await MapRatingAsync(ratingEntity.Id, ct));
        }

        // Caterer rating
        if (dto.MenuItemId is not null)
        {
            SystemLogAudit.Append(_db, LogEventType.RatingInvalidAttempt,
                "Caterer rating should not specify MenuItemId.",
                $"order={dto.OrderId}",
                uid.Value);
            await _db.SaveChangesAsync(ct);
            return BadRequest(new { message = "Do not specify MenuItemId when rating the caterer." });
        }

        var catererId = order.CatererProfileId;

        var duplicateCaterer = await _db.Ratings.AnyAsync(r =>
                r.AppUserId == uid.Value
                && r.OrderId == order.Id
                && r.TargetType == RatingTargetType.Caterer
                && r.CatererProfileId == catererId,
            ct);

        if (duplicateCaterer)
        {
            SystemLogAudit.Append(_db, LogEventType.RatingDuplicateAttempt,
                $"Duplicate caterer rating (order {order.Id}, caterer {catererId}).",
                null,
                uid.Value);
            await _db.SaveChangesAsync(ct);
            return Conflict(new { message = "You have already rated this caterer on this order." });
        }

        var rating = new Rating
        {
            AppUserId = uid.Value,
            OrderId = order.Id,
            TargetType = RatingTargetType.Caterer,
            MenuItemId = null,
            CatererProfileId = catererId,
            Stars = dto.Stars,
            Comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Ratings.Add(rating);
        await _db.SaveChangesAsync(ct);

        SystemLogAudit.Append(_db, LogEventType.RatingSubmitted,
            $"Caterer rating submitted (id={rating.Id}).",
            $"orderId={order.Id},catererProfileId={catererId},stars={dto.Stars}",
            uid.Value);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetCatererSummary), new { catererProfileId = catererId },
            await MapRatingAsync(rating.Id, ct));
    }

    [AllowAnonymous]
    [HttpGet("menu/{menuItemId:int}")]
    public async Task<ActionResult<MenuItemRatingSummaryDto>> GetMenuSummary(
        int menuItemId,
        [FromQuery] int latestCount = 10,
        CancellationToken ct = default)
    {
        latestCount = Math.Clamp(latestCount, 1, MaxLatestComments);

        var exists = await _db.MenuItems.AnyAsync(m => m.Id == menuItemId, ct);
        if (!exists)
            return NotFound(new { message = "Menu item not found." });

        var baseQuery = _db.Ratings.AsNoTracking().Where(r =>
            r.MenuItemId == menuItemId && r.TargetType == RatingTargetType.MenuItem);

        var ratingCount = await baseQuery.CountAsync(ct);
        double? avg = null;
        if (ratingCount > 0)
            avg = await baseQuery.AverageAsync(r => (double)r.Stars, ct);

        var latest = await baseQuery
            .OrderByDescending(r => r.CreatedAtUtc)
            .Take(latestCount)
            .Include(r => r.AppUser)
            .Select(r => new RatingCommentPreviewDto(
                r.Stars,
                r.Comment,
                r.CreatedAtUtc,
                r.AppUser.DisplayName))
            .ToListAsync(ct);

        return Ok(new MenuItemRatingSummaryDto(avg, ratingCount, latest));
    }

    [AllowAnonymous]
    [HttpGet("caterer/{catererProfileId:int}")]
    public async Task<ActionResult<CatererRatingSummaryDto>> GetCatererSummary(
        int catererProfileId,
        [FromQuery] int latestCount = 10,
        CancellationToken ct = default)
    {
        latestCount = Math.Clamp(latestCount, 1, MaxLatestComments);

        var exists = await _db.CatererProfiles.AnyAsync(c => c.Id == catererProfileId, ct);
        if (!exists)
            return NotFound(new { message = "Caterer not found." });

        var baseQuery = _db.Ratings.AsNoTracking().Where(r =>
            r.CatererProfileId == catererProfileId && r.TargetType == RatingTargetType.Caterer);

        var ratingCount = await baseQuery.CountAsync(ct);
        double? avg = null;
        if (ratingCount > 0)
            avg = await baseQuery.AverageAsync(r => (double)r.Stars, ct);

        var latest = await baseQuery
            .OrderByDescending(r => r.CreatedAtUtc)
            .Take(latestCount)
            .Include(r => r.AppUser)
            .Select(r => new RatingCommentPreviewDto(
                r.Stars,
                r.Comment,
                r.CreatedAtUtc,
                r.AppUser.DisplayName))
            .ToListAsync(ct);

        return Ok(new CatererRatingSummaryDto(avg, ratingCount, latest));
    }

    [Authorize(Roles = nameof(UserRole.User))]
    [HttpGet("my")]
    public async Task<ActionResult<IReadOnlyList<RatingDto>>> GetMyRatings(CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return Unauthorized();

        var ids = await _db.Ratings.AsNoTracking()
            .Where(r => r.AppUserId == uid.Value)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => r.Id)
            .ToListAsync(ct);

        var list = new List<RatingDto>();
        foreach (var id in ids)
            list.Add(await MapRatingAsync(id, ct));

        return Ok(list);
    }

    private async Task<RatingDto> MapRatingAsync(int ratingId, CancellationToken ct)
    {
        var r = await _db.Ratings
            .AsNoTracking()
            .Include(x => x.MenuItem)
            .Include(x => x.CatererProfile)
            .FirstAsync(x => x.Id == ratingId, ct);

        return new RatingDto(
            r.Id,
            r.OrderId,
            r.TargetType,
            r.MenuItemId,
            r.MenuItem?.Title,
            r.CatererProfileId,
            r.CatererProfile?.BusinessName,
            r.Stars,
            r.Comment,
            r.CreatedAtUtc);
    }
}
