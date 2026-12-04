using System.Text.Json;
using Afterform.Web.Auth;
using Afterform.Web.Data;
using Afterform.Web.Demos;
using Microsoft.AspNetCore.Http;

namespace Afterform.UnitTests;

public sealed class UploadTraceTests
{
    [Fact]
    public void ProjectionIsPrivateBoundedAndExpiresAtFiveMinutes()
    {
        var clock = new AdjustableClock();
        using var traces = new UploadTraces(clock);
        var user = new PortalUser { Id = Guid.NewGuid().ToString("D") };
        var session = new CurrentSession(user, new byte[32], "artist");
        var first = Publish(traces, session);
        var payload = traces.Find(first, session);
        Assert.NotNull(payload);
        Assert.True(JsonSerializer.SerializeToUtf8Bytes(payload.Snapshot).Length < 16384);
        Assert.Null(traces.Find(first, session with { Role = "admin" }));
        Assert.Null(traces.Find(first, session with { Digest = Enumerable.Repeat((byte)1, 32).ToArray() }));
        for (var i = 0; i < 5; i++) Publish(traces, session);
        Assert.Null(traces.Find(first, session));
        var last = Publish(traces, session);
        clock.Elapsed = TimeSpan.FromMinutes(5) - TimeSpan.FromMilliseconds(1);
        Assert.NotNull(traces.Find(last, session));
        clock.Elapsed = TimeSpan.FromMinutes(5);
        Assert.Null(traces.Find(last, session));
    }

    [Fact]
    public void OldestTraceIsEvictedAtProcessCapacity()
    {
        using var traces = new UploadTraces(new AdjustableClock());
        var session = new CurrentSession(new PortalUser(), new byte[32], "artist");
        var first = Publish(traces, session);
        for (var i = 1; i <= 100; i++)
            Publish(traces, session with { Digest = Enumerable.Repeat((byte)i, 32).ToArray() });
        Assert.Null(traces.Find(first, session));
    }

    private static string Publish(UploadTraces traces, CurrentSession session)
    {
        var context = new DefaultHttpContext();
        traces.Publish(context, session, new DemoSubmission { OwnerId = session.User.Id, SizeBytes = 17 });
        return Assert.Single(context.Response.Headers["X-AF-Operation-Id"])!;
    }

    private sealed class AdjustableClock : TimeProvider
    {
        internal TimeSpan Elapsed { get; set; }
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Elapsed.Ticks;
    }
}
