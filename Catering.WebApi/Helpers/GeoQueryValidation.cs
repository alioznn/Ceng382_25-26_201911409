namespace Catering.WebApi.Helpers;

public static class GeoQueryValidation
{
    /// <summary>Returns an error message or null when valid / when geo is not used.</summary>
    public static string? ValidateOptionalLocationQuery(double? userLatitude, double? userLongitude, double? maxDistanceKm)
    {
        var hasLat = userLatitude.HasValue;
        var hasLng = userLongitude.HasValue;

        if (hasLat ^ hasLng)
            return "userLatitude and userLongitude must both be provided together.";

        if (maxDistanceKm.HasValue && (!hasLat || !hasLng))
            return "maxDistanceKm requires userLatitude and userLongitude.";

        if (!hasLat || !hasLng)
            return null;

        if (userLatitude is < -90 or > 90)
            return "userLatitude must be between -90 and 90.";

        if (userLongitude is < -180 or > 180)
            return "userLongitude must be between -180 and 180.";

        if (maxDistanceKm.HasValue && maxDistanceKm.Value <= 0)
            return "maxDistanceKm must be greater than 0.";

        return null;
    }

    public static bool UsesLocationFilter(double? userLatitude, double? userLongitude) =>
        userLatitude.HasValue && userLongitude.HasValue;
}
