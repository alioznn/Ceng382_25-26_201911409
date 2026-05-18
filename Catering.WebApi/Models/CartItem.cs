namespace Catering.WebApi.Models;

public class CartItem
{
    public int Id { get; set; }
    public int CartId { get; set; }
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPriceSnapshot { get; set; }

    public Cart Cart { get; set; } = null!;
    public MenuItem MenuItem { get; set; } = null!;
    public ICollection<CartItemOption> SelectedOptions { get; set; } = new List<CartItemOption>();
}
