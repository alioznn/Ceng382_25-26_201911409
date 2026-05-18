namespace Catering.WebApi.Options;

public sealed class GoogleMapsSettings
{
    public const string SectionName = "GoogleMaps";

    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Full URL to the Distance Matrix JSON endpoint (production uses Google).</summary>
    public string DistanceMatrixUrl { get; set; } =
        "https://maps.googleapis.com/maps/api/distancematrix/json";

    public double DefaultMaxDistanceKm { get; set; } = 10;

    /// <summary>
    /// When true, distances use Haversine (approximate); HTTP Distance Matrix is skipped but configuration stays wired for production.
    /// </summary>
    public bool UseFakeGoogleMapsForDevelopment { get; set; } = true;
}
