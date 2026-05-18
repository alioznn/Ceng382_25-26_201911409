namespace Catering.WebApi.Models;

public class OrderItemOption
{
    public int Id { get; set; }
    public int OrderItemId { get; set; }
    public int MenuItemOptionId { get; set; }

    public OrderItem OrderItem { get; set; } = null!;
    public MenuItemOption MenuItemOption { get; set; } = null!;
}
