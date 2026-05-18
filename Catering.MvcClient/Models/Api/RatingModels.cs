using Catering.MvcClient.Models.Enums;

namespace Catering.MvcClient.Models.Api;

public sealed class CreateRatingRequestDto
{
    public int OrderId { get; set; }
    public RatingTargetType TargetType { get; set; }
    public int? MenuItemId { get; set; }
    public int Stars { get; set; }
    public string? Comment { get; set; }
}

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
