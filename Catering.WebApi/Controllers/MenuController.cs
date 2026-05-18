using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Catering.WebApi.Data;
using Catering.WebApi.Dtos.Location;
using Catering.WebApi.Dtos.Menu;
using Catering.WebApi.Helpers;
using Catering.WebApi.Models;
using Catering.WebApi.Models.Enums;
using Catering.WebApi.Options;
using Catering.WebApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Catering.WebApi.Controllers;

[ApiController]
[Route("api/menu")]
public class MenuController : ControllerBase
{
    private const int MaxPageSize = 100;
    private readonly AppDbContext _db;
    private readonly IGoogleMapsDistanceService _distanceService;
    private readonly IOptions<GoogleMapsSettings> _googleMaps;

    public MenuController(
        AppDbContext db,
        IGoogleMapsDistanceService distanceService,
        IOptions<GoogleMapsSettings> googleMaps)
    {
        _db = db;
        _distanceService = distanceService;
        _googleMaps = googleMaps;
    }

    /// <summary>
    /// Browse menu items (available items only). Supports search, caterer filter, price range, paging.
    /// Optional <paramref name="userLatitude"/> / <paramref name="userLongitude"/> / <paramref name="maxDistanceKm"/> restrict results to caterers within driving distance (Google Distance Matrix, or Haversine when fake mode is enabled).
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<PagedResultDto<MenuItemListDto>>> GetMenuItems(
        [FromQuery] string? search,
        [FromQuery] int? catererId,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] double? userLatitude,
        [FromQuery] double? userLongitude,
        [FromQuery] double? maxDistanceKm,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var validationMsg = GeoQueryValidation.ValidateOptionalLocationQuery(userLatitude, userLongitude, maxDistanceKm);
        if (validationMsg is not null)
            return BadRequest(new { message = validationMsg });

        if (page < 1)
            page = 1;
        if (pageSize < 1)
            pageSize = 10;
        pageSize = Math.Min(pageSize, MaxPageSize);

