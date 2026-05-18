namespace Catering.WebApi.Services;

public sealed class NoOpApplicationMetricsService : IApplicationMetricsService
{
    public void TrackEvent(string name)
    {
        _ = name;
    }
}
