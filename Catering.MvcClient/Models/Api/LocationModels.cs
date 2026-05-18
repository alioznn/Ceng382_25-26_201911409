namespace Catering.MvcClient.Models.Api;

public sealed record NearbyCatererDto(
    int CatererProfileId,
    string BusinessName,
    string City,
    string AddressLine,
    double Latitude,
    double Longitude,
    double DistanceKm,
    string? DurationText,
    double? AverageCatererRating,
    int MenuItemCount);
