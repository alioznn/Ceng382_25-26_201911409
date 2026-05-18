using System.ComponentModel.DataAnnotations;
using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Dtos.Ratings;

public sealed class CreateRatingRequestDto
{
    [Required]
    public int OrderId { get; set; }

    [Required]
    public RatingTargetType TargetType { get; set; }

    /// <summary>Required when TargetType is MenuItem; ignored for Caterer ratings.</summary>
    public int? MenuItemId { get; set; }

    [Range(1, 5)]
    public int Stars { get; set; }

    [MaxLength(2000)]
    public string? Comment { get; set; }
}
