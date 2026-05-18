namespace Catering.WebApi.Dtos.Checkout;

public sealed record OrderItemDto(
    int OrderItemId,
    int MenuItemId,
    string MenuItemTitle,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    IReadOnlyList<OrderItemOptionDto> SelectedOptions);
