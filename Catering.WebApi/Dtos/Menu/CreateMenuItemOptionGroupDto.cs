using System.ComponentModel.DataAnnotations;

namespace Catering.WebApi.Dtos.Menu;

public sealed class CreateMenuItemOptionGroupDto
{
    [Required]
    public string Name { get; set; } = null!;

    public int DisplayOrder { get; set; }

    /// <summary>
    /// Minimum selections for this group (e.g. 1 for a required single-choice group).
    /// </summary>
    public int MinSelections { get; set; }

    /// <summary>
    /// Maximum selections (1 for single-choice, greater than 1 for multi-choice).
    /// </summary>
    public int MaxSelections { get; set; }

    [Required]
    public IList<CreateMenuItemOptionDto> Options { get; set; } = new List<CreateMenuItemOptionDto>();
}
