namespace Catering.MvcClient.Options;

public sealed class WebApiOptions
{
    public const string SectionName = "WebApi";

    /// <summary>Base URL of Catering.WebApi (include trailing slash).</summary>
    public string BaseAddress { get; set; } = "https://localhost:7136/";
}
