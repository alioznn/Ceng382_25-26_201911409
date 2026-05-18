namespace Catering.WebApi.Dtos.Location;

/// <summary>Distance between user location and a caterer (Google Distance Matrix or Haversine in fake mode).</summary>
public sealed record DistanceResultDto(double DistanceKm, string? DurationText);
