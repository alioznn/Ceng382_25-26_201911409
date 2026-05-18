namespace Catering.WebApi.Dtos.Ratings;

public sealed record CatererRatingSummaryDto(
    double? AverageScore,
    int RatingCount,
    IReadOnlyList<RatingCommentPreviewDto> LatestComments);
