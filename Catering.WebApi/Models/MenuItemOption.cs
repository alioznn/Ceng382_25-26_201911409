namespace Catering.WebApi.Models;

public class MenuItemOption
{
    public int Id { get; set; }
    public int MenuItemOptionGroupId { get; set; }
    public string Name { get; set; } = null!;
    public decimal PriceChange { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsRemovableIngredient { get; set; }

    public MenuItemOptionGroup OptionGroup { get; set; } = null!;
    public ICollection<CartItemOption> CartItemOptions { get; set; } = new List<CartItemOption>();
    public ICollection<OrderItemOption> OrderItemOptions { get; set; } = new List<OrderItemOption>();
}
