namespace Catering.WebApi.Models;

public class Cart
{
    public int Id { get; set; }
    public int AppUserId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public AppUser AppUser { get; set; } = null!;
    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}