        var query = _db.MenuItems.AsNoTracking().Where(m => m.IsAvailable);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(m => m.Title.Contains(term) || m.Description.Contains(term));
        }

        if (catererId is not null)
            query = query.Where(m => m.CatererProfileId == catererId.Value);

        if (minPrice is not null)
            query = query.Where(m => m.Price >= minPrice.Value);

        if (maxPrice is not null)
            query = query.Where(m => m.Price <= maxPrice.Value);

        IReadOnlyDictionary<int, DistanceResultDto>? distances = null;

        if (GeoQueryValidation.UsesLocationFilter(userLatitude, userLongitude))
        {
            var maxKm = maxDistanceKm ?? _googleMaps.Value.DefaultMaxDistanceKm;

            var catererIdsInMenu = await query.Select(m => m.CatererProfileId).Distinct().ToListAsync(ct);
            var catererCoords = await _db.CatererProfiles.AsNoTracking()
                .Where(c => catererIdsInMenu.Contains(c.Id))
                .Select(c => new { c.Id, c.Latitude, c.Longitude })
                .ToListAsync(ct);

            var pairs = catererCoords.Select(c => (c.Id, c.Latitude, c.Longitude)).ToList();
            distances = await _distanceService.GetDistancesForCatererProfilesAsync(
                userLatitude!.Value,
                userLongitude!.Value,
                pairs,
                ct);

            var allowed = distances
                .Where(kv => kv.Value.DistanceKm <= maxKm)
                .Select(kv => kv.Key)
                .ToHashSet();

            query = query.Where(m => allowed.Contains(m.CatererProfileId));

            SystemLogAudit.Append(_db, LogEventType.NearbySearch,
                $"Menu listing filtered by location (max {maxKm} km).",
                $"userLat={userLatitude}, userLng={userLongitude}, caterersInRadius={allowed.Count}",
                TryGetUserId());
            await _db.SaveChangesAsync(ct);
        }

        var totalCount = await query.CountAsync(ct);

        var rawItems = await query
            .OrderBy(m => m.Title)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new
            {
                m.Id,
                m.Title,
                m.Description,
                m.Price,
                m.ImageUrl,
                CatererName = m.CatererProfile.BusinessName,
                CatererProfileId = m.CatererProfileId,
                MenuAvg = m.Ratings.Any(r => r.TargetType == RatingTargetType.MenuItem)
                    ? (double?)m.Ratings.Where(r => r.TargetType == RatingTargetType.MenuItem).Average(r => r.Stars)
                    : null,
                CatererAvg = m.CatererProfile.Ratings.Any(r => r.TargetType == RatingTargetType.Caterer)
                    ? (double?)m.CatererProfile.Ratings.Where(r => r.TargetType == RatingTargetType.Caterer)
                        .Average(r => r.Stars)
                    : null
            })
            .ToListAsync(ct);

        var items = rawItems.Select(m =>
        {
            double? dKm = null;
            string? dur = null;
            if (distances is not null && distances.TryGetValue(m.CatererProfileId, out var dr))
            {
                dKm = dr.DistanceKm;
                dur = dr.DurationText;
            }

            return new MenuItemListDto(
                m.Id,
                m.Title,
                m.Description,
                m.Price,
                m.ImageUrl,
                m.CatererName,
                m.MenuAvg,
                m.CatererAvg,
                dKm,
                dur);
        }).ToList();

        return Ok(new PagedResultDto<MenuItemListDto>(items, totalCount, page, pageSize));
    }

    /// <summary>
    /// Menu item detail with option groups (single vs multi selection expressed via MinSelections/MaxSelections).
    /// </summary>
    [AllowAnonymous]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<MenuItemDetailDto>> GetMenuItem(int id, CancellationToken ct)
    {
        var item = await _db.MenuItems
            .AsNoTracking()
            .Include(m => m.CatererProfile)
            .Include(m => m.OptionGroups)
            .ThenInclude(g => g.Options)
            .FirstOrDefaultAsync(m => m.Id == id, ct);

        if (item is null)
            return NotFound();

        if (!item.IsAvailable && !await CanManageOrAdminMenuItemAsync(item.CatererProfileId, ct))
            return NotFound();

        var groups = item.OptionGroups
            .OrderBy(g => g.DisplayOrder)
            .Select(g => new MenuItemOptionGroupDto(
                g.Id,
                g.Name,
                g.DisplayOrder,
                g.MinSelections,
                g.MaxSelections,
                g.Options
                    .OrderBy(o => o.DisplayOrder)
                    .Select(o => new MenuItemOptionDto(
                        o.Id,
                        o.Name,
                        o.PriceChange,
                        o.DisplayOrder,
                        o.IsRemovableIngredient))
                    .ToList()))
            .ToList();

        var averages = await GetStoredRatingAveragesForMenuAsync(item.Id, item.CatererProfileId, ct);

        var dto = new MenuItemDetailDto(
            item.Id,
            item.CatererProfileId,
            item.Title,
            item.Description,
            item.Price,
            item.ImageUrl,
            item.IsAvailable,
            item.CatererProfile.BusinessName,
            averages.MenuAverage,
            averages.CatererAverage,
            groups);

        return Ok(dto);
    }

    [Authorize(Roles = nameof(UserRole.Caterer))]
    [HttpPost]
    public async Task<ActionResult<MenuItemDetailDto>> CreateMenuItem(
        [FromBody] CreateMenuItemDto dto,
        CancellationToken ct)
    {
        var validation = ValidateMenuWrite(dto.Title, dto.Price, dto.OptionGroups);
        if (validation is not null)
            return validation;

        var catererProfileId = await GetCatererProfileIdAsync(ct);
        if (catererProfileId is null)
            return Problem(statusCode: StatusCodes.Status403Forbidden, detail: "Caterer profile not found.");

        if (await TitleExistsForCatererAsync(catererProfileId.Value, dto.Title.Trim(), excludeMenuItemId: null, ct))
            return Conflict(new { message = "A menu item with this title already exists for your restaurant." });

        var userId = TryGetUserId();
        if (userId is null)
            return Unauthorized();

        var entity = new MenuItem
        {
            CatererProfileId = catererProfileId.Value,
            Title = dto.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(dto.Description) ? string.Empty : dto.Description.Trim(),
            Price = dto.Price,
            ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? string.Empty : dto.ImageUrl.Trim(),
            IsAvailable = true
        };

        foreach (var groupDto in dto.OptionGroups.OrderBy(g => g.DisplayOrder))
        {
            var group = new MenuItemOptionGroup
            {
                Name = groupDto.Name.Trim(),
                DisplayOrder = groupDto.DisplayOrder,
                MinSelections = groupDto.MinSelections,
                MaxSelections = groupDto.MaxSelections
            };

            foreach (var optDto in groupDto.Options.OrderBy(o => o.DisplayOrder))
            {
                group.Options.Add(new MenuItemOption
                {
                    Name = optDto.Name.Trim(),
                    PriceChange = optDto.PriceChange,
                    DisplayOrder = optDto.DisplayOrder,
                    IsRemovableIngredient = optDto.IsRemovableIngredient
                });
            }

            entity.OptionGroups.Add(group);
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        _db.MenuItems.Add(entity);
        await _db.SaveChangesAsync(ct);

        await LogMenuAsync(LogEventType.MenuItemCreated, $"Menu item created (id={entity.Id}).", userId, ct);
        await tx.CommitAsync(ct);

        return CreatedAtAction(nameof(GetMenuItem), new { id = entity.Id }, await LoadDetailDtoAsync(entity.Id, ct));
    }

    [Authorize(Roles = nameof(UserRole.Caterer))]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<MenuItemDetailDto>> UpdateMenuItem(
        int id,
        [FromBody] UpdateMenuItemDto dto,
        CancellationToken ct)
    {
        var validation = ValidateMenuWrite(dto.Title, dto.Price, dto.OptionGroups);
        if (validation is not null)
            return validation;

        var catererProfileId = await GetCatererProfileIdAsync(ct);
        if (catererProfileId is null)
            return Problem(statusCode: StatusCodes.Status403Forbidden, detail: "Caterer profile not found.");

        if (await TitleExistsForCatererAsync(catererProfileId.Value, dto.Title.Trim(), excludeMenuItemId: id, ct))
            return Conflict(new { message = "A menu item with this title already exists for your restaurant." });

        var userId = TryGetUserId();
        if (userId is null)
            return Unauthorized();

        var item = await _db.MenuItems
            .Include(m => m.OptionGroups)
            .ThenInclude(g => g.Options)
            .FirstOrDefaultAsync(m => m.Id == id && m.CatererProfileId == catererProfileId.Value, ct);

        if (item is null)
            return NotFound();

        item.Title = dto.Title.Trim();
        item.Description = string.IsNullOrWhiteSpace(dto.Description) ? string.Empty : dto.Description.Trim();
        item.Price = dto.Price;
        item.ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? string.Empty : dto.ImageUrl.Trim();
        item.IsAvailable = dto.IsAvailable;

        _db.MenuItemOptions.RemoveRange(item.OptionGroups.SelectMany(g => g.Options));
        _db.MenuItemOptionGroups.RemoveRange(item.OptionGroups);
        item.OptionGroups.Clear();

        foreach (var groupDto in dto.OptionGroups.OrderBy(g => g.DisplayOrder))
        {
            var group = new MenuItemOptionGroup
            {
                MenuItemId = item.Id,
                Name = groupDto.Name.Trim(),
                DisplayOrder = groupDto.DisplayOrder,
                MinSelections = groupDto.MinSelections,
                MaxSelections = groupDto.MaxSelections
            };

            foreach (var optDto in groupDto.Options.OrderBy(o => o.DisplayOrder))
            {
                group.Options.Add(new MenuItemOption
                {
                    Name = optDto.Name.Trim(),
                    PriceChange = optDto.PriceChange,
                    DisplayOrder = optDto.DisplayOrder,
                    IsRemovableIngredient = optDto.IsRemovableIngredient
                });
            }

            item.OptionGroups.Add(group);
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await _db.SaveChangesAsync(ct);

        await LogMenuAsync(LogEventType.MenuItemUpdated, $"Menu item updated (id={item.Id}).", userId, ct);
        await tx.CommitAsync(ct);

        var detail = await LoadDetailDtoAsync(item.Id, ct);
        return Ok(detail);
    }

    [Authorize(Roles = nameof(UserRole.Caterer))]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteOwnMenuItem(int id, CancellationToken ct)
    {
        var catererProfileId = await GetCatererProfileIdAsync(ct);
        if (catererProfileId is null)
            return Problem(statusCode: StatusCodes.Status403Forbidden, detail: "Caterer profile not found.");

        var userId = TryGetUserId();
        if (userId is null)
            return Unauthorized();

        var item = await _db.MenuItems.FirstOrDefaultAsync(
            m => m.Id == id && m.CatererProfileId == catererProfileId.Value,
            ct);

        if (item is null)
            return NotFound();

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        _db.MenuItems.Remove(item);
        await _db.SaveChangesAsync(ct);

        await LogMenuAsync(LogEventType.MenuItemDeleted, $"Menu item deleted (id={id}).", userId, ct);
        await tx.CommitAsync(ct);

        return NoContent();
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("admin/{id:int}")]
    public async Task<IActionResult> AdminDeleteMenuItem(int id, CancellationToken ct)
    {
        var userId = TryGetUserId();
        if (userId is null)
            return Unauthorized();

        var item = await _db.MenuItems.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (item is null)
            return NotFound();

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        _db.MenuItems.Remove(item);
        await _db.SaveChangesAsync(ct);

        await LogMenuAsync(LogEventType.MenuItemDeleted, $"Menu item deleted by admin (id={id}).", userId, ct);
        await tx.CommitAsync(ct);

        return NoContent();
    }

    private async Task<bool> CanManageOrAdminMenuItemAsync(int catererProfileId, CancellationToken ct)
    {
        if (User.IsInRole(nameof(UserRole.Admin)))
            return true;

        var uid = TryGetUserId();
        if (uid is null || !User.IsInRole(nameof(UserRole.Caterer)))
            return false;

        return await _db.CatererProfiles.AnyAsync(p => p.Id == catererProfileId && p.AppUserId == uid.Value, ct);
    }

    private async Task<int?> GetCatererProfileIdAsync(CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return null;

        return await _db.CatererProfiles.AsNoTracking()
            .Where(p => p.AppUserId == uid.Value)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync(ct);
    }

    private int? TryGetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(raw, out var id) ? id : null;
    }

    private async Task<bool> TitleExistsForCatererAsync(
        int catererProfileId,
        string titleNormalized,
        int? excludeMenuItemId,
        CancellationToken ct)
    {
        var lower = titleNormalized.ToLowerInvariant();
        var query = _db.MenuItems.Where(m =>
            m.CatererProfileId == catererProfileId
            && m.Title.ToLower() == lower);

        if (excludeMenuItemId is not null)
            query = query.Where(m => m.Id != excludeMenuItemId.Value);

        return await query.AnyAsync(ct);
    }

    private ActionResult? ValidateMenuWrite(
        string title,
        decimal price,
        IList<CreateMenuItemOptionGroupDto> groups)
    {
        if (string.IsNullOrWhiteSpace(title))
            return BadRequest(new { message = "Title is required." });

        if (price <= 0)
            return BadRequest(new { message = "Price must be greater than 0." });

        foreach (var g in groups)
        {
            if (string.IsNullOrWhiteSpace(g.Name))
                return BadRequest(new { message = "Each option group requires a name." });

            if (g.MinSelections < 0 || g.MaxSelections < g.MinSelections)
                return BadRequest(new { message = $"Invalid selection bounds for group '{g.Name.Trim()}'. MaxSelections must be >= MinSelections and both must be non-negative." });

            if (g.Options is null || g.Options.Count == 0)
                return BadRequest(new { message = $"Option group '{g.Name.Trim()}' must contain at least one option." });

            foreach (var o in g.Options)
            {
                if (string.IsNullOrWhiteSpace(o.Name))
                    return BadRequest(new { message = "Each option requires a name." });
            }
        }

        return null;
    }

    private async Task LogMenuAsync(LogEventType type, string message, int? userId, CancellationToken ct)
    {
        _db.SystemLogs.Add(new SystemLog
        {
            EventType = type,
            Message = message,
            Details = null,
            AppUserId = userId,
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
    }

    private async Task<MenuItemDetailDto> LoadDetailDtoAsync(int menuItemId, CancellationToken ct)
    {
        var item = await _db.MenuItems
            .AsNoTracking()
            .Include(m => m.CatererProfile)
            .Include(m => m.OptionGroups)
            .ThenInclude(g => g.Options)
            .FirstAsync(m => m.Id == menuItemId, ct);

        var groups = item.OptionGroups
            .OrderBy(g => g.DisplayOrder)
            .Select(g => new MenuItemOptionGroupDto(
                g.Id,
                g.Name,
                g.DisplayOrder,
                g.MinSelections,
                g.MaxSelections,
                g.Options
                    .OrderBy(o => o.DisplayOrder)
                    .Select(o => new MenuItemOptionDto(
                        o.Id,
                        o.Name,
                        o.PriceChange,
                        o.DisplayOrder,
                        o.IsRemovableIngredient))
                    .ToList()))
            .ToList();

        var averages = await GetStoredRatingAveragesForMenuAsync(item.Id, item.CatererProfileId, ct);

        return new MenuItemDetailDto(
            item.Id,
            item.CatererProfileId,
            item.Title,
            item.Description,
            item.Price,
            item.ImageUrl,
            item.IsAvailable,
            item.CatererProfile.BusinessName,
            averages.MenuAverage,
            averages.CatererAverage,
            groups);
    }

    /// <summary>
    /// Ratings from <see cref="Rating"/> rows (same source as listing endpoint averages).
    /// </summary>
    private async Task<(double? MenuAverage, double? CatererAverage)> GetStoredRatingAveragesForMenuAsync(
        int menuItemId,
        int catererProfileId,
        CancellationToken ct)
    {
        var menuStars = await _db.Ratings.AsNoTracking()
            .Where(r => r.MenuItemId == menuItemId && r.TargetType == RatingTargetType.MenuItem)
            .Select(r => r.Stars)
            .ToListAsync(ct);

        var catererStars = await _db.Ratings.AsNoTracking()
            .Where(r => r.CatererProfileId == catererProfileId && r.TargetType == RatingTargetType.Caterer)
            .Select(r => r.Stars)
            .ToListAsync(ct);

        double? menuAvg = menuStars.Count == 0 ? null : menuStars.Average(s => s);
        double? catererAvg = catererStars.Count == 0 ? null : catererStars.Average(s => s);

        return (menuAvg, catererAvg);
    }
}
