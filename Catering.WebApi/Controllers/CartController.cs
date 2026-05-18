using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Catering.WebApi.Data;
using Catering.WebApi.Dtos.Checkout;
using Catering.WebApi.Helpers;
using Catering.WebApi.Models;
using Catering.WebApi.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Catering.WebApi.Controllers;

[Authorize(Roles = nameof(UserRole.User))]
[ApiController]
[Route("api/cart")]
public class CartController : ControllerBase
{
    private readonly AppDbContext _db;

    public CartController(AppDbContext db)
    {
        _db = db;
    }

    private int? TryGetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(raw, out var id) ? id : null;
    }

    [HttpGet]
    public async Task<ActionResult<CartDto>> GetCart(CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return Unauthorized();

        var cart = await GetOrCreateCartAsync(uid.Value, ct);
        return Ok(await MapCartAsync(cart.Id, ct));
    }

    [HttpPost("items")]
    public async Task<ActionResult<CartDto>> AddItem([FromBody] AddToCartRequestDto dto, CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return Unauthorized();

        if (dto.Quantity <= 0)
            return BadRequest(new { message = "Quantity must be greater than 0." });

        var menuItem = await _db.MenuItems
            .AsNoTracking()
            .Include(m => m.OptionGroups)
            .ThenInclude(g => g.Options)
            .FirstOrDefaultAsync(m => m.Id == dto.MenuItemId, ct);

        if (menuItem is null)
            return NotFound(new { message = "Menu item not found." });

        var (ok, err, unitPrice) = MenuItemOptionSelectionValidator.ValidateAndPrice(menuItem,
            dto.SelectedMenuItemOptionIds.ToList());

        if (!ok)
            return BadRequest(new { message = err });

        var cart = await GetOrCreateCartTrackedAsync(uid.Value, ct);
        cart.UpdatedAtUtc = DateTime.UtcNow;

        var cartItem = new CartItem
        {
            CartId = cart.Id,
            MenuItemId = menuItem.Id,
            Quantity = dto.Quantity,
            UnitPriceSnapshot = unitPrice
        };

        foreach (var optionId in dto.SelectedMenuItemOptionIds.Distinct())
            cartItem.SelectedOptions.Add(new CartItemOption { MenuItemOptionId = optionId });

        cart.Items.Add(cartItem);

        await _db.SaveChangesAsync(ct);
        SystemLogAudit.Append(_db, LogEventType.CartItemAdded,
            $"Cart item added (id={cartItem.Id}).",
            $"cartId={cart.Id},menuItemId={dto.MenuItemId},qty={dto.Quantity}", uid.Value);
        await _db.SaveChangesAsync(ct);

        return Ok(await MapCartAsync(cart.Id, ct));
    }

    [HttpPut("items/{cartItemId:int}")]
    public async Task<ActionResult<CartDto>> UpdateItem(
        int cartItemId,
        [FromBody] UpdateCartItemRequestDto dto,
        CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return Unauthorized();

        if (dto.Quantity <= 0)
            return BadRequest(new { message = "Quantity must be greater than 0." });

        var cartItem = await _db.CartItems
            .Include(ci => ci.Cart)
            .Include(ci => ci.SelectedOptions)
            .FirstOrDefaultAsync(ci => ci.Id == cartItemId, ct);

        if (cartItem is null || cartItem.Cart.AppUserId != uid.Value)
            return NotFound();

        var menuItem = await _db.MenuItems
            .Include(m => m.OptionGroups)
            .ThenInclude(g => g.Options)
            .FirstAsync(m => m.Id == cartItem.MenuItemId, ct);

        if (!menuItem.IsAvailable)
            return BadRequest(new { message = "Menu item is not available anymore." });

        var (ok, err, unitPrice) = MenuItemOptionSelectionValidator.ValidateAndPrice(menuItem,
            dto.SelectedMenuItemOptionIds.ToList());

        if (!ok)
            return BadRequest(new { message = err });

        cartItem.Quantity = dto.Quantity;
        cartItem.UnitPriceSnapshot = unitPrice;

        foreach (var o in cartItem.SelectedOptions.ToList())
            _db.CartItemOptions.Remove(o);

        cartItem.SelectedOptions.Clear();

        foreach (var optionId in dto.SelectedMenuItemOptionIds.Distinct())
            cartItem.SelectedOptions.Add(new CartItemOption { MenuItemOptionId = optionId });

        cartItem.Cart.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        SystemLogAudit.Append(_db, LogEventType.CartItemUpdated, $"Cart item updated (id={cartItemId}).", null,
            uid.Value);
        await _db.SaveChangesAsync(ct);

        return Ok(await MapCartAsync(cartItem.CartId, ct));
    }

    [HttpDelete("items/{cartItemId:int}")]
    public async Task<ActionResult<CartDto>> DeleteItem(int cartItemId, CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return Unauthorized();

        var cartItem = await _db.CartItems
            .Include(ci => ci.Cart)
            .FirstOrDefaultAsync(ci => ci.Id == cartItemId, ct);

        if (cartItem is null || cartItem.Cart.AppUserId != uid.Value)
            return NotFound();

        var cartId = cartItem.CartId;
        _db.CartItems.Remove(cartItem);
        cartItem.Cart.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        SystemLogAudit.Append(_db, LogEventType.CartItemRemoved, $"Cart item removed (id={cartItemId}).", null,
            uid.Value);
        await _db.SaveChangesAsync(ct);

        return Ok(await MapCartAsync(cartId, ct));
    }

    [HttpDelete("clear")]
    public async Task<ActionResult<CartDto>> ClearCart(CancellationToken ct)
    {
        var uid = TryGetUserId();
        if (uid is null)
            return Unauthorized();

        var cart = await _db.Carts
            .Include(c => c.Items)
            .ThenInclude(ci => ci.SelectedOptions)
            .FirstOrDefaultAsync(c => c.AppUserId == uid.Value, ct);

        if (cart is null)
        {
            var created = await GetOrCreateCartTrackedAsync(uid.Value, ct);
            return Ok(await MapCartAsync(created.Id, ct));
        }

        foreach (var item in cart.Items.ToList())
        {
            foreach (var o in item.SelectedOptions.ToList())
                _db.CartItemOptions.Remove(o);
            item.SelectedOptions.Clear();
            _db.CartItems.Remove(item);
        }

        cart.Items.Clear();
        cart.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        SystemLogAudit.Append(_db, LogEventType.CartCleared, "Cart cleared by user.", null, uid.Value);
        await _db.SaveChangesAsync(ct);

        return Ok(await MapCartAsync(cart.Id, ct));
    }

    private async Task<Cart> GetOrCreateCartTrackedAsync(int userId, CancellationToken ct)
    {
        var cart = await _db.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.AppUserId == userId, ct);

        if (cart is not null)
            return cart;

        cart = new Cart
        {
            AppUserId = userId,
            UpdatedAtUtc = DateTime.UtcNow,
            Items = new List<CartItem>()
        };
        _db.Carts.Add(cart);
        await _db.SaveChangesAsync(ct);
        return cart;
    }

    private async Task<Cart> GetOrCreateCartAsync(int userId, CancellationToken ct)
    {
        var cart = await _db.Carts.AsNoTracking()
            .FirstOrDefaultAsync(c => c.AppUserId == userId, ct);

        if (cart is not null)
            return cart;

        var tracked = await GetOrCreateCartTrackedAsync(userId, ct);
        return tracked;
    }

    private async Task<CartDto> MapCartAsync(int cartId, CancellationToken ct)
    {
        var cart = await _db.Carts.AsNoTracking()
            .Include(c => c.Items)
            .ThenInclude(i => i.MenuItem)
            .Include(c => c.Items)
            .ThenInclude(i => i.SelectedOptions)
            .ThenInclude(o => o.MenuItemOption)
            .FirstAsync(c => c.Id == cartId, ct);

        decimal subtotal = 0;

        var itemDtos = new List<CartItemDto>();

        foreach (var i in cart.Items.OrderByDescending(x => x.Id))
        {
            var line = i.UnitPriceSnapshot * i.Quantity;
            subtotal += line;

            itemDtos.Add(new CartItemDto(
                i.Id,
                i.MenuItemId,
                i.MenuItem.Title,
                i.Quantity,
                i.UnitPriceSnapshot,
                line,
                i.SelectedOptions
                    .OrderBy(o => o.MenuItemOption.DisplayOrder)
                    .Select(o => new CartItemOptionDto(
                        o.Id,
                        o.MenuItemOptionId,
                        o.MenuItemOption.Name,
                        o.MenuItemOption.PriceChange,
                        o.MenuItemOption.DisplayOrder,
                        o.MenuItemOption.IsRemovableIngredient))
                    .ToList()));
        }

        var tax = 0m;
        var total = subtotal + tax;
        return new CartDto(cart.Id, subtotal, tax, total, cart.UpdatedAtUtc, itemDtos);
    }
}
