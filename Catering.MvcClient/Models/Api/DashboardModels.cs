namespace Catering.MvcClient.Models.Api;

public sealed record AdminDashboardDto(
    int TotalUsers,
    int TotalCaterers,
    int TotalNormalUsers,
    int TotalMenuItems,
    int TotalOrders,
    int CompletedOrders,
    int PendingOrders,
    int TotalLogs,
    IReadOnlyList<SystemLogSummaryDto> LatestSystemLogs);

public sealed record SystemLogSummaryDto(
    int Id,
    int EventType,
    string Message,
    string? Details,
    int? AppUserId,
    DateTime CreatedAtUtc);

public sealed record OrderSummaryDto(
    int OrderId,
    int Status,
    int PaymentStatus,
    decimal Total,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc,
    int ItemCount,
    string? CatererBusinessName,
    string? CustomerDisplayName);

public sealed record UserRatingSummaryDto(
    int Id,
    int TargetType,
    int Stars,
    string? Comment,
    DateTime CreatedAtUtc,
    string? MenuItemTitle,
    string? CatererBusinessName);

public sealed record UserDashboardDto(
    int UserId,
    string FullName,
    int TotalPurchases,
    int CompletedPurchases,
    int PendingPurchases,
    decimal TotalAmountSpentCompleted,
    IReadOnlyList<OrderSummaryDto> LatestOrders,
    IReadOnlyList<UserRatingSummaryDto> LatestRatings);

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
