using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Catering.WebApi.Data;
using Catering.WebApi.Dtos.Checkout;
using Catering.WebApi.Dtos.Menu;
using Catering.WebApi.Helpers;
using Catering.WebApi.Models;
using Catering.WebApi.Models.Enums;
using Catering.WebApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Catering.WebApi.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private const int MaxPageSize = 100;
    private readonly AppDbContext _db;
    private readonly IPaymentSimulationService _paymentSimulator;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IWebHostEnvironment _env;
    private readonly IPdfDocumentService _pdfDocuments;

    public OrdersController(
        AppDbContext db,
        IPaymentSimulationService paymentSimulator,
        IServiceScopeFactory scopeFactory,
        IWebHostEnvironment env,
        IPdfDocumentService pdfDocuments)
    {
        _db = db;
        _paymentSimulator = paymentSimulator;
        _scopeFactory = scopeFactory;
        _env = env;
        _pdfDocuments = pdfDocuments;
    }

    private int? TryGetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(raw, out var id) ? id : null;
    }

    private async Task<int?> GetCatererProfileIdAsync(CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return null;

        return await _db.CatererProfiles.AsNoTracking()
            .Where(p => p.AppUserId == uid.Value)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync(ct);
    }

    [Authorize(Roles = nameof(UserRole.User))]
    [HttpGet("my")]
    public async Task<ActionResult<PagedResultDto<OrderDto>>> MyOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return Unauthorized();

        if (page < 1)
            page = 1;
        pageSize = Math.Clamp(pageSize < 1 ? 10 : pageSize, 1, MaxPageSize);

        var query = _db.Orders.AsNoTracking().Where(o => o.AppUserId == uid.Value);
        var total = await query.CountAsync(ct);

        var ids = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => o.Id)
            .ToListAsync(ct);

        var items = new List<OrderDto>();
        foreach (var id in ids)
            items.Add(await MapOrderAsync(id, ct));

        return Ok(new PagedResultDto<OrderDto>(items, total, page, pageSize));
    }

    [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.Caterer)},{nameof(UserRole.User)}")]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetOrder(int id, CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return Unauthorized();

        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null)
            return NotFound();

        if (User.IsInRole(nameof(UserRole.Admin)))
            return Ok(await MapOrderAsync(id, ct));

        if (order.AppUserId == uid.Value && User.IsInRole(nameof(UserRole.User)))
            return Ok(await MapOrderAsync(id, ct));

        var catererProfileId = await GetCatererProfileIdAsync(ct);
        if (User.IsInRole(nameof(UserRole.Caterer))
            && catererProfileId is not null
            && order.CatererProfileId == catererProfileId.Value)
            return Ok(await MapOrderAsync(id, ct));

        return NotFound();
    }

    [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.Caterer)},{nameof(UserRole.User)}")]
    [HttpGet("{id:int}/receipt")]
    public async Task<IActionResult> DownloadReceipt(int id, CancellationToken ct)
    {
        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null)
            return NotFound();

        var denied = await TryGetOrderAccessDeniedAsync(order, ct);
        if (denied is not null)
            return denied;

        if (string.IsNullOrWhiteSpace(order.ReceiptPdfPath))
            return NotFound(new { message = "Receipt PDF is not available." });

        var fullPath = ResolveStoredPdfPath(order.ReceiptPdfPath);
        if (fullPath is null || !System.IO.File.Exists(fullPath))
            return NotFound(new { message = "Receipt PDF file is missing on disk." });

        return PhysicalFile(fullPath, "application/pdf", $"receipt-{id}.pdf");
    }

    [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.Caterer)},{nameof(UserRole.User)}")]
    [HttpGet("{id:int}/agreement")]
    public async Task<IActionResult> DownloadAgreement(int id, CancellationToken ct)
    {
        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null)
            return NotFound();

        var denied = await TryGetOrderAccessDeniedAsync(order, ct);
        if (denied is not null)
            return denied;

        if (string.IsNullOrWhiteSpace(order.AgreementPdfPath))
            return NotFound(new { message = "Agreement PDF is not available." });

        var fullPath = ResolveStoredPdfPath(order.AgreementPdfPath);
        if (fullPath is null || !System.IO.File.Exists(fullPath))
            return NotFound(new { message = "Agreement PDF file is missing on disk." });

        return PhysicalFile(fullPath, "application/pdf", $"agreement-{id}.pdf");
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("{id:int}/regenerate-documents")]
    public async Task<IActionResult> RegenerateOrderDocuments(int id, CancellationToken ct)
    {
        var exists = await _db.Orders.AsNoTracking().AnyAsync(o => o.Id == id, ct);
        if (!exists)
            return NotFound();

        try
        {
            await _pdfDocuments.RegenerateOrderDocumentsAsync(id, ct);
            return Ok(new { message = "PDF documents regenerated." });
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, title: "PDF regeneration failed");
        }
    }

    [Authorize(Roles = nameof(UserRole.Caterer))]
    [HttpGet("caterer")]
    public async Task<ActionResult<PagedResultDto<OrderDto>>> CatererOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var profileId = await GetCatererProfileIdAsync(ct);
        if (profileId is null)
            return Forbid();

        if (page < 1)
            page = 1;
        pageSize = Math.Clamp(pageSize < 1 ? 10 : pageSize, 1, MaxPageSize);

        var query = _db.Orders.AsNoTracking().Where(o => o.CatererProfileId == profileId.Value);
        var total = await query.CountAsync(ct);
        var ids = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => o.Id)
            .ToListAsync(ct);

        var items = new List<OrderDto>();
        foreach (var id in ids)
            items.Add(await MapOrderAsync(id, ct));

        return Ok(new PagedResultDto<OrderDto>(items, total, page, pageSize));
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpGet("admin")]
    public async Task<ActionResult<PagedResultDto<OrderDto>>> AdminOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        if (page < 1)
            page = 1;
        pageSize = Math.Clamp(pageSize < 1 ? 10 : pageSize, 1, MaxPageSize);

        var query = _db.Orders.AsNoTracking();
        var total = await query.CountAsync(ct);
        var ids = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => o.Id)
            .ToListAsync(ct);

        var items = new List<OrderDto>();
        foreach (var id in ids)
            items.Add(await MapOrderAsync(id, ct));

        return Ok(new PagedResultDto<OrderDto>(items, total, page, pageSize));
    }

    [Authorize(Roles = nameof(UserRole.User))]
    [HttpPost("checkout")]
    public async Task<ActionResult<OrderDto>> Checkout([FromBody] CheckoutRequestDto dto, CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return Unauthorized();

        if (dto.TaxAmount < 0)
            return BadRequest(new { message = "Tax amount cannot be negative." });

        var paymentOutcome = _paymentSimulator.Simulate(dto.Payment);
        var safePaymentDetails =
            $"last4={(paymentOutcome.CardLastFour ?? "?")};holder={dto.Payment.CardHolderName.Trim()};provider=SIM";

        if (!paymentOutcome.Success)
        {
            SystemLogAudit.Append(_db, LogEventType.CheckoutFailed,
                $"Checkout payment simulation failed for user {uid}.",
                $"{paymentOutcome.Message} | {safePaymentDetails}",
                uid.Value);
            await _db.SaveChangesAsync(ct);
            return BadRequest(new { message = paymentOutcome.Message });
        }

        var cart = await _db.Carts
            .Include(c => c.Items)
            .ThenInclude(i => i.SelectedOptions)
            .Include(c => c.Items)
            .ThenInclude(i => i.MenuItem)
            .FirstOrDefaultAsync(c => c.AppUserId == uid.Value, ct);

        if (cart is null || cart.Items.Count == 0)
        {
            SystemLogAudit.Append(_db, LogEventType.CheckoutFailed,
                "Checkout blocked: cart is empty.", null, uid.Value);
            await _db.SaveChangesAsync(ct);
            return BadRequest(new { message = "Cannot checkout an empty cart." });
        }

        var catererIds = cart.Items
            .Select(i => i.MenuItem.CatererProfileId)
            .Distinct()
            .ToList();

        if (catererIds.Count != 1)
        {
            SystemLogAudit.Append(_db, LogEventType.CheckoutFailed,
                "Checkout blocked: cart mixes multiple caterers.",
                $"catererIds={string.Join(",", catererIds)}",
                uid.Value);
            await _db.SaveChangesAsync(ct);
            return BadRequest(new
            {
                message = "Checkout requires all cart items from a single caterer.",
                catererIds
            });
        }

        decimal subtotal = cart.Items.Sum(i => i.UnitPriceSnapshot * i.Quantity);
        var tax = dto.TaxAmount;
        var total = subtotal + tax;
        var catererProfileId = catererIds[0];

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var order = new Order
        {
            AppUserId = uid.Value,
            CatererProfileId = catererProfileId,
            Status = OrderStatus.Paid,
            PaymentStatus = PaymentStatus.SimulatedSuccess,
            Subtotal = subtotal,
            TaxAmount = tax,
            Total = total,
            CreatedAtUtc = DateTime.UtcNow,
            PaymentCardLast4 = paymentOutcome.CardLastFour,
            CheckoutNotes = string.IsNullOrWhiteSpace(dto.CheckoutNotes) ? null : dto.CheckoutNotes.Trim(),
            CompletedAtUtc = null
        };

        foreach (var ci in cart.Items.OrderBy(i => i.Id))
        {
            var lineTotal = ci.UnitPriceSnapshot * ci.Quantity;
            var line = new OrderItem
            {
                MenuItemId = ci.MenuItemId,
                Quantity = ci.Quantity,
                UnitPrice = ci.UnitPriceSnapshot,
                LineTotal = lineTotal
            };

            foreach (var sel in ci.SelectedOptions)
            {
                line.SelectedOptions.Add(new OrderItemOption
                {
                    MenuItemOptionId = sel.MenuItemOptionId
                });
            }

            order.Items.Add(line);
        }

        _db.Orders.Add(order);

        foreach (var ci in cart.Items.ToList())
        {
            foreach (var o in ci.SelectedOptions.ToList())
                _db.CartItemOptions.Remove(o);
            ci.SelectedOptions.Clear();
            _db.CartItems.Remove(ci);
        }

        cart.Items.Clear();
        cart.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        SystemLogAudit.Append(_db, LogEventType.CheckoutSucceeded,
            $"Checkout succeeded (order id={order.Id}).",
            safePaymentDetails,
            uid.Value);
        SystemLogAudit.Append(_db, LogEventType.Payment,
            $"Simulated payment recorded for order {order.Id}.", safePaymentDetails, uid.Value);
        SystemLogAudit.Append(_db, LogEventType.OrderCreatedFromCheckout,
            $"Order {order.Id} created from checkout.",
            $"catererProfileId={catererProfileId},total={total}",
            uid.Value);
        await _db.SaveChangesAsync(ct);

        await tx.CommitAsync(ct);

        QueuePostCheckoutFollowUp(order.Id);

        return Ok(await MapOrderAsync(order.Id, ct));
    }

    /// <summary>
    /// Generates PDFs then sends emails off-thread; failures are logged and never fail checkout.
    /// </summary>
    private void QueuePostCheckoutFollowUp(int orderId)
    {
        var factory = _scopeFactory;
        _ = Task.Run(async () =>
        {
            try
            {
                await using (var scopePdf = factory.CreateAsyncScope())
                {
                    await scopePdf.ServiceProvider.GetRequiredService<IPdfDocumentService>()
                        .GenerateAndPersistOrderDocumentsAsync(orderId, CancellationToken.None);
                }

                await using var scopeEmail = factory.CreateAsyncScope();
                await scopeEmail.ServiceProvider.GetRequiredService<IEmailService>()
                    .SendCheckoutOrderNotificationsAsync(orderId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                try
                {
                    await using var scope = factory.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    SystemLogAudit.Append(db, LogEventType.Email,
                        "Post-checkout follow-up task (PDF/email) crashed before completion.",
                        ex.ToString(),
                        null);
                    await db.SaveChangesAsync(CancellationToken.None);
                }
                catch
                {
                    // swallowed — never interfere with checkout
                }
            }
        }, CancellationToken.None);
    }

    [Authorize(Roles = nameof(UserRole.Caterer))]
    [HttpPut("caterer/{id:int}/status")]
    public async Task<ActionResult<OrderDto>> UpdateCatererOrderStatus(
        int id,
        [FromBody] UpdateOrderStatusRequestDto dto,
        CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return Unauthorized();

        var profileId = await GetCatererProfileIdAsync(ct);
        if (profileId is null)
            return Forbid();

        var allowed = new HashSet<OrderStatus>
        {
            OrderStatus.Confirmed,
            OrderStatus.Preparing,
            OrderStatus.Completed,
            OrderStatus.Cancelled
        };

        if (!allowed.Contains(dto.Status))
            return BadRequest(new { message = "Status is not allowed for caterer updates.", dto.Status });

        var order = await _db.Orders
            .FirstOrDefaultAsync(o => o.Id == id && o.CatererProfileId == profileId.Value, ct);

        if (order is null)
            return NotFound();

        if (order.Status == OrderStatus.Cancelled || order.Status == OrderStatus.Completed)
            return Conflict(new { message = "Cannot change status after the order has completed or cancelled." });

        order.Status = dto.Status;
        if (dto.Status == OrderStatus.Completed)
            order.CompletedAtUtc = DateTime.UtcNow;
        else if (dto.Status == OrderStatus.Cancelled)
            order.CompletedAtUtc = null;

        await _db.SaveChangesAsync(ct);

        SystemLogAudit.Append(_db, LogEventType.OrderStatusUpdatedByCaterer,
            $"Order {id} status → {dto.Status} by caterer profile {profileId}.",
            null,
            uid.Value);
        await _db.SaveChangesAsync(ct);

        return Ok(await MapOrderAsync(order.Id, ct));
    }

    /// <returns><see langword="null"/> when access is allowed; otherwise Unauthorized / NotFound.</returns>
    private async Task<IActionResult?> TryGetOrderAccessDeniedAsync(Order order, CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return Unauthorized();

        if (User.IsInRole(nameof(UserRole.Admin)))
            return null;

        if (order.AppUserId == uid.Value && User.IsInRole(nameof(UserRole.User)))
            return null;

        var catererProfileId = await GetCatererProfileIdAsync(ct);
        if (User.IsInRole(nameof(UserRole.Caterer))
            && catererProfileId is not null
            && order.CatererProfileId == catererProfileId.Value)
            return null;

        return NotFound();
    }

    private string? ResolveStoredPdfPath(string storedRelativePath)
    {
        var combined = Path.Combine(_env.ContentRootPath,
            storedRelativePath.Replace('/', Path.DirectorySeparatorChar));
        var fullPath = Path.GetFullPath(combined);
        var root = Path.GetFullPath(_env.ContentRootPath);
        if (!fullPath.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase)
            && !string.Equals(fullPath, root, StringComparison.OrdinalIgnoreCase))
            return null;
        return fullPath;
    }

    private async Task<OrderDto> MapOrderAsync(int orderId, CancellationToken ct)
    {
        var o = await _db.Orders
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Include(x => x.CatererProfile)
            .Include(x => x.Items)
            .ThenInclude(i => i.MenuItem)
            .Include(x => x.Items)
            .ThenInclude(i => i.SelectedOptions)
            .ThenInclude(s => s.MenuItemOption)
            .FirstAsync(x => x.Id == orderId, ct);

        var itemDtos = o.Items.OrderBy(i => i.Id).Select(i => new OrderItemDto(
                i.Id,
                i.MenuItemId,
                i.MenuItem.Title,
                i.Quantity,
                i.UnitPrice,
                i.LineTotal,
                i.SelectedOptions
                    .OrderBy(so => so.MenuItemOption.DisplayOrder)
                    .Select(so => new OrderItemOptionDto(
                        so.MenuItemOptionId,
                        so.MenuItemOption.Name,
                        so.MenuItemOption.PriceChange))
                    .ToList()))
            .ToList();

        return new OrderDto(
            o.Id,
            o.AppUserId,
            o.AppUser.DisplayName,
            o.CatererProfileId,
            o.CatererProfile.BusinessName,
            o.Status,
            o.PaymentStatus,
            o.Subtotal,
            o.TaxAmount,
            o.Total,
            o.PaymentCardLast4,
            o.CheckoutNotes,
            o.CreatedAtUtc,
            o.CompletedAtUtc,
            itemDtos);
    }
}
