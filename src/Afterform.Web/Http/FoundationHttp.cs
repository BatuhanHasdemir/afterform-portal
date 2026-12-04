using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Afterform.Web.Http;

internal sealed class FoundationHttp(RequestDelegate next, ILogger<FoundationHttp> logger)
{
    private const string Csp = "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data: blob:; "
        + "media-src 'self' blob:; font-src 'self'; connect-src 'self'; object-src 'none'; "
        + "base-uri 'none'; form-action 'self'; frame-ancestors 'none'";

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["Content-Security-Policy"] = Csp;
            headers["Referrer-Policy"] = "no-referrer";
            headers["X-Content-Type-Options"] = "nosniff";
            if (IsApi(context) || context.Request.Path.StartsWithSegments("/health"))
            {
                // Audio explicitly opts into the private variant. Auth cookie handlers can set different defaults.
                headers.CacheControl = headers.CacheControl.ToString() == "private, no-store"
                    ? "private, no-store" : "no-store";
            }
            return Task.CompletedTask;
        });

        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            context.Abort();
        }
        catch (Exception error)
        {
            logger.LogError("Application request failed ({FaultType}).", error.GetType().Name);
            if (context.Response.HasStarted)
            {
                context.Abort();
                return;
            }

            context.Response.Clear();
            context.Response.StatusCode = 500;
            if (IsApi(context))
                await context.Response.WriteAsJsonAsync(new { code = "server.error" });
            else
                await context.Response.WriteAsync("Server error");
        }
    }

    public static StaticFileOptions StaticOptions()
    {
        var contentTypes = new FileExtensionContentTypeProvider();
        contentTypes.Mappings[".js"] = "text/javascript";
        contentTypes.Mappings[".avif"] = "image/avif";
        contentTypes.Mappings[".woff2"] = "font/woff2";
        return new StaticFileOptions
        {
            ContentTypeProvider = contentTypes,
            OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-cache"
        };
    }

    public static Task WriteHealth(HttpContext context, HealthReport report) =>
        context.Response.WriteAsJsonAsync(new { status = report.Status.ToString() });

    public static async Task NotFound(HttpContext context)
    {
        context.Response.StatusCode = 404;
        var head = HttpMethods.IsHead(context.Request.Method);
        if (IsApi(context))
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            if (!head) await context.Response.WriteAsJsonAsync(new { code = "not_found" });
            return;
        }

        var page = Path.Combine(context.RequestServices.GetRequiredService<IWebHostEnvironment>().WebRootPath, "404.html");
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.ContentLength = new FileInfo(page).Length;
        if (!head) await context.Response.SendFileAsync(page, context.RequestAborted);
    }

    private static bool IsApi(HttpContext context) => context.Request.Path.StartsWithSegments("/api");
}
