namespace Catering.WebApi.Dtos.Menu;

public sealed record MenuItemOptionDto(
    int Id,
    string Name,
    decimal PriceChange,
    int DisplayOrder,
    bool IsRemovableIngredient);
