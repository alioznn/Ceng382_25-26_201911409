using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Dtos.Dashboard;

public sealed record SystemLogSummaryDto(
    int Id,
    LogEventType EventType,
    string Message,
    string? Details,
    int? AppUserId,
    DateTime CreatedAtUtc);
