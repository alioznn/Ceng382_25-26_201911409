namespace Catering.WebApi.Models;

public class MenuItemOptionGroup
{
    public int Id { get; set; }
    public int MenuItemId { get; set; }
    public string Name { get; set; } = null!;
    public int DisplayOrder { get; set; }
    public int MinSelections { get; set; }
    public int MaxSelections { get; set; }

    public MenuItem MenuItem { get; set; } = null!;
    public ICollection<MenuItemOption> Options { get; set; } = new List<MenuItemOption>();
}
