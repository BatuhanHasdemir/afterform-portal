using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Afterform.Web.Auth;
using Afterform.Web.Data;
using Afterform.Web.Demos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Afterform.IntegrationTests;

public sealed class MediaHttpTests
{
    private const string Password = "synthetic media contract credential";
    private static readonly byte[] Audio = "ID3\0public fixture bytes 0123456789"u8.ToArray();
    internal const string ChromeAdmin = "phase5-browser-admin@example.invalid";

    [Fact]
    public async Task ResourceIdsPreserveAuthorizedMissingAndErrorPrecedence()
    {
        using var guest = new Client();
        using var owner = new Client();
        using var foreign = new Client();
        using var admin = new Client();
        foreach (var client in new[] { owner, foreign })
        {
            var email = UniqueEmail();
            await client.RegisterAsync(email);
            await client.LoginAsync(email);
        }
        await ProvisionAdminAsync(ChromeAdmin);
        await admin.LoginAsync(ChromeAdmin);
        using var created = await owner.UploadAsync(new MemoryStream(Audio), "control.mp3", "ID control");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var operations = new (Client Caller, string Path, bool Patch)[]
        {
            (owner, "/api/demos/{id}", false), (owner, "/api/demos/{id}/audio", false),
            (admin, "/api/admin/demos/{id}", false), (admin, "/api/admin/demos/{id}/status", true)
        };
        var rejected = new[] { "not-a-uuid", Guid.NewGuid().ToString("D"), id[..35], id[..35] + "z",
            id.Replace("-", ""), "{" + id + "}", "%20" + id };
        static Task<HttpResponseMessage> Send(Client client, string path, bool patch) => patch
            ? client.SendAsync(HttpMethod.Patch, path, JsonContent.Create(new { status = "accepted" }))
            : client.Http.GetAsync(path);

        // Collect every route's response before asserting so the original four failures are visible together.
        var observations = new List<string>();
        foreach (var (caller, path, patch) in operations)
        {
            using var response = await Send(caller, path.Replace("{id}", "not-a-uuid"), patch);
            observations.Add($"{(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        }
        Assert.Equal(Enumerable.Repeat("""404 {"code":"demo.not_found"}""", operations.Length), observations);
        foreach (var (caller, template, patch) in operations)
        {
            var existing = template.Replace("{id}", id);
            using var success = await Send(caller, existing, patch);
            Assert.Equal(HttpStatusCode.OK, success.StatusCode);
            foreach (var bad in rejected.Append(id.ToUpperInvariant()).Where(value => value != id))
                await ExpectError(await Send(caller, template.Replace("{id}", bad), patch), 404, "demo.not_found");
            foreach (var target in new[] { existing, template.Replace("{id}", "not-a-uuid") })
            {
                await ExpectError(await Send(guest, target, patch), 401, "auth.unauthenticated");
                if (caller == admin)
                    await ExpectError(await Send(foreign, target, patch), 403, "auth.forbidden");
                else
                    await ExpectError(await Send(foreign, target, patch), 404, "demo.not_found");
                if (patch)
                    foreach (var client in new[] { guest, foreign, admin })
                        await ExpectError(await client.Http.PatchAsJsonAsync(target, new { status = "accepted" }), 400, "csrf.invalid");
            }
        }
    }

    private static async Task ExpectError(HttpResponseMessage response, int status, string code)
    {
        using (response)
        {
            Assert.Equal(status, (int)response.StatusCode);
            Assert.Equal(JsonSerializer.Serialize(new { code }), await response.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task Mp3ExtensionIsCheckedOnTheDisplayedBasename()
    {
        using var artist = new Client();
        var email = UniqueEmail();
        await artist.RegisterAsync(email);
        await artist.LoginAsync(email);
        foreach (var name in new[] { "track.MP3", "İz 🎵.mp3", new string('a', 251) + ".mp3" })
        {
            using var response = await artist.UploadAsync(new MemoryStream(Audio), name, "Name");
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var dto = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(name, dto.GetProperty("file").GetProperty("originalName").GetString());
        }
        foreach (var name in new[] { ".mp3", new string('a', 252) + ".mp3", "track.wav" })
            await ExpectError(await artist.UploadAsync(new MemoryStream(Audio), name, "Name"), 415, "upload.unsupported_type");
    }

    [Fact]
    public async Task MediaLifecycleEnforcesOwnershipRangesProjectionAndConcurrentReview()
    {
        using var guest = new Client();
        using var artist = new Client();
        using var other = new Client();
        using var sameAccount = new Client();
        using var admin = new Client();
        var email = UniqueEmail();
        await artist.RegisterAsync(email);
        await artist.LoginAsync(email);
        await sameAccount.LoginAsync(email);
        var different = UniqueEmail();
        await other.RegisterAsync(different);
        await other.LoginAsync(different);
        await ProvisionAdminAsync(ChromeAdmin);
        await admin.LoginAsync(ChromeAdmin);

        using var noRole = await admin.UploadAsync(new MemoryStream(Audio), "fixture.mp3", "Forbidden");
        Assert.Equal(HttpStatusCode.Forbidden, noRole.StatusCode);
        using var noAuth = await guest.UploadAsync(new MemoryStream(Audio), "fixture.mp3", "Anonymous");
        Assert.Equal(HttpStatusCode.Unauthorized, noAuth.StatusCode);
        using var wrongType = await artist.UploadAsync(new MemoryStream("not audio"u8.ToArray()), "fixture.mp3", "Wrong type");
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, wrongType.StatusCode);
        using var wrongExtension = await artist.UploadAsync(new MemoryStream(Audio), "fixture.txt", "Wrong extension");
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, wrongExtension.StatusCode);
        using var noBytes = await artist.UploadAsync(new MemoryStream(), "fixture.mp3", "Empty");
        Assert.Equal(HttpStatusCode.BadRequest, noBytes.StatusCode);

        using var created = await artist.UploadAsync(new MemoryStream(Audio), "Fixture.MP3", "İz 10 100%_literal");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var dto = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = dto.GetProperty("id").GetString()!;
        var path = "/api/demos/" + id;
        Assert.Equal(path, created.Headers.Location?.OriginalString);
        var file = dto.GetProperty("file");
        Assert.Equal(4, file.EnumerateObject().Count());
        Assert.Equal("Fixture.MP3", file.GetProperty("originalName").GetString());
        var hash = SHA256.HashData(Audio);
        Assert.Equal(Convert.ToHexStringLower(hash), file.GetProperty("sha256").GetString());

        using var services = FoundationFixture.Services();
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var stored = await db.DemoSubmissions.AsNoTracking().SingleAsync(item => item.Id == id);
        Assert.Equal(hash, stored.Sha256);
        Assert.Equal(1, stored.Revision);
        Assert.Equal(Audio.Length, stored.SizeBytes);
        Assert.Equal(Guid.ParseExact(stored.StorageKey, "D").ToString("D"), stored.StorageKey);

        Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync(path)).StatusCode);
        using var concealed = await other.Http.GetAsync(path);
        using var absent = await other.Http.GetAsync("/api/demos/" + Guid.NewGuid());
        Assert.Equal(HttpStatusCode.NotFound, concealed.StatusCode);
        Assert.Equal(await absent.Content.ReadAsStringAsync(), await concealed.Content.ReadAsStringAsync());
        var audioPath = path + "/audio";
        Assert.Equal(HttpStatusCode.NotFound, (await other.Http.GetAsync(audioPath)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.Http.GetAsync(audioPath)).StatusCode);
        using var full = await admin.Http.GetAsync(audioPath);
        Assert.Equal(HttpStatusCode.OK, full.StatusCode);
        Assert.Equal(Audio, await full.Content.ReadAsByteArrayAsync());
        Assert.Equal("audio/mpeg", full.Content.Headers.ContentType?.MediaType);
        Assert.True(full.Headers.CacheControl?.Private);
        Assert.True(full.Headers.CacheControl?.NoStore);
        Assert.Equal("nosniff", Assert.Single(full.Headers.GetValues("X-Content-Type-Options")));
        Assert.Contains("bytes", full.Headers.AcceptRanges);
        using var partial = await artist.MediaAsync(HttpMethod.Get, audioPath, "bytes=3-9");
        Assert.Equal(HttpStatusCode.PartialContent, partial.StatusCode);
        Assert.Equal($"bytes 3-9/{Audio.Length}", partial.Content.Headers.ContentRange?.ToString());
        Assert.Equal(7, partial.Content.Headers.ContentLength);
        Assert.Equal(Audio[3..10], await partial.Content.ReadAsByteArrayAsync());
        using var suffix = await artist.MediaAsync(HttpMethod.Get, audioPath, "bytes=-4");
        Assert.Equal(Audio[^4..], await suffix.Content.ReadAsByteArrayAsync());
        using var open = await artist.MediaAsync(HttpMethod.Get, audioPath, "bytes=4-");
        Assert.Equal(Audio[4..], await open.Content.ReadAsByteArrayAsync());
        using var invalid = await artist.MediaAsync(HttpMethod.Get, audioPath, "bytes=9999-");
        Assert.Equal(HttpStatusCode.RequestedRangeNotSatisfiable, invalid.StatusCode);
        Assert.Equal($"bytes */{Audio.Length}", invalid.Content.Headers.ContentRange?.ToString());
        Assert.Empty(await invalid.Content.ReadAsByteArrayAsync());
        using var multiple = await artist.MediaAsync(HttpMethod.Get, audioPath, "bytes=0-1,2-3");
        Assert.Equal(HttpStatusCode.OK, multiple.StatusCode);
        using var condition = await artist.MediaAsync(HttpMethod.Get, audioPath, "bytes=0-1", ifRange: true);
        Assert.Equal(HttpStatusCode.OK, condition.StatusCode);
        using var head = await artist.MediaAsync(HttpMethod.Head, audioPath, "bytes=3-9");
        Assert.Equal(HttpStatusCode.OK, head.StatusCode);
        Assert.Equal(Audio.Length, head.Content.Headers.ContentLength);
        Assert.Empty(await head.Content.ReadAsByteArrayAsync());
        using var options = await artist.MediaAsync(HttpMethod.Options, audioPath);
        Assert.Equal(HttpStatusCode.NotFound, options.StatusCode);

        var traceId = Assert.Single(created.Headers.GetValues("X-AF-Operation-Id"));
        var tracePath = "/api/inspector/traces/" + traceId;
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.Http.GetAsync(tracePath)).StatusCode);
        foreach (var unauthorised in new[] { sameAccount, other, admin })
            Assert.Equal(HttpStatusCode.NotFound, (await unauthorised.Http.GetAsync(tracePath)).StatusCode);
        using var trace = await artist.Http.GetAsync(tracePath);
        trace.EnsureSuccessStatusCode();
        Assert.True(trace.Headers.CacheControl?.NoStore);
        var projection = await trace.Content.ReadFromJsonAsync<JsonElement>();
        var events = projection.GetProperty("events").EnumerateArray().ToArray();
        Assert.Equal(new[] { "stream_started", "stream_completed", "sha256_finalized", "metadata_committed" },
            events.Select(row => row.GetProperty("stage").GetString()).ToArray());
        Assert.Equal(Audio.Length, events[1].GetProperty("metrics").GetProperty("fileBytes").GetInt32());
        Assert.All(events, row => Assert.Equal(row.GetProperty("stage").GetString() == "stream_completed" ? 8 : 7,
            row.EnumerateObject().Count()));

