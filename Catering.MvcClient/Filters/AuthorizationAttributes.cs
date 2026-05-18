using System.Text.Json;
using Catering.MvcClient.Infrastructure;
using Catering.MvcClient.Models.Api;
using Catering.MvcClient.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Catering.MvcClient.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireLoginAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var session = context.HttpContext.Session;
        if (!session.IsAvailable || string.IsNullOrEmpty(session.GetString(SessionKeys.JwtToken)))
        {
            var returnUrl = context.HttpContext.Request.Path + context.HttpContext.Request.QueryString;
            context.Result = new RedirectToActionResult("Login", "Account", new { returnUrl });
        }
    }
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireRoleAttribute : ActionFilterAttribute
{
    private readonly UserRole[] _roles;

    public RequireRoleAttribute(params UserRole[] roles)
    {
        _roles = roles;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var session = context.HttpContext.Session;
        if (!session.IsAvailable || string.IsNullOrEmpty(session.GetString(SessionKeys.JwtToken)))
        {
            var returnUrl = context.HttpContext.Request.Path + context.HttpContext.Request.QueryString;
            context.Result = new RedirectToActionResult("Login", "Account", new { returnUrl });
            return;
        }

        var json = session.GetString(SessionKeys.CurrentUserJson);
        if (string.IsNullOrEmpty(json))
        {
            context.Result = new RedirectToActionResult("Login", "Account", null);
            return;
        }

        var user = JsonSerializer.Deserialize<CurrentUserDto>(json, ApiJson.Options);
        if (user is null || !_roles.Contains(user.Role))
            context.Result = new RedirectToActionResult("AccessDenied", "Home", null);
    }
}
