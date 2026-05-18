namespace Catering.WebApi.Dtos.Dashboard;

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
