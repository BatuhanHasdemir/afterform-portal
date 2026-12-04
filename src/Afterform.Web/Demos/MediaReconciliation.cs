using System.Collections.Concurrent;
using Afterform.Web.Data;
using Afterform.Web.Storage;
using Microsoft.EntityFrameworkCore;

namespace Afterform.Web.Demos;

// The Local configuration has one writer per media volume. An upload holds its lease through the database write.
internal sealed class MediaReconciliation(PrivateStorage storage, IServiceScopeFactory scopes, ILogger<MediaReconciliation> log)
    : BackgroundService
{
    private readonly ConcurrentDictionary<string, byte> active = new(StringComparer.Ordinal);

    internal IDisposable Track(string key)
    {
        if (!active.TryAdd(key, 0)) throw new InvalidOperationException("Duplicate storage key.");
        return new Lease(active, key);
    }

    internal void RemoveStaging(string path)
    {
        try { File.Delete(path); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { log.LogWarning("Private staging cleanup deferred."); }
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                await ReconcileAsync(ct);
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            { log.LogWarning("Private media reconciliation deferred."); }
        } while (await timer.WaitForNextTickAsync(ct));
    }

    internal async Task ReconcileAsync(CancellationToken ct)
    {
        await Sweep(storage.Staging, true, ct);
        await Sweep(storage.Files, false, ct);
    }

    private async Task Sweep(string directory, bool staging, CancellationToken ct)
    {
        var cutoff = DateTime.UtcNow.AddHours(-1);
        var visited = 0;
        foreach (var file in Directory.EnumerateFiles(directory))
        {
            ct.ThrowIfCancellationRequested();
            if (++visited % 64 == 0) await Task.Delay(100, ct);
            var name = Path.GetFileName(file);
            var suffix = staging ? ".part" : "";
            if (!name.EndsWith(suffix, StringComparison.Ordinal)) continue;
            var key = name[..(name.Length - suffix.Length)];
            if (!Guid.TryParseExact(key, "D", out var id) || id.ToString("D") != key || active.ContainsKey(key)
                || File.GetLastWriteTimeUtc(file) >= cutoff || File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint))
                continue;
            if (!staging)
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
                if (await db.DemoSubmissions.AnyAsync(demo => demo.StorageKey == key, ct)) continue;
            }
            RemoveStaging(file);
        }
    }

    private sealed class Lease(ConcurrentDictionary<string, byte> registry, string key) : IDisposable
    {
        public void Dispose() => registry.TryRemove(key, out _);
    }
}
