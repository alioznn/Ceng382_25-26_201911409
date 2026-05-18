namespace Catering.WebApi.Models;

public class CartItemOption
{
    public int Id { get; set; }
    public int CartItemId { get; set; }
    public int MenuItemOptionId { get; set; }

    public CartItem CartItem { get; set; } = null!;
    public MenuItemOption MenuItemOption { get; set; } = null!;
}
