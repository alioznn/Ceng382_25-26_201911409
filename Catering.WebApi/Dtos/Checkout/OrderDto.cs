using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Dtos.Checkout;

public sealed record OrderDto(
    int Id,
    int AppUserId,
    string CustomerDisplayName,
    int CatererProfileId,
    string CatererBusinessName,
    OrderStatus Status,
    PaymentStatus PaymentStatus,
    decimal Subtotal,
    decimal TaxAmount,
    decimal Total,
    string? PaymentCardLast4,
    string? CheckoutNotes,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc,
    IReadOnlyList<OrderItemDto> Items);
