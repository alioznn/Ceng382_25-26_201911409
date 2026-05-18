using System.Net.Http.Json;
using System.Text.Json;
using Catering.MvcClient.Models.Api;
using Catering.MvcClient.Models.Enums;
using Microsoft.AspNetCore.WebUtilities;

namespace Catering.MvcClient.Services;

public sealed class CateringApiClient : ICateringApiClient
{
    private readonly HttpClient _http;

    public CateringApiClient(HttpClient http)
    {
        _http = http;
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage resp)
    {
        var text = (await resp.Content.ReadAsStringAsync().ConfigureAwait(false)).Trim();
        if (string.IsNullOrEmpty(text))
            return resp.ReasonPhrase ?? $"HTTP {(int)resp.StatusCode}";

        if (text.StartsWith('{') || text.StartsWith('['))
        {
            try
            {
                using var doc = JsonDocument.Parse(text);
                var root = doc.RootElement;
                if (root.TryGetProperty("message", out var m))
                    return m.GetString() ?? text;
                if (root.TryGetProperty("detail", out var d))
                    return d.GetString() ?? text;
                if (root.TryGetProperty("title", out var t))
                    return t.GetString() ?? text;
            }
            catch
            {
                // fall through
            }
        }

        return text.Length > 400 ? text[..400] + "…" : text;
    }