        using var second = await artist.UploadAsync(new MemoryStream(Audio), "Second.mp3", "İz 2");
        second.EnsureSuccessStatusCode();
        var owned = await artist.Http.GetFromJsonAsync<JsonElement>("/api/demos?sort=title&page=1&pageSize=1&status=pending");
        Assert.Equal(2, owned.GetProperty("total").GetInt32());
        Assert.Equal("İz 2", owned.GetProperty("items")[0].GetProperty("title").GetString());
        var empty = await other.Http.GetFromJsonAsync<JsonElement>("/api/demos");
        Assert.Equal(0, empty.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await artist.Http.GetAsync("/api/demos?page=0")).StatusCode);
        var search = await admin.Http.GetFromJsonAsync<JsonElement>("/api/admin/demos?q=100%25_literal");
        Assert.Contains(search.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetString() == id);
        Assert.All(search.GetProperty("items").EnumerateArray(), item => Assert.Contains("100%_literal", item.GetProperty("title").GetString()));

        var review = "/api/admin/demos/" + id + "/status";
        Assert.Equal(HttpStatusCode.Forbidden, (await artist.SendAsync(HttpMethod.Patch, review, JsonContent.Create(new { status = "accepted" }))).StatusCode);
        var revisions = await Task.WhenAll(admin.SendAsync(HttpMethod.Patch, review, JsonContent.Create(new { status = "accepted", statusNote = "Accepted fixture" })),
            admin.SendAsync(HttpMethod.Patch, review, JsonContent.Create(new { status = "rejected", statusNote = "Rejected fixture" })));
        foreach (var response in revisions) { using (response) response.EnsureSuccessStatusCode(); }
        var updated = await db.DemoSubmissions.AsNoTracking().SingleAsync(item => item.Id == id);
        Assert.Equal(3, updated.Revision);
        Assert.True(updated.UpdatedAt >= stored.UpdatedAt);
        Assert.Equal(updated.Status == "accepted" ? "Accepted fixture" : "Rejected fixture", updated.StatusNote);
        using var cleared = await admin.SendAsync(HttpMethod.Patch, review, JsonContent.Create(new { status = "pending" }));
        Assert.Equal(JsonValueKind.Null, (await cleared.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("statusNote").ValueKind);

        using var logout = await artist.SendAsync(HttpMethod.Post, "/api/auth/logout");
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        await artist.LoginAsync(email);
        Assert.Equal(HttpStatusCode.NotFound, (await artist.Http.GetAsync(tracePath)).StatusCode);
    }

    [Fact]
    public async Task StreamedLimitIsInclusiveAndDoesNotCountMultipartBytes()
    {
        using var artist = new Client();
        var email = UniqueEmail();
        await artist.RegisterAsync(email);
        await artist.LoginAsync(email);
        using var exact = await artist.UploadAsync(Size(MediaUpload.FileLimit), "Boundary.mp3", "Boundary");
        Assert.Equal(HttpStatusCode.Created, exact.StatusCode);
        var dto = await exact.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(MediaUpload.FileLimit, dto.GetProperty("file").GetProperty("sizeBytes").GetInt32());
        using var oversized = await artist.UploadAsync(Size(100_000_001), "Boundary.mp3", "Over boundary");
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, oversized.StatusCode);
        Assert.Equal("upload.too_large", (await oversized.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        var list = await artist.Http.GetFromJsonAsync<JsonElement>("/api/demos");
        Assert.Equal(1, list.GetProperty("total").GetInt32());
    }

    private static Stream Size(long size)
    {
        var name = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var stream = new FileStream(name, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536,
            FileOptions.DeleteOnClose | FileOptions.Asynchronous);
        stream.SetLength(size);
        stream.Write("ID3"u8);
        stream.Position = 0;
        return stream;
    }

    private static string UniqueEmail() => Guid.NewGuid().ToString("N") + "@example.invalid";

    private static async Task ProvisionAdminAsync(string email)
    {
        using var services = FoundationFixture.Services();
        await using var scope = services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        if (await users.FindByEmailAsync(email) is not null) return;
        var state = scope.ServiceProvider.GetRequiredService<AuthState>();
        Assert.True(await state.RegisterAsync("Media browser reviewer", email, Password, CancellationToken.None));
        var user = (await users.FindByEmailAsync(email))!;
        Assert.True((await users.RemoveFromRoleAsync(user, "artist")).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, "admin")).Succeeded);
    }

    private sealed class Client : IDisposable
    {
        internal HttpClient Http { get; }

        internal Client()
        {
            using var baseClient = FoundationFixture.Http();
            Http = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer(), AllowAutoRedirect = false })
                { BaseAddress = baseClient.BaseAddress, Timeout = TimeSpan.FromSeconds(90) };
        }
        internal async Task RegisterAsync(string email)
        {
            using var response = await SendAsync(HttpMethod.Post, "/api/auth/register",
                JsonContent.Create(new { email, password = Password, displayName = "Upload artist fixture" }));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }
        internal async Task LoginAsync(string email)
        {
            using var response = await SendAsync(HttpMethod.Post, "/api/auth/login", JsonContent.Create(new { email, password = Password }));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        internal async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, HttpContent? content = null)
        {
            var pair = await Http.GetFromJsonAsync<JsonElement>("/api/csrf");
            using var request = new HttpRequestMessage(method, path) { Content = content };
            request.Headers.Add("X-CSRF-TOKEN", pair.GetProperty("token").GetString());
            return await Http.SendAsync(request);
        }
        internal async Task<HttpResponseMessage> UploadAsync(Stream file, string name, string title)
        {
            using var parts = new MultipartFormDataContent();
            parts.Add(new StringContent(title), "title");
            parts.Add(new StringContent("rock"), "genre");
            var part = new StreamContent(file);
            part.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            parts.Add(part, "file", name);
            return await SendAsync(HttpMethod.Post, "/api/demos", parts);
        }
        internal async Task<HttpResponseMessage> MediaAsync(HttpMethod method, string path, string? range = null, bool ifRange = false)
        {
            using var request = new HttpRequestMessage(method, path);
            if (range is not null) request.Headers.TryAddWithoutValidation("Range", range);
            if (ifRange) request.Headers.TryAddWithoutValidation("If-Range", "\"synthetic\"");
            return await Http.SendAsync(request);
        }
        public void Dispose() => Http.Dispose();
    }
}
