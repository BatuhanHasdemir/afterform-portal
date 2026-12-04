using System.Net.Http.Headers;
using Afterform.Web.Auth;
using Afterform.Web.Data;
using Afterform.Web.Demos;
using Afterform.Web.Storage;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Afterform.IntegrationTests;

public sealed class MediaFailureTests
{
    [Fact]
    public async Task FailedMetadataWriteLeavesNoVisibleDemoAndReconciliationChecksDurableOwnership()
    {
        await using var services = FoundationFixture.Services(interceptor: new FailedDemoWrite());
        await using var scope = services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var email = Guid.NewGuid().ToString("N") + "@example.invalid";
        var auth = scope.ServiceProvider.GetRequiredService<AuthState>();
        Assert.True(await auth.RegisterAsync("Media failure fixture", email, "synthetic media failure fixture", CancellationToken.None));
        var owner = await database.Users.AsNoTracking().SingleAsync(user => user.Email == email);
        var root = Path.Combine(Path.GetTempPath(), "media-failure-" + Guid.NewGuid().ToString("N"));
        var storage = new PrivateStorage(root, Path.Combine(root, "staging"), Path.Combine(root, "files"), Path.Combine(root, "keys"));
        Directory.CreateDirectory(storage.Staging);
        Directory.CreateDirectory(storage.Files);
        try
        {
            using var reconciliation = new MediaReconciliation(storage, services.GetRequiredService<IServiceScopeFactory>(),
                NullLogger<MediaReconciliation>.Instance);
            using var traces = new UploadTraces(TimeProvider.System);
            using var multi = new MultipartFormDataContent();
            multi.Add(new StringContent("Metadata failure"), "title");
            multi.Add(new StringContent("rock"), "genre");
            var audio = new ByteArrayContent("ID3\0failure fixture"u8.ToArray());
            audio.Headers.ContentType = new MediaTypeHeaderValue("audio/mpeg");
            multi.Add(audio, "file", "fixture.mp3");
            var context = new DefaultHttpContext();
            context.Features.Set(new CurrentSession(owner, new byte[32], "artist"));
            await using var body = await multi.ReadAsStreamAsync();
            context.Request.Body = body;
            context.Request.ContentType = multi.Headers.ContentType!.ToString();
            await Assert.ThrowsAsync<DbUpdateException>(() => MediaUpload.Receive(context, database, storage, reconciliation, traces));
            Assert.False(context.Response.Headers.ContainsKey("X-AF-Operation-Id"));
            Assert.Empty(Directory.EnumerateFiles(storage.Staging));
            var final = Assert.Single(Directory.EnumerateFiles(storage.Files));
            Assert.False(await database.DemoSubmissions.AsNoTracking().AnyAsync(demo => demo.OwnerId == owner.Id));

            var activeKey = Guid.NewGuid().ToString("D");
            var pending = Path.Combine(storage.Staging, activeKey + ".part");
            await File.WriteAllBytesAsync(pending, [1]);
            File.SetLastWriteTimeUtc(pending, DateTime.UtcNow.AddHours(-3));
            File.SetLastWriteTimeUtc(final, DateTime.UtcNow.AddHours(-3));
            using (reconciliation.Track(activeKey))
            {
                await reconciliation.ReconcileAsync(CancellationToken.None);
                Assert.True(File.Exists(pending));
                Assert.False(File.Exists(final));
            }
            await reconciliation.ReconcileAsync(CancellationToken.None);
            Assert.False(File.Exists(pending));
        }
        finally
        {
            foreach (var dir in new[] { storage.Staging, storage.Files })
            {
                foreach (var file in Directory.EnumerateFiles(dir)) File.Delete(file);
                Directory.Delete(dir);
            }
            Directory.Delete(root);
        }
    }

    private sealed class FailedDemoWrite : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context?.ChangeTracker.Entries<DemoSubmission>().Any(entry => entry.State == EntityState.Added) == true)
                throw new DbUpdateException("Synthetic failure before the demo row is committed.");
            return ValueTask.FromResult(result);
        }
    }
}