    public async Task<ApiResult<LoginResponseDto>> LoginAsync(LoginRequestDto dto, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync("api/auth/login", dto, ApiJson.Options, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
            return ApiResult<LoginResponseDto>.Fail(await ReadErrorAsync(resp).ConfigureAwait(false), (int)resp.StatusCode);

        var data = await resp.Content.ReadFromJsonAsync<LoginResponseDto>(ApiJson.Options, ct).ConfigureAwait(false);
        return data is null
            ? ApiResult<LoginResponseDto>.Fail("Invalid login response.", (int)resp.StatusCode)
            : ApiResult<LoginResponseDto>.Success(data, (int)resp.StatusCode);
    }

    public async Task<ApiResult<LoginResponseDto>> RegisterAsync(RegisterRequestDto dto, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync("api/auth/register", dto, ApiJson.Options, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
            return ApiResult<LoginResponseDto>.Fail(await ReadErrorAsync(resp).ConfigureAwait(false), (int)resp.StatusCode);

        var data = await resp.Content.ReadFromJsonAsync<LoginResponseDto>(ApiJson.Options, ct).ConfigureAwait(false);
        return data is null
            ? ApiResult<LoginResponseDto>.Fail("Invalid register response.", (int)resp.StatusCode)
            : ApiResult<LoginResponseDto>.Success(data, (int)resp.StatusCode);
    }

    public Task<ApiResult<PagedResultDto<MenuItemListDto>>> GetMenuAsync(
        string? search,
        int? catererId,
        decimal? minPrice,
        decimal? maxPrice,
        double? userLatitude,
        double? userLongitude,
        double? maxDistanceKm,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var qs = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(search))
            qs["search"] = search.Trim();
        if (catererId is not null)
            qs["catererId"] = catererId.Value.ToString();
        if (minPrice is not null)
            qs["minPrice"] = minPrice.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (maxPrice is not null)
            qs["maxPrice"] = maxPrice.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (userLatitude is not null)
            qs["userLatitude"] = userLatitude.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (userLongitude is not null)
            qs["userLongitude"] = userLongitude.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (maxDistanceKm is not null)
            qs["maxDistanceKm"] = maxDistanceKm.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        qs["page"] = page.ToString();
        qs["pageSize"] = pageSize.ToString();

        var url = QueryHelpers.AddQueryString("api/menu", qs);
        return GetJsonAsync<PagedResultDto<MenuItemListDto>>(url, ct);
    }

    public Task<ApiResult<MenuItemDetailDto>> GetMenuItemAsync(int id, CancellationToken ct = default) =>
        GetJsonAsync<MenuItemDetailDto>($"api/menu/{id}", ct);

    public Task<ApiResult<CartDto>> GetCartAsync(CancellationToken ct = default) =>
        GetJsonAsync<CartDto>("api/cart", ct);

    public async Task<ApiResult<CartDto>> AddToCartAsync(AddToCartRequestDto dto, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync("api/cart/items", dto, ApiJson.Options, ct).ConfigureAwait(false);
        return await ReadCartResult(resp, ct).ConfigureAwait(false);
    }

    public async Task<ApiResult<CartDto>> UpdateCartItemAsync(int cartItemId, UpdateCartItemRequestDto dto,
        CancellationToken ct = default)
    {
        var resp = await _http.PutAsJsonAsync($"api/cart/items/{cartItemId}", dto, ApiJson.Options, ct)
            .ConfigureAwait(false);
        return await ReadCartResult(resp, ct).ConfigureAwait(false);
    }

    public async Task<ApiResult<CartDto>> RemoveCartItemAsync(int cartItemId, CancellationToken ct = default)
    {
        var resp = await _http.DeleteAsync($"api/cart/items/{cartItemId}", ct).ConfigureAwait(false);
        return await ReadCartResult(resp, ct).ConfigureAwait(false);
    }

    public async Task<ApiResult<CartDto>> ClearCartAsync(CancellationToken ct = default)
    {
        var resp = await _http.DeleteAsync("api/cart/clear", ct).ConfigureAwait(false);
        return await ReadCartResult(resp, ct).ConfigureAwait(false);
    }

    private async Task<ApiResult<CartDto>> ReadCartResult(HttpResponseMessage resp, CancellationToken ct)
    {
        if (!resp.IsSuccessStatusCode)
            return ApiResult<CartDto>.Fail(await ReadErrorAsync(resp).ConfigureAwait(false), (int)resp.StatusCode);

        var data = await resp.Content.ReadFromJsonAsync<CartDto>(ApiJson.Options, ct).ConfigureAwait(false);
        return data is null
            ? ApiResult<CartDto>.Fail("Invalid cart response.", (int)resp.StatusCode)
            : ApiResult<CartDto>.Success(data, (int)resp.StatusCode);
    }

    public async Task<ApiResult<OrderDto>> CheckoutAsync(CheckoutRequestDto dto, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync("api/orders/checkout", dto, ApiJson.Options, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
            return ApiResult<OrderDto>.Fail(await ReadErrorAsync(resp).ConfigureAwait(false), (int)resp.StatusCode);

        var data = await resp.Content.ReadFromJsonAsync<OrderDto>(ApiJson.Options, ct).ConfigureAwait(false);
        return data is null
            ? ApiResult<OrderDto>.Fail("Invalid checkout response.", (int)resp.StatusCode)
            : ApiResult<OrderDto>.Success(data, (int)resp.StatusCode);
    }

    public Task<ApiResult<PagedResultDto<OrderDto>>> GetMyOrdersAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var url = QueryHelpers.AddQueryString("api/orders/my",
            new Dictionary<string, string?> { ["page"] = page.ToString(), ["pageSize"] = pageSize.ToString() });
        return GetJsonAsync<PagedResultDto<OrderDto>>(url, ct);
    }

    public Task<ApiResult<OrderDto>> GetOrderAsync(int id, CancellationToken ct = default) =>
        GetJsonAsync<OrderDto>($"api/orders/{id}", ct);

    public async Task<StreamResult> DownloadReceiptAsync(int orderId, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/orders/{orderId}/receipt",
                HttpCompletionOption.ResponseHeadersRead, ct)
            .ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
            return new StreamResult(false, null, null, await ReadErrorAsync(resp).ConfigureAwait(false),
                (int)resp.StatusCode);

        var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        return new StreamResult(true, stream, $"receipt-{orderId}.pdf", null, (int)resp.StatusCode);
    }

    public async Task<StreamResult> DownloadAgreementAsync(int orderId, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/orders/{orderId}/agreement",
                HttpCompletionOption.ResponseHeadersRead, ct)
            .ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
            return new StreamResult(false, null, null, await ReadErrorAsync(resp).ConfigureAwait(false),
                (int)resp.StatusCode);

