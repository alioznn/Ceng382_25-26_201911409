using System.Text.Json;
using Catering.MvcClient.Infrastructure;
using Catering.MvcClient.Models.Api;

namespace Catering.MvcClient.Helpers;

public static class AuthSessionExtensions
{
    public static CurrentUserDto? GetCurrentUser(this HttpContext httpContext)
    {
        var json = httpContext.Session.GetString(SessionKeys.CurrentUserJson);
        if (string.IsNullOrEmpty(json))
            return null;

        return JsonSerializer.Deserialize<CurrentUserDto>(json, ApiJson.Options);
    }

    public static bool IsLoggedIn(this HttpContext httpContext) =>
        !string.IsNullOrEmpty(httpContext.Session.GetString(SessionKeys.JwtToken));
}
