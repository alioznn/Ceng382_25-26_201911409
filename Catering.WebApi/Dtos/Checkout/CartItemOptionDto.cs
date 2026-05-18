namespace Catering.WebApi.Dtos.Checkout;

public sealed record CartItemOptionDto(
    int Id,
    int MenuItemOptionId,
    string OptionName,
    decimal PriceChange,
    int DisplayOrder,
    bool IsRemovableIngredient);
