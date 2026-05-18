using System.ComponentModel.DataAnnotations;

namespace Catering.WebApi.Dtos.Checkout;

public sealed class AddToCartRequestDto
{
    [Required]
    public int MenuItemId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Required]
    public IList<int> SelectedMenuItemOptionIds { get; set; } = new List<int>();
}
