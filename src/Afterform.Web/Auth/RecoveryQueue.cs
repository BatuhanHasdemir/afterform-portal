using System.Text.Json;
using System.Threading.Channels;
using Afterform.Web.Data;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Afterform.Web.Auth;

internal sealed record RecoveryConfiguration(Uri? PublicOrigin, string? LocalSink)
{
    internal static RecoveryConfiguration Read(IConfiguration config, bool local, string webRoot)
    {
        var value = config["Security:PublicOrigin"];
        var sink = config["Security:LocalRecoverySink"];
        if (sink is null && value is null)
            return new(null, null);
        if (!Uri.TryCreate(value, UriKind.Absolute, out var origin)
            || (local ? !origin.IsLoopback || origin.Scheme is not ("http" or "https") : origin.Scheme != "https")
            || !string.IsNullOrEmpty(origin.UserInfo) || origin.PathAndQuery != "/" || origin.Fragment.Length != 0)
            throw new FoundationConfigurationException("Security public origin is invalid.");
        if (sink is not null)
        {
            if (!local || !Path.IsPathFullyQualified(sink))
                throw new FoundationConfigurationException("The private recovery sink requires the Local profile.");
            sink = Path.TrimEndingDirectorySeparator(Path.GetFullPath(sink));
            var separate = new[] { webRoot, config["Storage:RootPath"], config["Storage:DataProtectionKeysPath"] };
            if (separate.OfType<string>().Any(path => Storage.PrivateStorage.Overlaps(path, sink)))
                throw new FoundationConfigurationException("The recovery sink needs a separate private directory.");
            Storage.PrivateStorage.RejectLinkedAncestors(sink);
            Directory.CreateDirectory(sink);
        }
        return new(origin, sink);
    }
}

internal sealed class RecoveryQueue
{
    private readonly Channel<string> queue = Channel.CreateBounded<string>(new BoundedChannelOptions(128)
    {
        SingleReader = true,
        FullMode = BoundedChannelFullMode.Wait
    });

    internal void Enqueue(string address) => _ = queue.Writer.TryWrite(address);
    internal IAsyncEnumerable<string> Read(CancellationToken cancellation) => queue.Reader.ReadAllAsync(cancellation);
}

internal sealed class RecoveryWorker(RecoveryQueue queue, IServiceScopeFactory scopes, RecoveryConfiguration config,
    TimeProvider clock, ILogger<RecoveryWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(DeliverAsync(stoppingToken), ExpireAsync(stoppingToken));

    private async Task DeliverAsync(CancellationToken cancellation)
    {
        await foreach (var email in queue.Read(cancellation))
        {
            if (config.LocalSink is null)
                continue;

            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var state = scope.ServiceProvider.GetRequiredService<AuthState>();
                if (await state.CreateRecoveryAsync(email, cancellation) is { } delivery)
                    await WriteLocalAsync(delivery, cancellation);
            }
            catch (Exception error) when (!cancellation.IsCancellationRequested)
            {
                logger.LogWarning("Recovery delivery failed ({FaultType}).", error.GetType().Name);
            }
        }
    }

    private async Task WriteLocalAsync(RecoveryDelivery delivery, CancellationToken cancellation)
    {
        PruneLocal(reserve: 1);
        var link = new Uri(config.PublicOrigin!, QueryHelpers.AddQueryString("/reset-password.html",
            new Dictionary<string, string?> { ["email"] = delivery.Email, ["token"] = delivery.Token }));
        var filename = Path.Combine(config.LocalSink!, clock.GetUtcNow().ToUnixTimeMilliseconds() + "-"
            + Guid.NewGuid().ToString("N"));
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        var temporary = filename + ".pending";
        try
        {
            await using (var stream = new FileStream(temporary, options))
                await JsonSerializer.SerializeAsync(stream,
                    new { to = delivery.Email, link = link.AbsoluteUri, expiresAt = delivery.ExpiresAt },
                    cancellationToken: cancellation);
            File.Move(temporary, filename + ".mail.json");
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private async Task ExpireAsync(CancellationToken cancellation)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5), clock);
        while (await timer.WaitForNextTickAsync(cancellation))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
                var now = clock.GetUtcNow().UtcDateTime;
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM ActiveSessions WHERE IdleExpiresAt <= {now} ORDER BY IdleExpiresAt LIMIT 5000", cancellation);
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM RecoveryTokens WHERE ExpiresAt <= {now} ORDER BY ExpiresAt LIMIT 5000", cancellation);
                PruneLocal(reserve: 0);
            }
            catch (Exception error) when (!cancellation.IsCancellationRequested)
            {
                logger.LogWarning("Security state cleanup failed ({FaultType}).", error.GetType().Name);
            }
        }
    }

    private void PruneLocal(int reserve)
    {
        if (config.LocalSink is null)
            return;
        var cutoff = clock.GetUtcNow().AddHours(-1).ToUnixTimeMilliseconds();
        var entries = new DirectoryInfo(config.LocalSink).EnumerateFiles("*.mail.json")
            .OrderByDescending(file => file.Name, StringComparer.Ordinal).ToArray();
        foreach (var (file, index) in entries.Select((file, index) => (file, index)))
            if (index >= 128 - reserve
                || (long.TryParse(file.Name.Split('-', 2)[0], out var created) && created <= cutoff))
                file.Delete();
        foreach (var file in new DirectoryInfo(config.LocalSink).EnumerateFiles("*.pending"))
            if (file.LastWriteTimeUtc <= clock.GetUtcNow().UtcDateTime.AddHours(-1))
                file.Delete();
    }
}
