using Catering.WebApi.Data;
using Catering.WebApi.Dtos.Location;
using Catering.WebApi.Helpers;
using Catering.WebApi.Models.Enums;
using Catering.WebApi.Options;
using Catering.WebApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Catering.WebApi.Controllers;

[ApiController]
[Route("api/caterers")]
public class CaterersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IGoogleMapsDistanceService _distanceService;
    private readonly IOptions<GoogleMapsSettings> _googleMaps;

    public CaterersController(
        AppDbContext db,
        IGoogleMapsDistanceService distanceService,
        IOptions<GoogleMapsSettings> googleMaps)
    {
        _db = db;
        _distanceService = distanceService;
        _googleMaps = googleMaps;
    }

    /// <summary>
    /// Caterers within driving distance of the user. Requires <paramref name="userLatitude"/> and <paramref name="userLongitude"/>.
    /// Uses Google Distance Matrix unless <c>UseFakeGoogleMapsForDevelopment</c> is enabled (Haversine).
    /// </summary>
    [AllowAnonymous]
    [HttpGet("nearby")]
    public async Task<ActionResult<List<NearbyCatererDto>>> GetNearby(
        [FromQuery] double? userLatitude,
        [FromQuery] double? userLongitude,
        [FromQuery] double? maxDistanceKm,
        CancellationToken ct = default)
    {
        var validationMsg = GeoQueryValidation.ValidateOptionalLocationQuery(userLatitude, userLongitude, maxDistanceKm);
        if (validationMsg is not null)
            return BadRequest(new { message = validationMsg });

        if (!GeoQueryValidation.UsesLocationFilter(userLatitude, userLongitude))
            return BadRequest(new { message = "userLatitude and userLongitude are required." });

        var maxKm = maxDistanceKm ?? _googleMaps.Value.DefaultMaxDistanceKm;

        var caterers = await _db.CatererProfiles.AsNoTracking()
            .Select(c => new
            {
                c.Id,
                c.BusinessName,
                c.City,
                c.AddressLine,
                c.Latitude,
                c.Longitude,
                MenuCount = c.MenuItems.Count(mi => mi.IsAvailable),
                CatererAvg = c.Ratings.Any(r => r.TargetType == RatingTargetType.Caterer)
                    ? (double?)c.Ratings.Where(r => r.TargetType == RatingTargetType.Caterer).Average(r => r.Stars)
                    : null
            })
            .ToListAsync(ct);

        var pairs = caterers.Select(c => (c.Id, c.Latitude, c.Longitude)).ToList();
        var distances = await _distanceService.GetDistancesForCatererProfilesAsync(
            userLatitude!.Value,
            userLongitude!.Value,
            pairs,
            ct);

        var results = caterers
            .Where(c => distances.TryGetValue(c.Id, out var d) && d.DistanceKm <= maxKm)
            .Select(c =>
            {
                var d = distances[c.Id];
                return new NearbyCatererDto(
                    c.Id,
                    c.BusinessName,
                    c.City,
                    c.AddressLine,
                    c.Latitude,
                    c.Longitude,
                    d.DistanceKm,
                    d.DurationText,
                    c.CatererAvg,
                    c.MenuCount);
            })
            .OrderBy(r => r.DistanceKm)
            .ToList();

        SystemLogAudit.Append(_db, LogEventType.NearbySearch,
            $"Nearby caterers query (max {maxKm} km).",
            $"userLat={userLatitude}, userLng={userLongitude}, results={results.Count}",
            null);
        await _db.SaveChangesAsync(ct);

        return Ok(results);
    }
}
