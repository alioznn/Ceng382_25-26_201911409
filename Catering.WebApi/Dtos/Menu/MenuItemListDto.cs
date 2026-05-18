namespace Catering.WebApi.Dtos.Menu;

public sealed record MenuItemListDto(
    int Id,
    string Title,
    string Description,
    decimal Price,
    string ImageUrl,
    string CatererName,
    double? AverageMenuRating,
    double? AverageCatererRating,
    double? DistanceKm = null,
    string? DurationText = null);
