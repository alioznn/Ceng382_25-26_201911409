namespace Catering.WebApi.Dtos.Menu;

public sealed record MenuItemDetailDto(
    int Id,
    int CatererProfileId,
    string Title,
    string Description,
    decimal Price,
    string ImageUrl,
    bool IsAvailable,
    string CatererName,
    double? AverageMenuRating,
    double? AverageCatererRatingForRestaurant,
    IReadOnlyList<MenuItemOptionGroupDto> OptionGroups);
