using System.Security.Cryptography;
using Afterform.Web.Auth;
using Afterform.Web.Data;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Afterform.Web.Demos;

internal sealed class UploadTraces : IDisposable
{
    private static readonly TimeSpan Retention = TimeSpan.FromMinutes(5);
    internal sealed record Entry(string Id, string Owner, string Session, string Demo, long Created, object Snapshot);
    private readonly List<Entry> entries = [];
    private readonly object gate = new();
    private readonly TimeProvider clock;
    private readonly ITimer timer;
    private bool disposed;

    public UploadTraces(TimeProvider clock)
    {
        this.clock = clock;
        timer = clock.CreateTimer(_ =>
        {
            lock (gate)
            {
                if (!disposed) PurgeExpired();
            }
        }, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    private void PurgeExpired()
    {
        var now = clock.GetTimestamp();
        entries.RemoveAll(entry => clock.GetElapsedTime(entry.Created, now) >= Retention);
        var delay = entries.Count == 0 ? Timeout.InfiniteTimeSpan : Retention - clock.GetElapsedTime(entries[0].Created, now);
        timer.Change(delay, Timeout.InfiniteTimeSpan);
    }

    internal void Publish(HttpContext context, CurrentSession session, DemoSubmission demo)
    {
        try
        {
            var id = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(16));
            var issuer = Convert.ToHexString(session.Digest);
            string[] stages = ["stream_started", "stream_completed", "sha256_finalized", "metadata_committed"];
            // Only a successful metadata write reaches this method. All four boundaries already occurred.
            var events = stages.Select((stage, index) =>
            {
                var item = new Dictionary<string, object>
                {
                    ["schemaVersion"] = 1, ["operationId"] = id, ["sequence"] = index, ["operation"] = "upload",
                    ["source"] = "server", ["stage"] = stage, ["state"] = index == 0 ? "started" : "completed"
                };
                if (index == 1) item["metrics"] = new { fileBytes = demo.SizeBytes };
                return item;
            }).ToArray();
            var snapshot = new { schemaVersion = 1, events };
            lock (gate)
            {
                if (disposed) return;
                PurgeExpired();
                if (entries.Count(entry => entry.Session == issuer) >= 5)
                    entries.RemoveAt(entries.FindIndex(entry => entry.Session == issuer));
                if (entries.Count >= 100) entries.RemoveAt(0);
                entries.Add(new(id, session.User.Id, issuer, demo.Id, clock.GetTimestamp(), snapshot));
                PurgeExpired();
            }
            context.Response.Headers["X-AF-Operation-Id"] = id;
        }
        catch (Exception)
        {
            // An optional projection cannot change a committed upload outcome.
        }
    }

    internal Entry? Find(string id, CurrentSession session)
    {
        if (session.Role != "artist") return null;
        var issuer = Convert.ToHexString(session.Digest);
        lock (gate)
        {
            if (disposed) return null;
            PurgeExpired();
            return entries.Find(candidate => candidate.Id == id && candidate.Owner == session.User.Id
                && candidate.Session == issuer);
        }
    }

    internal static async Task<IResult> Read(string id, HttpContext context, PortalDbContext db, UploadTraces traces)
    {
        var session = context.Features.Get<CurrentSession>()!;
        var entry = traces.Find(id, session);
        if (entry is null) return DemoHttp.Error(404, "not_found");
        var now = traces.clock.GetUtcNow().UtcDateTime;
        var permitted = await (from active in db.ActiveSessions
                               join user in db.Users on active.UserId equals user.Id
                               join demo in db.DemoSubmissions on user.Id equals demo.OwnerId
                               where active.SessionKeyDigest == session.Digest && active.UserId == entry.Owner
                                   && active.CredentialVersion == user.CredentialVersion
                                   && active.IdleExpiresAt > now && active.AbsoluteExpiresAt > now && demo.Id == entry.Demo
                               select demo.Id).AnyAsync(context.RequestAborted);
        if (!permitted) return DemoHttp.Error(404, "not_found");
        lock (traces.gate)
        {
            return traces.entries.Contains(entry) && traces.clock.GetElapsedTime(entry.Created) < Retention
                ? Results.Json(entry.Snapshot) : DemoHttp.Error(404, "not_found");
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            entries.Clear();
            timer.Dispose();
        }
    }
}
