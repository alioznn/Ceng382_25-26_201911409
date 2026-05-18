namespace Catering.WebApi.Dtos.Dashboard;

public sealed record CatererDashboardDto(
    int CatererProfileId,
    string RestaurantName,
    int TotalMenuItems,
    int TotalReceivedOrders,
    int CompletedOrders,
    int PendingOrders,
    double? AverageCatererRating,
    double? AverageMenuItemRating,
    decimal SimulatedRevenueFromCompletedOrders,
    IReadOnlyList<OrderSummaryDto> LatestOrders);
