using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Afterform.IntegrationTests;

public sealed class HostTests
{
    [Theory]
    [InlineData("/", "text/html")]
    [InlineData("/admin/", "text/html")]
    [InlineData("/portal/upload.html", "text/html")]
    [InlineData("/lab/", "text/html")]
    [InlineData("/lab/sha256.html", "text/html")]
    [InlineData("/js/lab/sha256.js", "text/javascript")]
    [InlineData("/css/base.css", "text/css")]
    [InlineData("/assets/favicon.svg", "image/svg+xml")]
    [InlineData("/assets/fonts/archivo/archivo-latin-wght-normal.woff2", "font/woff2")]
    public async Task ServesExistingStaticPathsOnOneOrigin(string path, string mediaType)
    {
        using var client = FoundationFixture.Http();
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(mediaType, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.NotEmpty(await response.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData("/missing-page")]
    [InlineData("/dev/outbox")]
    [InlineData("/dev/reset")]
    [InlineData("/var/afterform/media/files/private-fixture.bin")]
    [InlineData("/storage/files/private-fixture.bin")]
    [InlineData("/appsettings.json")]
    public async Task ReturnsHtml404ForMissingOrPrivatePaths(string path)
    {
        using var client = FoundationFixture.Http();
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("GET", "/api/missing")]
    [InlineData("GET", "/api/admin/unknown-operation")]
    [InlineData("OPTIONS", "/api/auth/login")]
    [InlineData("OPTIONS", "/api/missing")]
    public async Task ApiFallbackUsesJsonAndNeverSimulatesAnUnimplementedFeature(string method, string path)
    {
        using var client = FoundationFixture.Http();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("not_found", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task HealthIsHealthyAfterMigrationsAndDoesNotPublishDatabaseDetails()
    {
        using var client = FoundationFixture.Http();
        foreach (var path in new[] { "/health/live", "/health/ready" })
        {
            using var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Healthy", body.GetProperty("status").GetString());
            Assert.Single(body.EnumerateObject());
        }
    }

    [Fact]
    public async Task HeadSuppressesTheFallbackBody()
    {
        using var client = FoundationFixture.Http();
        using var request = new HttpRequestMessage(HttpMethod.Head, "/api/unknown");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
    }
}
