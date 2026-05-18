using Catering.MvcClient.Models.Api;
using Catering.MvcClient.Models.Enums;

namespace Catering.MvcClient.Services;

public interface ICateringApiClient
{
    Task<ApiResult<LoginResponseDto>> LoginAsync(LoginRequestDto dto, CancellationToken ct = default);
    Task<ApiResult<LoginResponseDto>> RegisterAsync(RegisterRequestDto dto, CancellationToken ct = default);

    Task<ApiResult<PagedResultDto<MenuItemListDto>>> GetMenuAsync(
        string? search,
        int? catererId,
        decimal? minPrice,
        decimal? maxPrice,
        double? userLatitude,
        double? userLongitude,
        double? maxDistanceKm,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<ApiResult<MenuItemDetailDto>> GetMenuItemAsync(int id, CancellationToken ct = default);

    Task<ApiResult<CartDto>> GetCartAsync(CancellationToken ct = default);
    Task<ApiResult<CartDto>> AddToCartAsync(AddToCartRequestDto dto, CancellationToken ct = default);
    Task<ApiResult<CartDto>> UpdateCartItemAsync(int cartItemId, UpdateCartItemRequestDto dto, CancellationToken ct = default);
    Task<ApiResult<CartDto>> RemoveCartItemAsync(int cartItemId, CancellationToken ct = default);
    Task<ApiResult<CartDto>> ClearCartAsync(CancellationToken ct = default);

    Task<ApiResult<OrderDto>> CheckoutAsync(CheckoutRequestDto dto, CancellationToken ct = default);

    Task<ApiResult<PagedResultDto<OrderDto>>> GetMyOrdersAsync(int page, int pageSize, CancellationToken ct = default);
    Task<ApiResult<OrderDto>> GetOrderAsync(int id, CancellationToken ct = default);

    Task<StreamResult> DownloadReceiptAsync(int orderId, CancellationToken ct = default);
    Task<StreamResult> DownloadAgreementAsync(int orderId, CancellationToken ct = default);

    Task<ApiResult<PagedResultDto<OrderDto>>> GetCatererOrdersAsync(int page, int pageSize, CancellationToken ct = default);
    Task<ApiResult<OrderDto>> CatererUpdateOrderStatusAsync(int orderId, OrderStatus status, CancellationToken ct = default);

    Task<ApiResult<PagedResultDto<OrderDto>>> GetAdminOrdersAsync(int page, int pageSize, CancellationToken ct = default);

    Task<ApiResult<IReadOnlyList<NearbyCatererDto>>> GetNearbyCaterersAsync(
        double latitude,
        double longitude,
        double? maxDistanceKm,
        CancellationToken ct = default);

    Task<ApiResult<UserDashboardDto>> GetUserDashboardAsync(CancellationToken ct = default);
    Task<ApiResult<CatererDashboardDto>> GetCatererDashboardAsync(CancellationToken ct = default);
    Task<ApiResult<AdminDashboardDto>> GetAdminDashboardAsync(CancellationToken ct = default);

    Task<ApiResult<RatingDto>> CreateRatingAsync(CreateRatingRequestDto dto, CancellationToken ct = default);
    Task<ApiResult<IReadOnlyList<RatingDto>>> GetMyRatingsAsync(CancellationToken ct = default);
}

public sealed record StreamResult(bool Ok, Stream? Stream, string? FileName, string? ErrorMessage, int StatusCode);
