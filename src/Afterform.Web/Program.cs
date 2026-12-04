using Afterform.Web.Auth;
using Afterform.Web.Demos;
using Afterform.Web.Data;
using Afterform.Web.Http;
using Afterform.Web.Storage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;

namespace Afterform.Web;

public partial class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            if (args is ["probe"])
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
                using var response = await client.GetAsync("http://127.0.0.1:8080/health/ready");
                return response.IsSuccessStatusCode ? 0 : 1;
            }
            var migrate = args is ["migrate"];
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = migrate ? [] : args,
                ContentRootPath = AppContext.BaseDirectory,
                WebRootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot")
            });
            builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
            builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database", LogLevel.None);

            var connection = DatabaseConnection.Read(builder.Configuration, builder.Environment.IsEnvironment("Local"));
            builder.Services.AddPortalPersistence(connection);

            if (migrate)
            {
                await using var migrationHost = builder.Build();
                await using var scope = migrationHost.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
                await db.Database.MigrateAsync();
                Console.WriteLine("Applied migrations: " + string.Join(", ", await db.Database.GetAppliedMigrationsAsync()));
                return 0;
            }

            var local = builder.Configuration.GetValue<bool>("Foundation:AllowLoopbackHttp");
            if (local && !builder.Environment.IsEnvironment("Local"))
                throw new FoundationConfigurationException("Loopback HTTP is limited to the Local profile.");

            if (!File.Exists(Path.Combine(builder.Environment.WebRootPath, "index.html")) ||
                !File.Exists(Path.Combine(builder.Environment.WebRootPath, "404.html")))
                throw new FoundationConfigurationException("The published frontend assets are missing.");

            var paths = PrivateStorage.Initialize(builder.Configuration, builder.Environment.WebRootPath);
            builder.Services.AddSingleton(paths);
            builder.Services.AddSingleton<UploadTraces>();
            builder.Services.AddSingleton<MediaReconciliation>();
            builder.Services.AddHostedService<MediaReconciliation>(services => services.GetRequiredService<MediaReconciliation>());
            builder.Services.AddAuthHttp(builder.Configuration, builder.Environment.IsEnvironment("Local"),
                builder.Environment.WebRootPath);
            builder.Services.AddDataProtection().SetApplicationName("Afterform")
                .PersistKeysToFileSystem(new DirectoryInfo(paths.Keys));
            builder.Services.AddHealthChecks().AddCheck<DatabaseReadinessCheck>("mysql-schema", tags: ["ready"]);

            await using var app = builder.Build();
            _ = app.Services.GetRequiredService<CsrfKeyRing>();
            _ = app.Services.GetRequiredService<PasswordRecords>();
            app.UseMiddleware<FoundationHttp>();
            if (!local)
            {
                app.UseHsts();
                app.Use(async (context, next) =>
                {
                    if (context.Request.IsHttps || context.Request.Path.StartsWithSegments("/health"))
                        await next(context);
                    else
                        await Results.Json(new { code = "https.required" }, statusCode: 400).ExecuteAsync(context);
                });
            }

            app.UseDefaultFiles();
            app.UseStaticFiles(FoundationHttp.StaticOptions());
            app.UseRouting();
            app.UseAuthentication();
            app.UseMiddleware<AuthHttp>();
            app.UseAuthorization();
            AuthHttp.MapRoutes(app);
            DemoHttp.Map(app);
            app.MapHealthChecks("/health/live", new HealthCheckOptions
            {
                Predicate = _ => false,
                ResponseWriter = FoundationHttp.WriteHealth
            });
            app.MapHealthChecks("/health/ready", new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("ready"),
                ResponseWriter = FoundationHttp.WriteHealth
            });
            app.MapFallback("{**path}", FoundationHttp.NotFound);
            await app.StartAsync();
            await app.WaitForShutdownAsync();
            return 0;
        }
        catch (FoundationConfigurationException error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"Foundation startup or migration failed ({error.GetType().Name}).");
            return 1;
        }
    }
}
