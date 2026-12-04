using System.Text.RegularExpressions;
using Afterform.Web.Data;
using Afterform.Web.Storage;
using Microsoft.EntityFrameworkCore;

namespace Afterform.Web.Demos;

internal static partial class MediaAudio
{
    [GeneratedRegex(@"\Abytes=([0-9]*)-([0-9]*)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SingleRange();

    // null means the header should be ignored. A reversed result represents a valid but unsatisfiable range.
    internal static (long Start, long End)? Range(string header, long length)
    {
        var match = SingleRange().Match(header);
        if (!match.Success || match.Groups[1].Length + match.Groups[2].Length == 0) return null;
        static long Parse(string digits)
        {
            var significant = digits.TrimStart('0');
            return significant.Length == 0 ? 0 : long.TryParse(significant, out var number) ? number : long.MaxValue;
        }
        if (match.Groups[1].Length == 0)
            return (length - Math.Min(length, Parse(match.Groups[2].Value)), length - 1);
        var start = Parse(match.Groups[1].Value);
        var end = match.Groups[2].Length == 0 ? length - 1 : Math.Min(length - 1, Parse(match.Groups[2].Value));
        return (start, end);
    }

    internal static async Task<IResult> Read(string id, HttpContext context, PortalDbContext db, PrivateStorage storage)
    {
        if (!DemoHttp.IsCanonicalId(id)) return DemoHttp.Missing();
        var demo = await DemoHttp.Visible(context, db).SingleOrDefaultAsync(row => row.Id == id, context.RequestAborted);
        if (demo is null) return DemoHttp.Missing();
        if (!Guid.TryParseExact(demo.StorageKey, "D", out var key)) return DemoHttp.Error(500, "server.error");
        await using var file = new FileStream(Path.Combine(storage.Files, key.ToString("D")), FileMode.Open,
            FileAccess.Read, FileShare.Read, 65536, useAsync: true);
        if (file.Length != demo.SizeBytes) return DemoHttp.Error(500, "server.error");

        var response = context.Response;
        var head = HttpMethods.IsHead(context.Request.Method);
        var range = head || !string.IsNullOrEmpty(context.Request.Headers.IfRange)
            ? null : Range(context.Request.Headers.Range.ToString(), file.Length);
        var (start, end) = range ?? (0L, file.Length - 1);
        response.Headers.AcceptRanges = "bytes";
        response.Headers.CacheControl = "private, no-store";
        if (start > end)
        {
            response.Headers.ContentRange = $"bytes */{file.Length}";
            response.StatusCode = 416;
            response.ContentLength = 0;
            return Results.Empty;
        }
        if (range is not null)
        {
            response.StatusCode = 206;
            response.Headers.ContentRange = $"bytes {start}-{end}/{file.Length}";
        }

        response.ContentType = "audio/mpeg";
        response.ContentLength = end - start + 1;
        if (head) return Results.Empty;
        file.Position = start;
        var buffer = new byte[65536];
        for (var remaining = end - start + 1; remaining > 0;)
        {
            var count = await file.ReadAsync(buffer.AsMemory(0, (int)Math.Min(remaining, buffer.Length)), context.RequestAborted);
            if (count == 0) throw new EndOfStreamException();
            await response.Body.WriteAsync(buffer.AsMemory(0, count), context.RequestAborted);
            remaining -= count;
        }
        return Results.Empty;
    }
}
