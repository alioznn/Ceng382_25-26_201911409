namespace Catering.WebApi.Dtos.Dashboard;

public sealed record UserDashboardDto(
    int UserId,
    string FullName,
    int TotalPurchases,
    int CompletedPurchases,
    int PendingPurchases,
    decimal TotalAmountSpentCompleted,
    IReadOnlyList<OrderSummaryDto> LatestOrders,
    IReadOnlyList<UserRatingSummaryDto> LatestRatings);
