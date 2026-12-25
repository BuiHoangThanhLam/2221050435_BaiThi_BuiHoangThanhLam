using BaiThi2512.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace BaiThi2512.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class CustomAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new ChallengeResult();
            return;
        }

        if (user.IsInRole("Administrator"))
        {
            return;
        }

        var controller = context.RouteData.Values["controller"]?.ToString();
        var action = context.RouteData.Values["action"]?.ToString();
        if (controller is null || action is null)
        {
            context.Result = new ForbidResult();
            return;
        }

        var roles = user.FindAll(System.Security.Claims.ClaimTypes.Role).Select(x => x.Value).ToArray();
        var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
        var allowed = await db.Permissions
            .Where(x => x.IsEnabled && roles.Contains(x.Role!.Name!) && x.Controller == controller &&
                        (x.Action == action || x.Action == "*"))
            .AnyAsync(context.HttpContext.RequestAborted);

        if (!allowed)
        {
            context.Result = new ForbidResult();
        }
    }
}
