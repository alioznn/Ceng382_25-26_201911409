namespace Catering.WebApi.Dtos.Ratings;

/// <summary>Public teaser for summaries (optional reviewer name).</summary>
public sealed record RatingCommentPreviewDto(
    int Stars,
    string? Comment,
    DateTime CreatedAtUtc,
    string? ReviewerDisplayName);
