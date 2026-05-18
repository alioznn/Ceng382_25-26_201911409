using System.ComponentModel.DataAnnotations;

namespace Catering.WebApi.Dtos.Menu;

public sealed class CreateMenuItemOptionDto
{
    [Required]
    public string Name { get; set; } = null!;

    public decimal PriceChange { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsRemovableIngredient { get; set; }
}
