using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Dtos.Dashboard;

public sealed record UserRatingSummaryDto(
    int Id,
    RatingTargetType TargetType,
    int Stars,
    string? Comment,
    DateTime CreatedAtUtc,
    string? MenuItemTitle,
    string? CatererBusinessName);
