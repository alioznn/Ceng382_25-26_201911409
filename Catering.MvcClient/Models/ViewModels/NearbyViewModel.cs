using Catering.MvcClient.Models.Api;

namespace Catering.MvcClient.Models.ViewModels;

public sealed class NearbyViewModel
{
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? MaxDistanceKm { get; set; }
    public IReadOnlyList<NearbyCatererDto>? Caterers { get; set; }
}
