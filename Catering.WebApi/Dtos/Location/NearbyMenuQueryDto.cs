namespace Catering.WebApi.Dtos.Location;

/// <summary>Optional geo filters for menu browsing (bound manually in MenuController).</summary>
public sealed class NearbyMenuQueryDto
{
    public double? UserLatitude { get; set; }
    public double? UserLongitude { get; set; }
    public double? MaxDistanceKm { get; set; }
}
