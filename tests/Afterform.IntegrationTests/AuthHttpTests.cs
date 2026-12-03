using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Afterform.Web.Auth;
using Afterform.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Afterform.IntegrationTests;

public sealed class AuthHttpTests
{
    private const string Password = "synthetic browser fixture";

    [Fact]
    public async Task SessionAndPairRotateAndPreviousSessionsCannotBeUsedAcrossBrowsers()
    {
        var email = Guid.NewGuid().ToString("N") + "@example.invalid";
        using var a = new Browser();
        using var b = new Browser();
        using var anonymous = await a.Http.GetAsync("/api/me");
        await CheckAsync(anonymous, HttpStatusCode.Unauthorized, "auth.unauthenticated");
        var guest = await a.CsrfAsync();
        using var register = await a.PostAsync("register", new { email, password = Password, displayName = "Browser fixture" });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        Assert.Equal("{}", await register.Content.ReadAsStringAsync());
        using var stillGuest = await a.Http.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.Unauthorized, stillGuest.StatusCode);

        using var login = await a.PostAsync("login", new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookies = login.Headers.GetValues("Set-Cookie").ToArray();
        Assert.Contains(cookies, value => value.StartsWith("af_session=", StringComparison.Ordinal)
            && value.Contains("httponly", StringComparison.OrdinalIgnoreCase)
            && value.Contains("samesite=lax", StringComparison.OrdinalIgnoreCase)
            && value.Contains("path=/", StringComparison.OrdinalIgnoreCase)
            && !value.Contains("expires=", StringComparison.OrdinalIgnoreCase)
            && !value.Contains("domain=", StringComparison.OrdinalIgnoreCase));
        var active = await a.CsrfAsync();
        Assert.NotEqual(guest, active);
        Assert.Equal(active, await a.CsrfAsync());
        using var other = await b.PostAsync("login", new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);

        using var bGuestToken = await b.PostAsync("logout", token: active);
        await CheckAsync(bGuestToken, HttpStatusCode.BadRequest, "csrf.invalid");
        using var aGuestToken = await a.PostAsync("logout", token: guest);
        await CheckAsync(aGuestToken, HttpStatusCode.BadRequest, "csrf.invalid");
        using var aView = await a.Http.GetAsync("/api/me");
        var user = await aView.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("artist", user.GetProperty("role").GetString());
        Assert.Equal(email, user.GetProperty("email").GetString());
        Assert.Equal(4, user.EnumerateObject().Count());

        var oldCookie = a.Cookies.GetCookies(a.Http.BaseAddress!)["af_session"]!.Value;
        using var signedOut = await a.PostAsync("logout");
        Assert.Equal(HttpStatusCode.NoContent, signedOut.StatusCode);
        Assert.Empty(await signedOut.Content.ReadAsByteArrayAsync());
        using var stalePair = await a.PostAsync("logout", token: active);
        await CheckAsync(stalePair, HttpStatusCode.BadRequest, "csrf.invalid");
        using var replay = new Browser();
        replay.Cookies.Add(replay.Http.BaseAddress!, new Cookie("af_session", oldCookie, "/"));
        using var replayView = await replay.Http.GetAsync("/api/me");
        await CheckAsync(replayView, HttpStatusCode.Unauthorized, "auth.unauthenticated");
        using var unaffected = await b.Http.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.OK, unaffected.StatusCode);
    }

    [Fact]
    public async Task CsrfPrecedesStrictUtf8JsonAndHonorsMethods()
    {
        using var browser = new Browser();
        using var noCsrf = await browser.RawAsync("/api/auth/logout", "{"u8.ToArray(), "application/json", token: null);
        await CheckAsync(noCsrf, HttpStatusCode.BadRequest, "csrf.invalid");
        var token = await browser.CsrfAsync();
        using var validCsrf = await browser.RawAsync("/api/auth/logout", "{"u8.ToArray(), "application/json", token);
        await CheckAsync(validCsrf, HttpStatusCode.BadRequest, "validation.failed");
        using var utf16 = await browser.RawAsync("/api/auth/logout", Encoding.Unicode.GetBytes("{}"),
            "application/json; charset=utf-16le", token);
        await CheckAsync(utf16, HttpStatusCode.BadRequest, "validation.failed");
        using var invalidScalar = await browser.RawAsync("/api/auth/logout", """{"ignored":"\uD800"}"""u8.ToArray(),
            "application/json; charset=utf-8", token);
        await CheckAsync(invalidScalar, HttpStatusCode.BadRequest, "validation.failed");
        using var oversized = await browser.RawAsync("/api/auth/logout", new byte[16385], "application/json", token);
        await CheckAsync(oversized, HttpStatusCode.BadRequest, "validation.failed");
        var cookie = browser.Cookies.GetCookies(browser.Http.BaseAddress!)["af_csrf"];
        Assert.NotNull(cookie);
        using var noPair = new Browser();
        using var wrongContext = await noPair.PostAsync("logout", token: token);
        await CheckAsync(wrongContext, HttpStatusCode.BadRequest, "csrf.invalid");

        using var head = await browser.Http.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/api/csrf"));
        Assert.Equal(HttpStatusCode.OK, head.StatusCode);
        Assert.Empty(await head.Content.ReadAsByteArrayAsync());
        using var options = await browser.Http.SendAsync(new HttpRequestMessage(HttpMethod.Options, "/api/auth/logout"));
        await CheckAsync(options, HttpStatusCode.NotFound, "not_found");
        Assert.False(options.Content.Headers.Contains("Allow"));
        using var headMutation = await browser.Http.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/api/auth/logout"));
        Assert.Equal(HttpStatusCode.NotFound, headMutation.StatusCode);
    }

    [Fact]
    public async Task KnownAndUnknownFailuresSharePublicShapeAndAdminPrincipalRefreshesFromStore()
    {
        using var fixture = FoundationFixture.Services();
        await using var scope = fixture.CreateAsyncScope();
        var state = scope.ServiceProvider.GetRequiredService<AuthState>();
        var email = Guid.NewGuid().ToString("N") + "@example.invalid";
        Assert.True(await state.RegisterAsync("Role fixture", email, Password, CancellationToken.None));
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var account = (await manager.FindByEmailAsync(email))!;
        using var browser = new Browser();
        using var known = await browser.PostAsync("login", new { email, password = "wrong password" });
        using var unknown = await browser.PostAsync("login", new { email = "missing-" + email, password = "wrong password" });
        await CheckAsync(known, HttpStatusCode.Unauthorized, "auth.invalid_credentials");
        await CheckAsync(unknown, HttpStatusCode.Unauthorized, "auth.invalid_credentials");
        Assert.Equal(await known.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());

        using var loggedIn = await browser.PostAsync("login", new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, loggedIn.StatusCode);
        Assert.True((await manager.AddToRoleAsync(account, "admin")).Succeeded);
        using var ambiguous = await browser.Http.GetAsync("/api/me");
        await CheckAsync(ambiguous, HttpStatusCode.Unauthorized, "auth.unauthenticated");
        Assert.True((await manager.RemoveFromRoleAsync(account, "artist")).Succeeded);
        using var current = await browser.Http.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.OK, current.StatusCode);
        Assert.Equal("admin", (await current.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("role").GetString());
    }

    [Fact]
    public async Task OnlyAnAuthoritativeSingleRoleCanReplaceAValidSession()
    {
        using var fixture = FoundationFixture.Services();
        await using var scope = fixture.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var state = services.GetRequiredService<AuthState>();
        var manager = services.GetRequiredService<UserManager<PortalUser>>();
        var db = services.GetRequiredService<PortalDbContext>();
        var artistEmail = Guid.NewGuid().ToString("N") + "@example.invalid";
        var otherEmail = Guid.NewGuid().ToString("N") + "@example.invalid";
        Assert.True(await state.RegisterAsync("Artist fixture", artistEmail, Password, CancellationToken.None));
        Assert.True(await state.RegisterAsync("Role transition fixture", otherEmail, Password, CancellationToken.None));
        var account = (await manager.FindByEmailAsync(otherEmail))!;
        Assert.True((await manager.RemoveFromRoleAsync(account, "artist")).Succeeded);
        Assert.True((await manager.AddClaimAsync(account,
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, "artist"))).Succeeded);

        using var browser = new Browser();
        using var artist = await browser.PostAsync("login", new { email = artistEmail, password = Password });
        await AssertRoleAsync(artist, "artist", wrapped: true);
        var artistCookie = browser.Cookies.GetCookies(browser.Http.BaseAddress!)["af_session"]!.Value;
        using var signedInArtist = await browser.Http.GetAsync("/api/me");
        await AssertRoleAsync(signedInArtist, "artist");

        await AssertRejectedAsync();
        Assert.True((await manager.AddToRolesAsync(account, ["artist", "admin"])).Succeeded);
        await AssertRejectedAsync();
        Assert.True((await manager.RemoveFromRoleAsync(account, "artist")).Succeeded);

        using var administrator = await browser.PostAsync("login", new { email = otherEmail, password = Password });
        await AssertRoleAsync(administrator, "admin", wrapped: true);
        Assert.True(HasSessionCookie(administrator));
        using var signedInAdministrator = await browser.Http.GetAsync("/api/me");
        await AssertRoleAsync(signedInAdministrator, "admin");
        Assert.Equal(1, await db.ActiveSessions.CountAsync(row => row.UserId == account.Id));

        using var retired = new Browser();
        retired.Cookies.Add(retired.Http.BaseAddress!, new Cookie("af_session", artistCookie, "/"));
        using var oldSession = await retired.Http.GetAsync("/api/me");
        await CheckAsync(oldSession, HttpStatusCode.Unauthorized, "auth.unauthenticated");

        var issued = browser.Cookies.GetCookies(browser.Http.BaseAddress!)["af_session"]!.Value;
        using var malformed = new Browser();
        var offset = issued.Length / 2;
        var corrupted = issued[..offset] + (issued[offset] == 'a' ? 'b' : 'a') + issued[(offset + 1)..];
        malformed.Cookies.Add(malformed.Http.BaseAddress!, new Cookie("af_session", corrupted, "/"));
        using var invalidTicket = await malformed.Http.GetAsync("/api/me");
        await CheckAsync(invalidTicket, HttpStatusCode.Unauthorized, "auth.unauthenticated");

        await db.Users.Where(user => user.Id == account.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.CredentialVersion, user => user.CredentialVersion + 1));
        using var versionMismatch = await browser.Http.GetAsync("/api/me");
        await CheckAsync(versionMismatch, HttpStatusCode.Unauthorized, "auth.unauthenticated");
        Assert.Equal(1, await db.ActiveSessions.CountAsync(row => row.UserId == account.Id));

        async Task AssertRejectedAsync()
        {
            using var result = await browser.PostAsync("login", new { email = otherEmail, password = Password });
            await CheckAsync(result, HttpStatusCode.Unauthorized, "auth.invalid_credentials");
            Assert.False(result.Headers.Contains("Set-Cookie"));
            Assert.True(artistCookie == browser.Cookies.GetCookies(browser.Http.BaseAddress!)["af_session"]?.Value);
            using var stillArtist = await browser.Http.GetAsync("/api/me");
            await AssertRoleAsync(stillArtist, "artist");
            Assert.False(await db.ActiveSessions.AnyAsync(row => row.UserId == account.Id));
        }
    }

    [Fact]
    public async Task InvalidResetProofsShareStatusBodyAndHeadersForKnownAndUnknownEmail()
    {
        using var fixture = FoundationFixture.Services();
        await using var scope = fixture.CreateAsyncScope();
        var state = scope.ServiceProvider.GetRequiredService<AuthState>();
        var known = Guid.NewGuid().ToString("N") + "@example.invalid";
        var unknown = Guid.NewGuid().ToString("N") + "@example.invalid";
        Assert.True(await state.RegisterAsync("Recovery proof fixture", known, Password, CancellationToken.None));
        var proof = (await state.CreateRecoveryAsync(known, CancellationToken.None))!;
        using var browser = new Browser();
        foreach (var token in new[] { "synthetic malformed", AuthTokens.Encode(AuthTokens.NewToken()) })
        {
            using var left = await browser.PostAsync("reset-password",
                new { email = known, token, newPassword = "synthetic replacement credential" });
            using var right = await browser.PostAsync("reset-password",
                new { email = unknown, token, newPassword = "synthetic replacement credential" });
            await CheckAsync(left, HttpStatusCode.BadRequest, "auth.reset_token_invalid");
            await CheckAsync(right, HttpStatusCode.BadRequest, "auth.reset_token_invalid");
            Assert.Equal(await left.Content.ReadAsStringAsync(), await right.Content.ReadAsStringAsync());
            Assert.Equal(left.Headers.CacheControl?.ToString(), right.Headers.CacheControl?.ToString());
            Assert.Equal(left.Content.Headers.ContentType?.ToString(), right.Content.Headers.ContentType?.ToString());
            Assert.False(left.Headers.Contains("Set-Cookie"));
            Assert.False(right.Headers.Contains("Set-Cookie"));
            Assert.False(left.Headers.Contains("Retry-After"));
            Assert.False(right.Headers.Contains("Retry-After"));
        }

        using var wrongAccount = await browser.PostAsync("reset-password",
            new { email = unknown, token = proof.Token, newPassword = "synthetic replacement credential" });
        await CheckAsync(wrongAccount, HttpStatusCode.BadRequest, "auth.reset_token_invalid");
        using var legitimate = await browser.PostAsync("reset-password",
            new { email = known, token = proof.Token, newPassword = "synthetic replacement credential" });
        Assert.Equal(HttpStatusCode.NoContent, legitimate.StatusCode);
    }

    private static bool HasSessionCookie(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
        && values.Any(value => value.StartsWith("af_session=", StringComparison.Ordinal));

    private static async Task AssertRoleAsync(HttpResponseMessage response, string expected, bool wrapped = false)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        if (wrapped) body = body.GetProperty("user");
        Assert.Equal(expected, body.GetProperty("role").GetString());
    }

    [Fact]
    public async Task ResetEndpointValidatesProofAndRevokesAllSessions()
    {
        using var fixture = FoundationFixture.Services();
        await using var scope = fixture.CreateAsyncScope();
        var state = scope.ServiceProvider.GetRequiredService<AuthState>();
        var email = Guid.NewGuid().ToString("N") + "@example.invalid";
        Assert.True(await state.RegisterAsync("Reset fixture", email, Password, CancellationToken.None));
        var proof = (await state.CreateRecoveryAsync(email, CancellationToken.None))!;
        var snapshot = (await state.ReadAccountAsync(email, CancellationToken.None))!;
        using var browser = new Browser();
        using var loggedIn = await browser.PostAsync("login", new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, loggedIn.StatusCode);
        var delayedCookie = browser.Cookies.GetCookies(browser.Http.BaseAddress!)["af_session"]!.Value;
        var oldToken = await browser.CsrfAsync();
        using var invalid = await browser.PostAsync("reset-password", new
            { email, token = AuthTokens.Encode(AuthTokens.NewToken()), newPassword = "new test credential" });
        await CheckAsync(invalid, HttpStatusCode.BadRequest, "auth.reset_token_invalid");
        using var reset = await browser.PostAsync("reset-password", new
            { email, token = proof.Token, newPassword = "new test credential" });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.Empty(await reset.Content.ReadAsByteArrayAsync());
        using var previous = await browser.Http.GetAsync("/api/me");
        await CheckAsync(previous, HttpStatusCode.Unauthorized, "auth.unauthenticated");
        using var delayed = new Browser();
        delayed.Cookies.Add(delayed.Http.BaseAddress!, new Cookie("af_session", delayedCookie, "/"));
        using var lateResponseCookie = await delayed.Http.GetAsync("/api/me");
        await CheckAsync(lateResponseCookie, HttpStatusCode.Unauthorized, "auth.unauthenticated");
        using var stale = await browser.PostAsync("logout", token: oldToken);
        await CheckAsync(stale, HttpStatusCode.BadRequest, "csrf.invalid");
        using var reused = await browser.PostAsync("reset-password", new
            { email, token = proof.Token, newPassword = "second new test credential" });
        await CheckAsync(reused, HttpStatusCode.BadRequest, "auth.reset_token_invalid");
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        Assert.False(await db.ActiveSessions.AnyAsync(row => row.UserId == snapshot.Id));
    }

    private static async Task CheckAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.Single(body.EnumerateObject());
    }

    private sealed class Browser : IDisposable
    {
        internal CookieContainer Cookies { get; } = new();
        internal HttpClient Http { get; }

        internal Browser()
        {
            using var fixture = FoundationFixture.Http();
            Http = new HttpClient(new HttpClientHandler { CookieContainer = Cookies, AllowAutoRedirect = false })
            {
                BaseAddress = fixture.BaseAddress,
                Timeout = fixture.Timeout
            };
        }

        internal async Task<string> CsrfAsync()
        {
            using var response = await Http.GetAsync("/api/csrf");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        }

        internal async Task<HttpResponseMessage> PostAsync(string path, object? body = null, string? token = null)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/" + path);
            request.Headers.Add("X-CSRF-TOKEN", token ?? await CsrfAsync());
            if (body is not null) request.Content = JsonContent.Create(body);
            return await Http.SendAsync(request);
        }

        internal async Task<HttpResponseMessage> RawAsync(string path, byte[] body, string contentType, string? token)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new ByteArrayContent(body) };
            request.Content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse(contentType);
            if (token is not null) request.Headers.Add("X-CSRF-TOKEN", token);
            return await Http.SendAsync(request);
        }

        public void Dispose() => Http.Dispose();
    }
}
