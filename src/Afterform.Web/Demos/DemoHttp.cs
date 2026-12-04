using System.Data;
using System.Text.Json;
using Afterform.Web.Auth;
using Afterform.Web.Data;
using Afterform.Web.Http;
using Microsoft.EntityFrameworkCore;

namespace Afterform.Web.Demos;

internal static class DemoHttp
{
    internal static readonly string[] Genres = ["electronic", "hiphop", "pop", "rock", "ambient", "jazz", "experimental", "other"];
    private static readonly string[] Statuses = ["pending", "in_review", "accepted", "rejected"];
    private static readonly string[] ReadMethods = ["GET", "HEAD"];

    internal static IResult Error(int status, string code) => Results.Json(new { code }, statusCode: status);
    internal static IResult Invalid(Dictionary<string, string[]> fields) =>
        Results.Json(new { code = "validation.failed", fields }, statusCode: 400);
    internal static IResult Missing() => Error(404, "demo.not_found");
    internal static bool IsCanonicalId(string id) =>
        id.Length == 36 && Guid.TryParseExact(id, "D", out var parsed) && parsed.ToString("D") == id;

    internal static void Map(WebApplication app)
    {
        var artist = app.MapGroup("/api/demos").AddEndpointFilter(Access("artist"));
        artist.MapMethods("", ReadMethods, (HttpContext ctx, PortalDbContext db) => List(ctx, db, false));
        artist.MapPost("", MediaUpload.Receive).WithMetadata(new RequestBodyAfterAuthorization());
        var detail = app.MapGroup("/api/demos").AddEndpointFilter(Access(null));
        detail.MapMethods("/{id}", ReadMethods, (string id, HttpContext ctx, PortalDbContext db) => Detail(id, ctx, db, false));
        detail.MapMethods("/{id}/audio", ReadMethods, MediaAudio.Read);
        var admin = app.MapGroup("/api/admin/demos").AddEndpointFilter(Access("admin"));
        admin.MapMethods("", ReadMethods, (HttpContext ctx, PortalDbContext db) => List(ctx, db, true));
        admin.MapMethods("/{id}", ReadMethods, (string id, HttpContext ctx, PortalDbContext db) => Detail(id, ctx, db, true));
        admin.MapPatch("/{id}/status", Review).WithMetadata(new RequestBodyAfterAuthorization());
        app.MapMethods("/api/inspector/traces/{id}", ReadMethods, UploadTraces.Read).AddEndpointFilter(Access(null));
    }

    private static Func<EndpointFilterInvocationContext, EndpointFilterDelegate, ValueTask<object?>> Access(string? role) =>
        async (invocation, next) =>
        {
            var session = invocation.HttpContext.Features.Get<CurrentSession>();
            if (session is null) return Error(401, "auth.unauthenticated");
            if (role is not null && session.Role != role) return Error(403, "auth.forbidden");
            return await next(invocation);
        };

    internal static IQueryable<DemoSubmission> Visible(HttpContext context, PortalDbContext db)
    {
        var session = context.Features.Get<CurrentSession>()!;
        var demos = db.DemoSubmissions.AsNoTracking();
        return session.Role == "admin" ? demos : demos.Where(demo => demo.OwnerId == session.User.Id);
    }

    internal static Dictionary<string, object?> Dto(DemoSubmission demo, string? artist = null)
    {
        var dto = new Dictionary<string, object?>
        {
            ["id"] = demo.Id, ["title"] = demo.Title, ["genre"] = demo.Genre, ["note"] = demo.Note,
            ["status"] = demo.Status, ["statusNote"] = demo.StatusNote,
            ["createdAt"] = DateTime.SpecifyKind(demo.CreatedAt, DateTimeKind.Utc),
            ["updatedAt"] = DateTime.SpecifyKind(demo.UpdatedAt, DateTimeKind.Utc),
            ["file"] = new { demo.OriginalName, demo.SizeBytes, demo.ContentType, sha256 = Convert.ToHexStringLower(demo.Sha256) }
        };
        if (artist is not null) dto["artist"] = new { id = demo.OwnerId, displayName = artist };
        return dto;
    }

    private static async Task<IResult> Detail(string id, HttpContext context, PortalDbContext db, bool admin)
    {
        if (!IsCanonicalId(id)) return Missing();
        var row = await (from demo in Visible(context, db)
                         join user in db.Users on demo.OwnerId equals user.Id
                         where demo.Id == id
                         select new { Demo = demo, user.DisplayName }).SingleOrDefaultAsync(context.RequestAborted);
        return row is null ? Missing() : Results.Json(Dto(row.Demo, admin ? row.DisplayName : null));
    }

