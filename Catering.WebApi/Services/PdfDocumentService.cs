using Catering.WebApi.Data;
using Catering.WebApi.Helpers;
using Catering.WebApi.Models;
using Catering.WebApi.Models.Enums;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Catering.WebApi.Services;

public sealed class PdfDocumentService : IPdfDocumentService
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    static PdfDocumentService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public PdfDocumentService(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task GenerateAndPersistOrderDocumentsAsync(int orderId, CancellationToken ct)
    {
        try
        {
            await GenerateInternalAsync(orderId, ct);
        }
        catch (Exception ex)
        {
            try
            {
                SystemLogAudit.Append(_db, LogEventType.PdfGeneration,
                    $"PDF generation failed for order {orderId}.",
                    ex.ToString(),
                    await GetOrderOwnerUserIdAsync(orderId, ct));
                await _db.SaveChangesAsync(ct);
            }
            catch
            {
                // never block checkout background task
            }
        }
    }

    public async Task RegenerateOrderDocumentsAsync(int orderId, CancellationToken ct) =>
        await GenerateInternalAsync(orderId, ct);

    private async Task<int?> GetOrderOwnerUserIdAsync(int orderId, CancellationToken ct) =>
        await _db.Orders.AsNoTracking()
            .Where(o => o.Id == orderId)
            .Select(o => (int?)o.AppUserId)
            .FirstOrDefaultAsync(ct);

    private async Task<Order> LoadOrderForPdfAsync(int orderId, CancellationToken ct) =>
        await _db.Orders
            .Include(o => o.AppUser)
            .Include(o => o.CatererProfile)
            .Include(o => o.Items)
            .ThenInclude(i => i.MenuItem)
            .Include(o => o.Items)
            .ThenInclude(i => i.SelectedOptions)
            .ThenInclude(so => so.MenuItemOption)
            .ThenInclude(mo => mo.OptionGroup)
            .FirstAsync(o => o.Id == orderId, ct);

    private async Task GenerateInternalAsync(int orderId, CancellationToken ct)
    {
        var order = await LoadOrderForPdfAsync(orderId, ct);

        var orderDir = Path.Combine(_env.ContentRootPath, "GeneratedDocuments", "Orders", orderId.ToString());
        Directory.CreateDirectory(orderDir);

        var receiptFull = Path.Combine(orderDir, $"receipt-{orderId}.pdf");
        var agreementFull = Path.Combine(orderDir, $"agreement-{orderId}.pdf");

        WriteReceiptPdf(order, receiptFull);
        WriteAgreementPdf(order, agreementFull);

        order.ReceiptPdfPath = ToStoredRelativePath(receiptFull);
        order.AgreementPdfPath = ToStoredRelativePath(agreementFull);

        SystemLogAudit.Append(_db, LogEventType.PdfGeneration,
            $"PDF documents written for order {orderId}.",
            $"receipt={order.ReceiptPdfPath}; agreement={order.AgreementPdfPath}",
            order.AppUserId);
        await _db.SaveChangesAsync(ct);
    }

    private string ToStoredRelativePath(string absolutePath)
    {
        var root = Path.GetFullPath(_env.ContentRootPath.TrimEnd(Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar));
        var full = Path.GetFullPath(absolutePath);
        var rel = Path.GetRelativePath(root, full);
        return rel.Replace('\\', '/');
    }

    private static void WriteReceiptPdf(Order order, string filePath)
    {
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.Content().Column(column =>
                {
                    column.Spacing(9);

                    column.Item().Text("Order receipt / form").Bold().FontSize(18);
                    column.Item().Text($"Order #{order.Id}").SemiBold().FontSize(14);
                    column.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                    column.Item().Text($"Customer: {order.AppUser.DisplayName}");
                    column.Item().Text($"Email: {order.AppUser.Email}");
                    column.Item().Text($"Caterer / restaurant: {order.CatererProfile.BusinessName}");
                    column.Item().Text($"Purchase date (UTC): {order.CreatedAtUtc:yyyy-MM-dd HH:mm:ss}");
                    column.Item().Text($"Order status: {order.Status}");
                    column.Item().Text($"Payment status: {order.PaymentStatus}");

                    if (!string.IsNullOrWhiteSpace(order.CheckoutNotes))
                        column.Item().Text($"Notes: {order.CheckoutNotes}");

                    column.Item().PaddingTop(10).Text("Line items").SemiBold().FontSize(12);

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(3);
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            static IContainer CellStyle(IContainer c) =>
                                c.DefaultTextStyle(x => x.SemiBold()).BorderBottom(1)
                                    .BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);

                            header.Cell().Element(CellStyle).Text("Item");
                            header.Cell().Element(CellStyle).AlignRight().Text("Qty");
                            header.Cell().Element(CellStyle).AlignRight().Text("Unit");
                            header.Cell().Element(CellStyle).AlignRight().Text("Line");
                            header.Cell().Element(CellStyle).Text("Customizations");
                        });

                        foreach (var line in order.Items.OrderBy(i => i.Id))
                        {
                            var opts = line.SelectedOptions.OrderBy(o => o.MenuItemOption.DisplayOrder)
                                .Select(o =>
                                    $"{o.MenuItemOption.OptionGroup.Name}: {o.MenuItemOption.Name}" +
                                    (o.MenuItemOption.PriceChange != 0
                                        ? $" ({o.MenuItemOption.PriceChange:+0.##;-0.##;0})"
                                        : ""))
                                .ToList();
                            var optText = opts.Count == 0 ? "—" : string.Join("; ", opts);

                            static IContainer BodyCell(IContainer c) =>
                                c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).PaddingVertical(5);

                            table.Cell().Element(BodyCell).Text(line.MenuItem.Title);
                            table.Cell().Element(BodyCell).AlignRight().Text(line.Quantity.ToString());
                            table.Cell().Element(BodyCell).AlignRight().Text($"{line.UnitPrice:0.##}");
                            table.Cell().Element(BodyCell).AlignRight().Text($"{line.LineTotal:0.##}");
                            table.Cell().Element(BodyCell).Text(optText);
                        }
                    });

                    column.Item().PaddingTop(15).AlignRight().Column(totals =>
                    {
                        totals.Spacing(4);
                        totals.Item().Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("Subtotal:");
                            r.ConstantItem(90).AlignRight().Text($"{order.Subtotal:0.##}");
                        });
                        totals.Item().Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("Tax:");
                            r.ConstantItem(90).AlignRight().Text($"{order.TaxAmount:0.##}");
                        });
                        totals.Item().Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("Total:").SemiBold();
                            r.ConstantItem(90).AlignRight().Text($"{order.Total:0.##}").SemiBold();
                        });
                    });

                    column.Item().PaddingTop(24).Text(
                            "This document was generated electronically for your records.")
                        .FontSize(9).FontColor(Colors.Grey.Medium);
                });
            });
        }).GeneratePdf(filePath);
    }

    private static void WriteAgreementPdf(Order order, string filePath)
    {
        var agreementBody =
            "This Catering Services Agreement (\"Agreement\") is entered into between the customer named below " +
            "and the caterer/restaurant identified below for the order and services described on this document. " +
            "The caterer agrees to prepare and provide the ordered menu items and applicable customizations " +
            "in accordance with its published offerings at the time of purchase. The customer agrees to pay the " +
            "total amount stated, subject to the simulated payment status recorded in the system for this lab project.\n\n" +
            "Cancellation and changes: Parties should coordinate changes promptly through the platform; " +
            "this academic deployment does not constitute legal advice.\n\n" +
            "Limitation: To the maximum extent permitted by applicable law, neither party shall be liable for " +
            "indirect or consequential damages arising from order fulfillment in this demonstration environment.";

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.Content().Column(column =>
                {
                    column.Spacing(10);

                    column.Item().Text("Catering services agreement").Bold().FontSize(18);
                    column.Item().Text($"Order #{order.Id}").SemiBold().FontSize(14);
                    column.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                    column.Item().Text("Customer").SemiBold().FontSize(12);
                    column.Item().Text($"{order.AppUser.DisplayName} ({order.AppUser.Email})");

                    column.Item().PaddingTop(8).Text("Caterer").SemiBold().FontSize(12);
                    column.Item().Text(order.CatererProfile.BusinessName);
                    column.Item().Text($"Address: {order.CatererProfile.AddressLine}, {order.CatererProfile.City}");
                    if (!string.IsNullOrWhiteSpace(order.CatererProfile.Phone))
                        column.Item().Text($"Phone: {order.CatererProfile.Phone}");

                    column.Item().PaddingTop(8).Text("Ordered services / items").SemiBold().FontSize(12);
                    foreach (var line in order.Items.OrderBy(i => i.Id))
                    {
                        var opts = line.SelectedOptions.OrderBy(o => o.MenuItemOption.DisplayOrder)
                            .Select(o => $"{o.MenuItemOption.OptionGroup.Name}: {o.MenuItemOption.Name}");
                        var optSuffix = opts.Any() ? $" — [{string.Join("; ", opts)}]" : "";
                        column.Item().Text($"• {line.MenuItem.Title} × {line.Quantity}{optSuffix} — line total {line.LineTotal:0.##}");
                    }

                    column.Item().PaddingTop(8).Row(r =>
                    {
                        r.RelativeItem().Text("Total price:").SemiBold();
                        r.ConstantItem(100).AlignRight().Text($"{order.Total:0.##}").SemiBold();
                    });
                    column.Item().Text($"Payment status: {order.PaymentStatus}");

                    column.Item().PaddingTop(12).Text("Agreement").SemiBold().FontSize(12);
                    column.Item().Text(agreementBody).FontSize(10).LineHeight(1.35f);

                    column.Item().PaddingTop(12).Text($"Generated (UTC): {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}")
                        .FontSize(9).FontColor(Colors.Grey.Medium);

                    column.Item().PaddingTop(28).Column(sig =>
                    {
                        sig.Spacing(20);
                        sig.Item().Text("Signatures (placeholders)").SemiBold().FontSize(11);
                        sig.Item().Text(
                            "Customer signature: ________________________________________________    Date: ______________");
                        sig.Item().Text(
                            "Caterer / authorized representative: ______________________________    Date: ______________");
                    });
                });
            });
        }).GeneratePdf(filePath);
    }
}