        var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        return new StreamResult(true, stream, $"agreement-{orderId}.pdf", null, (int)resp.StatusCode);
    }

    public Task<ApiResult<PagedResultDto<OrderDto>>> GetCatererOrdersAsync(int page, int pageSize,
        CancellationToken ct = default)
    {
        var url = QueryHelpers.AddQueryString("api/orders/caterer",
            new Dictionary<string, string?> { ["page"] = page.ToString(), ["pageSize"] = pageSize.ToString() });
        return GetJsonAsync<PagedResultDto<OrderDto>>(url, ct);
    }

    public async Task<ApiResult<OrderDto>> CatererUpdateOrderStatusAsync(int orderId, OrderStatus status,
        CancellationToken ct = default)
    {
        var resp = await _http.PutAsJsonAsync($"api/orders/caterer/{orderId}/status",
            new UpdateOrderStatusRequestDto { Status = status },
            ApiJson.Options, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
            return ApiResult<OrderDto>.Fail(await ReadErrorAsync(resp).ConfigureAwait(false), (int)resp.StatusCode);

        var data = await resp.Content.ReadFromJsonAsync<OrderDto>(ApiJson.Options, ct).ConfigureAwait(false);
        return data is null
            ? ApiResult<OrderDto>.Fail("Invalid order response.", (int)resp.StatusCode)
            : ApiResult<OrderDto>.Success(data, (int)resp.StatusCode);
    }

    public Task<ApiResult<PagedResultDto<OrderDto>>> GetAdminOrdersAsync(int page, int pageSize,
        CancellationToken ct = default)
    {
        var url = QueryHelpers.AddQueryString("api/orders/admin",
            new Dictionary<string, string?> { ["page"] = page.ToString(), ["pageSize"] = pageSize.ToString() });
        return GetJsonAsync<PagedResultDto<OrderDto>>(url, ct);
    }

    public Task<ApiResult<IReadOnlyList<NearbyCatererDto>>> GetNearbyCaterersAsync(
        double latitude,
        double longitude,
        double? maxDistanceKm,
        CancellationToken ct = default)
    {
        var qs = new Dictionary<string, string?>
        {
            ["userLatitude"] = latitude.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["userLongitude"] = longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)
        };
        if (maxDistanceKm is not null)
            qs["maxDistanceKm"] = maxDistanceKm.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);

        var url = QueryHelpers.AddQueryString("api/caterers/nearby", qs);
        return GetJsonAsync<IReadOnlyList<NearbyCatererDto>>(url, ct);
    }

    public Task<ApiResult<UserDashboardDto>> GetUserDashboardAsync(CancellationToken ct = default) =>
        GetJsonAsync<UserDashboardDto>("api/dashboard/user", ct);

    public Task<ApiResult<CatererDashboardDto>> GetCatererDashboardAsync(CancellationToken ct = default) =>
        GetJsonAsync<CatererDashboardDto>("api/dashboard/caterer", ct);

    public Task<ApiResult<AdminDashboardDto>> GetAdminDashboardAsync(CancellationToken ct = default) =>
        GetJsonAsync<AdminDashboardDto>("api/dashboard/admin", ct);

    public async Task<ApiResult<RatingDto>> CreateRatingAsync(CreateRatingRequestDto dto, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync("api/ratings", dto, ApiJson.Options, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
            return ApiResult<RatingDto>.Fail(await ReadErrorAsync(resp).ConfigureAwait(false), (int)resp.StatusCode);

        var data = await resp.Content.ReadFromJsonAsync<RatingDto>(ApiJson.Options, ct).ConfigureAwait(false);
        return data is null
            ? ApiResult<RatingDto>.Fail("Invalid rating response.", (int)resp.StatusCode)
            : ApiResult<RatingDto>.Success(data, (int)resp.StatusCode);
    }

    public async Task<ApiResult<IReadOnlyList<RatingDto>>> GetMyRatingsAsync(CancellationToken ct = default)
    {
        var resp = await _http.GetAsync("api/ratings/my", ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
            return ApiResult<IReadOnlyList<RatingDto>>.Fail(await ReadErrorAsync(resp).ConfigureAwait(false),
                (int)resp.StatusCode);

        var data = await resp.Content.ReadFromJsonAsync<IReadOnlyList<RatingDto>>(ApiJson.Options, ct)
            .ConfigureAwait(false);
        return data is null
            ? ApiResult<IReadOnlyList<RatingDto>>.Fail("Invalid ratings response.", (int)resp.StatusCode)
            : ApiResult<IReadOnlyList<RatingDto>>.Success(data, (int)resp.StatusCode);
    }

    private async Task<ApiResult<T>> GetJsonAsync<T>(string url, CancellationToken ct)
    {
        var resp = await _http.GetAsync(url, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
            return ApiResult<T>.Fail(await ReadErrorAsync(resp).ConfigureAwait(false), (int)resp.StatusCode);

        var data = await resp.Content.ReadFromJsonAsync<T>(ApiJson.Options, ct).ConfigureAwait(false);
        return data is null
            ? ApiResult<T>.Fail("Empty response.", (int)resp.StatusCode)
            : ApiResult<T>.Success(data, (int)resp.StatusCode);
    }
}