    private static async Task<IResult> List(HttpContext context, PortalDbContext db, bool admin)
    {
        var errors = new Dictionary<string, string[]>();
        string? Read(string key)
        {
            var values = context.Request.Query[key];
            if (values.Count > 1) errors[key] = ["invalid_value"];
            return values.Count == 1 && values[0] != "" ? values[0] : null;
        }
        int Number(string key, int fallback, int max)
        {
            var raw = Read(key);
            if (raw is null) return fallback;
            if (raw.Length <= 6 && raw.All(char.IsAsciiDigit) && int.TryParse(raw, out var value) && value >= 1 && value <= max)
                return value;
            errors[key] = ["invalid_value"];
            return fallback;
        }

        var status = Read("status");
        var sort = Read("sort") ?? "newest";
        if (status is not null && !Statuses.Contains(status)) errors["status"] = ["invalid_value"];
        if (sort is not ("oldest" or "newest" or "updated" or "title")) errors["sort"] = ["invalid_value"];
        var page = Number("page", 1, 999999);
        var pageSize = Number("pageSize", 20, 100);
        var search = admin ? PortalText.TrimLikeEcmaScript(Read("q") ?? "") : "";
        if (errors.Count > 0) return Invalid(errors);
        var needle = PortalText.FoldSearch(search);
        var pattern = "%" + needle.Replace("!", "!!").Replace("%", "!%").Replace("_", "!_") + "%";

        var query = from demo in Visible(context, db)
                    join user in db.Users on demo.OwnerId equals user.Id
                    where (status == null || demo.Status == status) && (needle == ""
                        || EF.Functions.Like(demo.TitleSearch, pattern, "!")
                        || EF.Functions.Like(user.DisplayNameSearch, pattern, "!"))
                    select new { Demo = demo, user.DisplayName };
        var ct = context.RequestAborted;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var total = await query.CountAsync(ct);
        var ordered = sort switch
        {
            "title" => query.OrderBy(row => row.Demo.TitleSortKey),
            "updated" => query.OrderByDescending(row => row.Demo.UpdatedAt),
            "oldest" => query.OrderBy(row => row.Demo.CreatedAt),
            _ => query.OrderByDescending(row => row.Demo.CreatedAt)
        };
        var rows = await ordered.ThenBy(row => row.Demo.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        await transaction.CommitAsync(ct);
        return Results.Json(new { items = rows.Select(row => Dto(row.Demo, admin ? row.DisplayName : null)), total, page, pageSize });
    }

    private static async Task<IResult> Review(string id, HttpContext context, PortalDbContext db)
    {
        var input = await AuthInput.ReadAsync(context.Request);
        if (input is null) return Error(400, "validation.failed");
        var status = input.Text("status");
        if (status is null || !Statuses.Contains(status))
            input.Fields["status"] = [input.Property("status").ValueKind is JsonValueKind.Null or JsonValueKind.Undefined || status == ""
                ? "required" : "invalid_value"];
        var note = PortalText.TrimLikeEcmaScript(input.Text("statusNote") ?? "");
        if (input.Property("statusNote").ValueKind is not (JsonValueKind.String or JsonValueKind.Null or JsonValueKind.Undefined))
            input.Fields["statusNote"] = ["invalid_value"];
        else if (note.Length > 500) input.Fields["statusNote"] = ["too_long"];
        if (input.Fields.Count > 0) return Invalid(input.Fields);
        if (!IsCanonicalId(id)) return Missing();

        var ct = context.RequestAborted;
        for (var attempt = 0; ; attempt++)
        {
            var demo = await db.DemoSubmissions.SingleOrDefaultAsync(row => row.Id == id, ct);
            if (demo is null) return Missing();
            demo.Status = status!;
            demo.StatusNote = note.Length == 0 ? null : note;
            demo.Revision++;
            demo.UpdatedAt = DateTime.UtcNow;
            var artist = await db.Users.Where(user => user.Id == demo.OwnerId).Select(user => user.DisplayName).SingleAsync(ct);
            try
            {
                await db.SaveChangesAsync(ct);
                return Results.Json(Dto(demo, artist));
            }
            catch (DbUpdateConcurrencyException) when (attempt < 3) { db.ChangeTracker.Clear(); }
        }
    }
}
