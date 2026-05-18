namespace Catering.WebApi.Dtos.Checkout;

public sealed record CartDto(
    int CartId,
    decimal Subtotal,
    decimal TaxAmount,
    decimal Total,
    DateTime UpdatedAtUtc,
    IReadOnlyList<CartItemDto> Items);
