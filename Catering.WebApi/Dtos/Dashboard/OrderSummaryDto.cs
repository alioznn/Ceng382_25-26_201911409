using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Dtos.Dashboard;

public sealed record OrderSummaryDto(
    int OrderId,
    OrderStatus Status,
    PaymentStatus PaymentStatus,
    decimal Total,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc,
    int ItemCount,
    string? CatererBusinessName,
    string? CustomerDisplayName);
