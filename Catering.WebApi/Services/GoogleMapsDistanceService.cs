using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Catering.WebApi.Data;
using Catering.WebApi.Dtos.Location;
using Catering.WebApi.Helpers;
using Catering.WebApi.Models.Enums;
using Catering.WebApi.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Catering.WebApi.Services;

public sealed class GoogleMapsDistanceService : IGoogleMapsDistanceService
{
    private const int MaxDestinationsPerGoogleRequest = 25;

    private readonly HttpClient _http;
    private readonly GoogleMapsSettings _settings;
    private readonly ILogger<GoogleMapsDistanceService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public GoogleMapsDistanceService(
        HttpClient http,
        IOptions<GoogleMapsSettings> options,
        ILogger<GoogleMapsDistanceService> logger,
        IServiceScopeFactory scopeFactory)
    {
        _http = http;
        _settings = options.Value;
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    public async Task<DistanceResultDto> GetDistanceAsync(
        double userLatitude,
        double userLongitude,
        double catererLatitude,
        double catererLongitude,
        CancellationToken cancellationToken = default)
    {
        var dict = await GetDistancesForCatererProfilesAsync(
            userLatitude,
            userLongitude,
            [(0, catererLatitude, catererLongitude)],
            cancellationToken).ConfigureAwait(false);

        return dict.TryGetValue(0, out var r)
            ? r
            : new DistanceResultDto(
                HaversineKm(userLatitude, userLongitude, catererLatitude, catererLongitude),
                DurationText: null);
    }

    public async Task<IReadOnlyDictionary<int, DistanceResultDto>> GetDistancesForCatererProfilesAsync(
        double userLatitude,
        double userLongitude,
        IReadOnlyList<(int CatererProfileId, double Latitude, double Longitude)> caterers,
        CancellationToken cancellationToken = default)
    {
        if (caterers.Count == 0)
            return new Dictionary<int, DistanceResultDto>();

        if (_settings.UseFakeGoogleMapsForDevelopment)
            return HaversineDictionary(userLatitude, userLongitude, caterers);

        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            await LogGoogleFailureAsync(
                    "Distance Matrix skipped: GoogleMaps:ApiKey is empty; using Haversine fallback for this request.",
                    details: null,
                    cancellationToken)
                .ConfigureAwait(false);
            return HaversineDictionary(userLatitude, userLongitude, caterers);
        }

        var result = new Dictionary<int, DistanceResultDto>();

        for (var offset = 0; offset < caterers.Count; offset += MaxDestinationsPerGoogleRequest)
        {
            var slice = caterers.Skip(offset).Take(MaxDestinationsPerGoogleRequest).ToList();
            var chunk = await FetchGoogleDistanceMatrixChunkAsync(
                userLatitude,
                userLongitude,
                slice,
                cancellationToken).ConfigureAwait(false);

            foreach (var kv in chunk)
                result[kv.Key] = kv.Value;
        }

        return result;
    }

    private static Dictionary<int, DistanceResultDto> HaversineDictionary(
        double userLatitude,
        double userLongitude,
        IReadOnlyList<(int CatererProfileId, double Latitude, double Longitude)> caterers)
    {
        var dict = new Dictionary<int, DistanceResultDto>();
        foreach (var (id, lat, lng) in caterers)
            dict[id] = new DistanceResultDto(
                HaversineKm(userLatitude, userLongitude, lat, lng),
                DurationText: null);
        return dict;
    }

