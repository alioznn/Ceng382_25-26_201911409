using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Models;

public class Rating
{
    public int Id { get; set; }
    public int AppUserId { get; set; }
    public int OrderId { get; set; }
    public RatingTargetType TargetType { get; set; }
    public int? MenuItemId { get; set; }
    public int? CatererProfileId { get; set; }
    public int Stars { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public AppUser AppUser { get; set; } = null!;
    public Order Order { get; set; } = null!;
    public MenuItem? MenuItem { get; set; }
    public CatererProfile? CatererProfile { get; set; }
}
