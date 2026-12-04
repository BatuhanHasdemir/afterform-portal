using System.Security.Cryptography;
using System.Text;
using Afterform.Web.Auth;
using Afterform.Web.Data;
using Afterform.Web.Storage;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace Afterform.Web.Demos;

internal static class MediaUpload
{
    internal const int FileLimit = 100_000_000;
    private const int TransportLimit = 101_000_000;
    private static readonly UTF8Encoding Utf8 = new(false, true);

    internal static async Task<IResult> Receive(HttpContext context, PortalDbContext db,
        PrivateStorage storage, MediaReconciliation reconciliation, UploadTraces traces)
    {
        var request = context.Request;
        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var type) ||
            !string.Equals(type.MediaType.Value, "multipart/form-data", StringComparison.OrdinalIgnoreCase))
            return DemoHttp.Error(400, "validation.failed");
        var boundary = HeaderUtilities.RemoveQuotes(type.Boundary).Value;
        if (string.IsNullOrEmpty(boundary) || boundary.Length > 70)
            return DemoHttp.Error(400, "validation.failed");
        if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
            limit.MaxRequestBodySize = TransportLimit;

        var session = context.Features.Get<CurrentSession>()!;
        var demo = new DemoSubmission { OwnerId = session.User.Id };
        var staging = Path.Combine(storage.Staging, demo.StorageKey + ".part");
        var reader = new MultipartReader(boundary, request.Body);
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        var header = new byte[3];
        var partCount = 0;
        var validFilename = false;
        var staged = false;
        var ct = context.RequestAborted;
        using var lease = reconciliation.Track(demo.StorageKey);
        try
        {
            while (await ReadSection(reader, ct) is { } part)
            {
                if (++partCount > 10 || !ContentDispositionHeaderValue.TryParse(part.ContentDisposition, out var disposition)
                    || !string.Equals(disposition.DispositionType.Value, "form-data", StringComparison.OrdinalIgnoreCase))
                    return DemoHttp.Error(400, "validation.failed");
                var key = HeaderUtilities.RemoveQuotes(disposition.Name).Value ?? "";
                if (disposition.FileName.HasValue || disposition.FileNameStar.HasValue)
                {
                    if (key != "file" || staged) return DemoHttp.Error(400, "validation.failed");
                    var original = disposition.FileNameStar.HasValue ? disposition.FileNameStar.Value
                        : HeaderUtilities.RemoveQuotes(disposition.FileName).Value;
                    demo.OriginalName = LimitBasename(Basename(original ?? ""));
                    validFilename = demo.OriginalName.Length > 4
                        && demo.OriginalName.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase);
                    await using var file = new FileStream(staging, FileMode.CreateNew, FileAccess.Write,
                        FileShare.None, 65536, useAsync: true);
                    staged = true;
                    using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    var buffer = new byte[65536];
                    int count;
                    while ((count = await ReadBytes(part.Body, buffer, false, ct)) > 0)
                    {
                        if (demo.SizeBytes + count > FileLimit) return DemoHttp.Error(413, "upload.too_large");
                        if (demo.SizeBytes < header.Length)
                            Array.Copy(buffer, 0, header, (int)demo.SizeBytes, Math.Min(count, header.Length - (int)demo.SizeBytes));
                        await file.WriteAsync(buffer.AsMemory(0, count), ct);
                        hash.AppendData(buffer, 0, count);
                        demo.SizeBytes += count;
                    }
                    file.Flush(flushToDisk: true);
                    demo.Sha256 = hash.GetHashAndReset();
                }
                else
                {
                    var buffer = new byte[16385];
                    var count = await ReadBytes(part.Body, buffer, true, ct);
                    if (count == buffer.Length || !fields.TryAdd(key, Utf8.GetString(buffer, 0, count)))
                        return DemoHttp.Error(400, "validation.failed");
                }
            }

            demo.Title = PortalText.TrimLikeEcmaScript(fields.GetValueOrDefault("title", ""));
            demo.Genre = fields.GetValueOrDefault("genre", "");
            demo.Note = PortalText.TrimLikeEcmaScript(fields.GetValueOrDefault("note", ""));
            var errors = new Dictionary<string, string[]>();
            if (demo.Title.Length == 0) errors["title"] = ["required"];
            else if (demo.Title.Length > 120) errors["title"] = ["too_long"];
            if (!DemoHttp.Genres.Contains(demo.Genre)) errors["genre"] = [demo.Genre.Length == 0 ? "required" : "invalid_value"];
            if (demo.Note.Length > 1000) errors["note"] = ["too_long"];
            if (demo.SizeBytes == 0) errors["file"] = ["required"];
            if (errors.Count > 0) return DemoHttp.Invalid(errors);
            if (demo.SizeBytes < 3 || !IsMp3(header) || !validFilename)
                return DemoHttp.Error(415, "upload.unsupported_type");

            demo.TitleSearch = PortalText.FoldSearch(demo.Title);
            demo.TitleSortKey = PortalText.TitleKey(demo.Title);
            demo.CreatedAt = demo.UpdatedAt = DateTime.UtcNow;
            ct.ThrowIfCancellationRequested();
            File.Move(staging, Path.Combine(storage.Files, demo.StorageKey));
            staged = false;
            db.DemoSubmissions.Add(demo);
            // A lost commit acknowledgement is ambiguous. Reconciliation checks durable state before removal.
            await db.SaveChangesAsync(ct);
            traces.Publish(context, session, demo);
            return Results.Created("/api/demos/" + demo.Id, DemoHttp.Dto(demo));
        }
        catch (InvalidDataException) { return DemoHttp.Error(400, "validation.failed"); }
        catch (DecoderFallbackException) { return DemoHttp.Error(400, "validation.failed"); }
        catch (BadHttpRequestException error)
        {
            ct.ThrowIfCancellationRequested();
            return error.StatusCode == 413 ? DemoHttp.Error(413, "upload.too_large") : DemoHttp.Error(400, "validation.failed");
        }
        finally
        {
            if (staged) reconciliation.RemoveStaging(staging);
        }
    }

    internal static string Basename(string name)
    {
        var slash = Math.Max(name.LastIndexOf('/'), name.LastIndexOf('\\'));
        return PortalText.TrimLikeEcmaScript(string.Concat(name[(slash + 1)..].Where(character => !char.IsControl(character))));
    }

    internal static string LimitBasename(string name) =>
        name.Length <= 255 ? name : name[..(char.IsHighSurrogate(name[254]) ? 254 : 255)];

    internal static bool IsMp3(ReadOnlySpan<byte> head) => head.Length >= 3 &&
        (head.StartsWith("ID3"u8) || head[0] == 0xff && (head[1] & 0xe0) == 0xe0 && ((head[1] >> 3) & 3) != 1
         && ((head[1] >> 1) & 3) == 1 && (head[2] >> 4) != 15 && ((head[2] >> 2) & 3) != 3);

    private static async Task<MultipartSection?> ReadSection(MultipartReader reader, CancellationToken ct)
    {
        try { return await reader.ReadNextSectionAsync(ct); }
        catch (IOException error) when (error is not BadHttpRequestException)
        {
            ct.ThrowIfCancellationRequested();
            throw new InvalidDataException("Incomplete multipart request.", error);
        }
    }

    private static async ValueTask<int> ReadBytes(Stream stream, Memory<byte> buffer, bool fill, CancellationToken ct)
    {
        try
        {
            return fill ? await stream.ReadAtLeastAsync(buffer, buffer.Length, false, ct)
                : await stream.ReadAsync(buffer, ct);
        }
        catch (IOException error) when (error is not BadHttpRequestException)
        {
            ct.ThrowIfCancellationRequested();
            throw new InvalidDataException("Incomplete multipart section.", error);
        }
    }
}
