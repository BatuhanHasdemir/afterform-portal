using System.Security.Claims;
using Afterform.Web.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace Afterform.Web.Auth;

internal sealed record CurrentSession(PortalUser User, byte[] Digest, string Role)
{
    internal const string LocatorClaim = "afterform:session";
}

internal sealed record SessionPrincipal(ClaimsPrincipal Claims, string Role)
{
    internal static async Task<SessionPrincipal?> CreateAsync(UserManager<PortalUser> users,
        IUserClaimsPrincipalFactory<PortalUser> factory, PortalUser user, string locator)
    {
        var memberships = await users.GetRolesAsync(user);
        var artist = memberships.Contains("artist");
        var admin = memberships.Contains("admin");
        if (artist == admin)
            return null;

        var role = admin ? "admin" : "artist";
        var principal = await factory.CreateAsync(user);
        var identity = (ClaimsIdentity)principal.Identity!;
        foreach (var claim in identity.Claims
                 .Where(claim => claim.Type == identity.RoleClaimType || claim.Type == CurrentSession.LocatorClaim).ToArray())
            identity.RemoveClaim(claim);
        identity.AddClaim(new Claim(identity.RoleClaimType, role));
        identity.AddClaim(new Claim(CurrentSession.LocatorClaim, locator));
        return new SessionPrincipal(principal, role);
    }
}

internal sealed class SessionCookieEvents(AuthState state, UserManager<PortalUser> users,
    IUserClaimsPrincipalFactory<PortalUser> factory)
    : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var locator = context.Principal?.FindFirstValue(CurrentSession.LocatorClaim);
        var digest = AuthTokens.Digest(locator);
        var user = digest is null ? null : await state.ValidateSessionAsync(digest, context.HttpContext.RequestAborted);
        if (user is null || locator is null || digest is null
            || context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier) != user.Id)
        {
            context.RejectPrincipal();
            return;
        }

        var fresh = await SessionPrincipal.CreateAsync(users, factory, user, locator);
        if (fresh is null)
        {
            context.RejectPrincipal();
            return;
        }
        context.ReplacePrincipal(fresh.Claims);
        context.HttpContext.Features.Set(new CurrentSession(user, digest, fresh.Role));
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context) =>
        AuthHttp.Error(context.HttpContext, 401, "auth.unauthenticated");

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context) =>
        AuthHttp.Error(context.HttpContext, 403, "auth.forbidden");
}

internal sealed class HostCookieManager : ICookieManager
{
    private readonly ChunkingCookieManager manager = new();

    internal static string Name(HttpContext context, string name) =>
        context.Request.IsHttps ? "__Host-" + name : name;

    public string? GetRequestCookie(HttpContext context, string key) =>
        AuthHttp.ReadsSession(context.Request) ? manager.GetRequestCookie(context, Name(context, key)) : null;

    public void AppendResponseCookie(HttpContext context, string key, string? value, CookieOptions options) =>
        manager.AppendResponseCookie(context, Name(context, key), value, options);

    public void DeleteCookie(HttpContext context, string key, CookieOptions options) =>
        manager.DeleteCookie(context, Name(context, key), options);
}
