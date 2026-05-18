using System.Net.Http.Headers;
using Microsoft.AspNetCore.Http;

namespace Catering.MvcClient.Infrastructure;

/// <summary>Attaches Bearer token from session to each outgoing API request.</summary>
public sealed class JwtBearerSessionHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public JwtBearerSessionHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session is { IsAvailable: true })
        {
            var token = session.GetString(SessionKeys.JwtToken);
            if (!string.IsNullOrEmpty(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
