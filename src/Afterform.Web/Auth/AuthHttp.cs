using Afterform.Web.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace Afterform.Web.Auth;

internal sealed class AuthHttp(RequestDelegate next)
{
    internal const string Scheme = "Afterform.Session";
    private const string CsrfCookie = "af_csrf";

    internal static bool ReadsSession(HttpRequest request) =>
        request.Path.StartsWithSegments("/api") && !HttpMethods.IsOptions(request.Method);

    public async Task InvokeAsync(HttpContext context, CsrfProtection csrf)
    {
        var request = context.Request;
        if (!request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        if (HttpMethods.IsOptions(request.Method))
        {
            await Error(context, 404, "not_found");
            return;
        }

        if (HttpMethods.IsPost(request.Method) || HttpMethods.IsPatch(request.Method)
            || HttpMethods.IsPut(request.Method) || HttpMethods.IsDelete(request.Method))
        {
            var header = request.Headers["X-CSRF-TOKEN"];
            if (header.Count != 1 || !csrf.Validate(Pair(context), header[0], Session(context)?.Digest))
            {
                await Error(context, 400, "csrf.invalid");
                return;
            }
        }

        if ((HttpMethods.IsPost(request.Method) || HttpMethods.IsPatch(request.Method))
            && context.GetEndpoint()?.Metadata.GetMetadata<Afterform.Web.Http.RequestBodyAfterAuthorization>() is null)
        {
            var input = await AuthInput.ReadAsync(request);
            if (input is null)
            {
                await Error(context, 400, "validation.failed");
                return;
            }
            context.Features.Set(input);
        }
        await next(context);
    }

    internal static void MapRoutes(WebApplication app)
    {
        app.MapMethods("/api/csrf", [HttpMethods.Get, HttpMethods.Head],
            (HttpContext ctx, CsrfProtection csrf) => Results.Json(new { token = IssuePair(ctx, csrf, Session(ctx)?.Digest) }));
        app.MapMethods("/api/me", [HttpMethods.Get, HttpMethods.Head], (HttpContext ctx) =>
            Session(ctx) is { } session ? Results.Json(User(session.User, session.Role)) : Problem(401, "auth.unauthenticated"))
            .RequireAuthorization();
        app.MapPost("/api/auth/register", RegisterAsync);
        app.MapPost("/api/auth/login", LoginAsync);
        app.MapPost("/api/auth/logout", LogoutAsync);
        app.MapPost("/api/auth/forgot-password", Forgot);
        app.MapPost("/api/auth/reset-password", ResetAsync);
    }

    private static async Task<IResult> RegisterAsync(HttpContext ctx, AuthState state)
    {
        var input = Input(ctx);
        var name = input.Validated("displayName", 2, 60);
        var email = input.Validated("email", 1, 254, email: true);
        var password = input.Validated("password", 12, 128, trim: false);
        if (input.Fields.Count > 0)
            return InvalidFields(input);
        var created = await state.RegisterAsync(name!, email!, password!, ctx.RequestAborted);
        return created ? Results.Json(new { }, statusCode: 201) : Problem(409, "auth.email_taken");
    }

    private static async Task<IResult> LoginAsync(HttpContext ctx, AuthState state, AuthThrottle throttle, PasswordRecords passwords,
        CsrfProtection csrf)
    {
        if (throttle.LoginIp(Ip(ctx)) is { } ipWait)
            return Throttled(ctx, "auth.too_many_attempts", ipWait);
        var input = Input(ctx);
        var email = input.RequiredLogin("email", trim: true);
        var password = input.RequiredLogin("password", trim: false);
        if (input.Fields.Count > 0)
            return InvalidFields(input);

        var normalized = IcuCase.ToLower(email!);
        var key = throttle.AccountKey(normalized);
        if (throttle.Locked(key) is { } accountWait)
            return Throttled(ctx, "auth.too_many_attempts", accountWait);
        var user = await state.ReadAccountAsync(normalized.Length <= PortalText.IdentityAddressLimit ? normalized : null, ctx.RequestAborted);
        var verification = passwords.VerifyLogin(user, password!);
        if (verification == PasswordVerificationResult.Failed)
        {
            return throttle.LoginFailed(key) is { } wait
                ? Throttled(ctx, "auth.too_many_attempts", wait)
                : Problem(401, "auth.invalid_credentials");
        }

        var upgrade = verification == PasswordVerificationResult.SuccessRehashNeeded ? passwords.HashPassword(user!, password!) : null;
        var issued = await state.IssueSessionAsync(user!, upgrade, Session(ctx)?.Digest, ctx.RequestAborted);
        if (issued is null)
            return Problem(401, "auth.invalid_credentials");

        throttle.LoginSucceeded(key);
        await ctx.SignInAsync(Scheme, issued.Principal.Claims, new AuthenticationProperties { IsPersistent = false });
        IssuePair(ctx, csrf, AuthTokens.Digest(issued.Locator), rotate: true);
        return Results.Json(new { user = User(issued.User, issued.Principal.Role) });
    }

    private static async Task<IResult> LogoutAsync(HttpContext ctx, AuthState state, CsrfProtection csrf)
    {
        await state.RevokeAsync(Session(ctx)?.Digest, ctx.RequestAborted);
        await ctx.SignOutAsync(Scheme);
        IssuePair(ctx, csrf, null, rotate: true);
        return Results.NoContent();
    }

    private static IResult Forgot(HttpContext ctx, AuthThrottle throttle, RecoveryQueue queue)
    {
        if (throttle.RecoveryIp(Ip(ctx)) is { } wait)
            return Throttled(ctx, "rate.limited", wait);
        var input = Input(ctx);
        var email = input.Validated("email", 1, 254, email: true);
        if (input.Fields.Count > 0)
            return InvalidFields(input);
        queue.Enqueue(IcuCase.ToLower(email!));
        return Results.StatusCode(202);
    }

    private static async Task<IResult> ResetAsync(HttpContext ctx, AuthState state, CsrfProtection csrf)
    {
        var input = Input(ctx);
        var password = input.Validated("newPassword", 12, 128, trim: false);
        if (input.Fields.Count > 0)
            return InvalidFields(input);
        var digest = AuthTokens.Digest(input.Text("token"));
        var rawEmail = input.Text("email");
        var address = rawEmail is null ? "" : IcuCase.ToLower(PortalText.TrimLikeEcmaScript(rawEmail));
        if (digest is null || address.Length is 0 or > PortalText.IdentityAddressLimit
            || await state.ResetAsync(address, digest, password!, ctx.RequestAborted) is not { } userId)
            return Problem(400, "auth.reset_token_invalid");

        var session = Session(ctx);
        if (session?.User.Id == userId)
        {
            await ctx.SignOutAsync(Scheme);
            session = null;
        }
        IssuePair(ctx, csrf, session?.Digest, rotate: true);
        return Results.NoContent();
    }

    private static string IssuePair(HttpContext ctx, CsrfProtection csrf, byte[]? digest, bool rotate = false)
    {
        var before = rotate ? null : Pair(ctx);
        var (pair, token) = csrf.Issue(before, digest);
        if (pair != before)
            ctx.Response.Cookies.Append(HostCookieManager.Name(ctx, CsrfCookie), pair, new CookieOptions
            {
                HttpOnly = true,
                Secure = ctx.Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                Path = "/",
                MaxAge = TimeSpan.FromSeconds(CsrfProtection.PairLifetimeSeconds),
                IsEssential = true
            });
        return token;
    }

    private static string? Pair(HttpContext ctx) => ctx.Request.Cookies[HostCookieManager.Name(ctx, CsrfCookie)];
    private static CurrentSession? Session(HttpContext ctx) => ctx.Features.Get<CurrentSession>();
    private static AuthInput Input(HttpContext ctx) => ctx.Features.Get<AuthInput>() ?? AuthInput.Empty;
    private static string Ip(HttpContext ctx) =>
        ctx.Connection.RemoteIpAddress?.MapToIPv6().ToString() ?? "unavailable";

    private static object User(PortalUser user, string role) =>
        new { user.Id, user.Email, user.DisplayName, role };

    private static IResult InvalidFields(AuthInput input) =>
        Results.Json(new { code = "validation.failed", fields = input.Fields }, statusCode: 400);

    private static IResult Throttled(HttpContext ctx, string code, int seconds)
    {
        ctx.Response.Headers.RetryAfter = seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return Results.Json(new { code, retryAfterSeconds = seconds }, statusCode: 429);
    }

    private static IResult Problem(int statusCode, string code) => Results.Json(new { code }, statusCode: statusCode);

    internal static Task Error(HttpContext ctx, int statusCode, string code) => Problem(statusCode, code).ExecuteAsync(ctx);
}
