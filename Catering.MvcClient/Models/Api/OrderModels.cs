using Catering.MvcClient.Models.Enums;

namespace Catering.MvcClient.Models.Api;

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

public sealed record OrderItemDto(
    int Id,
    int MenuItemId,
    string MenuItemTitle,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    IReadOnlyList<OrderItemOptionDto> SelectedOptions);

public sealed record OrderItemOptionDto(
    int MenuItemOptionId,
    string Name,
    decimal PriceChange);

public sealed class UpdateOrderStatusRequestDto
{
    public OrderStatus Status { get; set; }
}
