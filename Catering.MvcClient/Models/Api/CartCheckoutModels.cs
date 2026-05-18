using System.ComponentModel.DataAnnotations;

namespace Catering.MvcClient.Models.Api;

public sealed record CartDto(
    int CartId,
    decimal Subtotal,
    decimal TaxAmount,
    decimal Total,
    DateTime UpdatedAtUtc,
    IReadOnlyList<CartItemDto> Items);

public sealed record CartItemDto(
    int Id,
    int MenuItemId,
    string MenuItemTitle,
    int Quantity,
    decimal UnitPriceSnapshot,
    decimal LineTotal,
    IReadOnlyList<CartItemOptionDto> SelectedOptions);

public sealed record CartItemOptionDto(
    int Id,
    int MenuItemOptionId,
    string Name,
    decimal PriceChange,
    int DisplayOrder,
    bool IsRemovableIngredient);

public sealed class AddToCartRequestDto
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; } = 1;
    public List<int> SelectedMenuItemOptionIds { get; set; } = [];
}

public sealed class UpdateCartItemRequestDto
{
    public int Quantity { get; set; }
    public List<int> SelectedMenuItemOptionIds { get; set; } = [];
}

public sealed class PaymentSimulationRequestDto
{
    public string CardHolderName { get; set; } = "";
    public string CardNumber { get; set; } = "";
    public int ExpiryMonth { get; set; }
    public int ExpiryYear { get; set; }
    public string Cvv { get; set; } = "";
}

public sealed class CheckoutRequestDto
{
    public decimal TaxAmount { get; set; }

    [MaxLength(2000)]
    public string? CheckoutNotes { get; set; }

    public PaymentSimulationRequestDto Payment { get; set; } = new();
}
