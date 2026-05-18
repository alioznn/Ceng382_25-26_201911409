namespace Catering.WebApi.Models;

public class MenuItem
{
    public int Id { get; set; }
    public int CatererProfileId { get; set; }
    public string Title { get; set; } = null!;
    public decimal Price { get; set; }
    public string Description { get; set; } = null!;
    public string ImageUrl { get; set; } = null!;
    public bool IsAvailable { get; set; } = true;

    public CatererProfile CatererProfile { get; set; } = null!;
    public ICollection<MenuItemOptionGroup> OptionGroups { get; set; } = new List<MenuItemOptionGroup>();
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