    private async Task<IReadOnlyDictionary<int, DistanceResultDto>> FetchGoogleDistanceMatrixChunkAsync(
        double userLatitude,
        double userLongitude,
        List<(int CatererProfileId, double Latitude, double Longitude)> caterers,
        CancellationToken cancellationToken)
    {
        var origins =
            string.Format(CultureInfo.InvariantCulture, "{0},{1}", userLatitude, userLongitude);
        var destinations = string.Join('|',
            caterers.Select(c =>
                string.Format(CultureInfo.InvariantCulture, "{0},{1}", c.Latitude, c.Longitude)));

        var baseUri = _settings.DistanceMatrixUrl.TrimEnd('/');
        var url =
            $"{baseUri}?origins={Uri.EscapeDataString(origins)}&destinations={Uri.EscapeDataString(destinations)}&units=metric&mode=driving&key={Uri.EscapeDataString(_settings.ApiKey)}";

        DistanceMatrixApiResponse? parsed;
        try
        {
            parsed = await _http.GetFromJsonAsync<DistanceMatrixApiResponse>(url, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await LogGoogleFailureAsync(
                    "Google Distance Matrix HTTP/JSON request failed.",
                    ex.ToString(),
                    cancellationToken)
                .ConfigureAwait(false);
            return HaversineDictionary(userLatitude, userLongitude, caterers);
        }

        if (parsed is null ||
            !string.Equals(parsed.Status, "OK", StringComparison.OrdinalIgnoreCase))
        {
            await LogGoogleFailureAsync(
                    $"Google Distance Matrix returned status '{parsed?.Status ?? "(null)"}'.",
                    details: null,
                    cancellationToken)
                .ConfigureAwait(false);
            return HaversineDictionary(userLatitude, userLongitude, caterers);
        }

        var row = parsed.Rows?.FirstOrDefault();
        var elements = row?.Elements;
        if (elements is null || elements.Count != caterers.Count)
        {
            await LogGoogleFailureAsync(
                    "Google Distance Matrix response shape mismatch (elements vs destinations).",
                    details: null,
                    cancellationToken)
                .ConfigureAwait(false);
            return HaversineDictionary(userLatitude, userLongitude, caterers);
        }

        var dict = new Dictionary<int, DistanceResultDto>();
        for (var i = 0; i < caterers.Count; i++)
        {
            var id = caterers[i].CatererProfileId;
            var el = elements[i];
            if (!string.Equals(el.Status, "OK", StringComparison.OrdinalIgnoreCase))
            {
                await LogGoogleFailureAsync(
                        $"Google Distance Matrix element failed for catererProfileId={id}: status={el.Status}.",
                        details: null,
                        cancellationToken)
                    .ConfigureAwait(false);
                dict[id] = new DistanceResultDto(
                    HaversineKm(userLatitude, userLongitude, caterers[i].Latitude, caterers[i].Longitude),
                    DurationText: null);
                continue;
            }

            var meters = el.Distance?.Value ?? 0;
            var km = meters / 1000.0;
            var durationText = el.Duration?.Text;
            dict[id] = new DistanceResultDto(km, durationText);
        }

        return dict;
    }

    private async Task LogGoogleFailureAsync(string message, string? details, CancellationToken cancellationToken)
    {
        _logger.LogWarning("{Message} {Details}", message, details);
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            SystemLogAudit.Append(db, LogEventType.GoogleMapsDistanceMatrix, message, details, null);
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to persist Google Maps failure log.");
        }
    }

    /// <summary>Great-circle distance (km). Used for fake mode and as fallback when Google returns errors.</summary>
    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthKm = 6371.0;
        var dLat = (lat2 - lat1) * (Math.PI / 180.0);
        var dLon = (lon2 - lon1) * (Math.PI / 180.0);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
            + Math.Cos(lat1 * (Math.PI / 180.0)) * Math.Cos(lat2 * (Math.PI / 180.0))
            * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return earthKm * c;
    }

    private sealed class DistanceMatrixApiResponse
    {
        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("rows")]
        public List<DistanceMatrixRow>? Rows { get; set; }
    }

    private sealed class DistanceMatrixRow
    {
        [JsonPropertyName("elements")]
        public List<DistanceMatrixElement>? Elements { get; set; }
    }

    private sealed class DistanceMatrixElement
    {
        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("distance")]
        public TextValue? Distance { get; set; }

        [JsonPropertyName("duration")]
        public TextValue? Duration { get; set; }
    }

    private sealed class TextValue
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }

        [JsonPropertyName("value")]
        public int Value { get; set; }
    }
}
