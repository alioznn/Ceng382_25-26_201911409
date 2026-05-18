namespace Catering.WebApi.Dtos.Checkout;

public sealed record OrderItemOptionDto(
    int MenuItemOptionId,
    string OptionName,
    decimal PriceChange);
