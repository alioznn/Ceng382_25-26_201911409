namespace Catering.MvcClient.Models.Api;

public sealed record PagedResultDto<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record MenuItemListDto(
    int Id,
    string Title,
    string Description,
    decimal Price,
    string ImageUrl,
    string CatererName,
    double? AverageMenuRating,
    double? AverageCatererRating,
    double? DistanceKm,
    string? DurationText);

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

public sealed record MenuItemOptionGroupDto(
    int Id,
    string Name,
    int DisplayOrder,
    int MinSelections,
    int MaxSelections,
    IReadOnlyList<MenuItemOptionDto> Options);

public sealed record MenuItemOptionDto(
    int Id,
    string Name,
    decimal PriceChange,
    int DisplayOrder,
    bool IsRemovableIngredient);
