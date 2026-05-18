namespace Catering.WebApi.Dtos.Ratings;

public sealed record MenuItemRatingSummaryDto(
    double? AverageScore,
    int RatingCount,
    IReadOnlyList<RatingCommentPreviewDto> LatestComments);
