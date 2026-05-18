namespace Catering.WebApi.Dtos.Menu;

public sealed record MenuItemOptionGroupDto(
    int Id,
    string Name,
    int DisplayOrder,
    int MinSelections,
    int MaxSelections,
    IReadOnlyList<MenuItemOptionDto> Options);
