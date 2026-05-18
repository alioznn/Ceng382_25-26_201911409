using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Models;

public class Order
{
    public int Id { get; set; }
    public int AppUserId { get; set; }
    public int CatererProfileId { get; set; }
    public OrderStatus Status { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public string? PaymentCardLast4 { get; set; }

    /// <summary>
    /// Snapshot of optional checkout remarks (delivery notes, etc.).
    /// </summary>
    public string? CheckoutNotes { get; set; }

    /// <summary>Relative path from WebApi content root to the generated receipt PDF.</summary>
    public string? ReceiptPdfPath { get; set; }

    /// <summary>Relative path from WebApi content root to the generated agreement PDF.</summary>
    public string? AgreementPdfPath { get; set; }

    public AppUser AppUser { get; set; } = null!;
    public CatererProfile CatererProfile { get; set; } = null!;
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
