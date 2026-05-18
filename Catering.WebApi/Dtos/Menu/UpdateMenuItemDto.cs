using System.ComponentModel.DataAnnotations;

namespace Catering.WebApi.Dtos.Menu;

public sealed class UpdateMenuItemDto
{
    [Required]
    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public string? ImageUrl { get; set; }

    public bool IsAvailable { get; set; } = true;

    [Required]
    public IList<CreateMenuItemOptionGroupDto> OptionGroups { get; set; } = new List<CreateMenuItemOptionGroupDto>();
}
