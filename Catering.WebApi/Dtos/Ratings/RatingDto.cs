using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Dtos.Ratings;

public sealed record RatingDto(
    int Id,
    int OrderId,
    RatingTargetType TargetType,
    int? MenuItemId,
    string? MenuItemTitle,
    int? CatererProfileId,
    string? CatererBusinessName,
    int Stars,
    string? Comment,
    DateTime CreatedAtUtc);
