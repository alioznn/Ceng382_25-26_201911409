using Catering.WebApi.Dtos.Location;

namespace Catering.WebApi.Services;

public interface IGoogleMapsDistanceService
{
    /// <summary>
    /// Returns driving distance (km) and duration text from Google Distance Matrix, or Haversine when fake mode is enabled.
    /// </summary>
    Task<DistanceResultDto> GetDistanceAsync(
        double userLatitude,
        double userLongitude,
        double catererLatitude,
        double catererLongitude,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Batch distances for many caterers (single Distance Matrix request when not in fake mode; batched by destination limit).
    /// </summary>
    Task<IReadOnlyDictionary<int, DistanceResultDto>> GetDistancesForCatererProfilesAsync(
        double userLatitude,
        double userLongitude,
        IReadOnlyList<(int CatererProfileId, double Latitude, double Longitude)> caterers,
        CancellationToken cancellationToken = default);
}
