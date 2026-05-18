using Catering.MvcClient.Models.Api;

namespace Catering.MvcClient.Models.ViewModels;

public sealed class MenuIndexViewModel
{
    public string? Search { get; set; }
    public int? CatererId { get; set; }
    public double? UserLatitude { get; set; }
    public double? UserLongitude { get; set; }
    public double? MaxDistanceKm { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
    public PagedResultDto<MenuItemListDto>? Result { get; set; }
}
