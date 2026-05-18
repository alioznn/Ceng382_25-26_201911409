using System.ComponentModel.DataAnnotations;
using Catering.MvcClient.Models.Enums;

namespace Catering.MvcClient.Models.ViewModels;

public sealed class RatingCreateViewModel
{
    public int OrderId { get; set; }

    [Required]
    public RatingTargetType TargetType { get; set; }

    public int? MenuItemId { get; set; }

    [Range(1, 5)]
    public int Stars { get; set; } = 5;

    [MaxLength(2000)]
    public string? Comment { get; set; }
}
