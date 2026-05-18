namespace Catering.WebApi.Dtos.Checkout;

public sealed record CartItemDto(
    int CartItemId,
    int MenuItemId,
    string MenuItemTitle,
    int Quantity,
    decimal UnitPriceSnapshot,
    decimal LineSubtotal,
    IReadOnlyList<CartItemOptionDto> SelectedOptions);
