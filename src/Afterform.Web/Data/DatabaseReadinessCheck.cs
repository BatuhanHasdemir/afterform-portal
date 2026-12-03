using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Afterform.Web.Data;

internal sealed class DatabaseReadinessCheck(IServiceScopeFactory scopes) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            if (!await db.Database.CanConnectAsync(cancellationToken))
                return HealthCheckResult.Unhealthy("Database unavailable.");

            var expected = db.Database.GetMigrations().ToArray();
            var applied = await db.Database.GetAppliedMigrationsAsync(cancellationToken);
            return expected.Length > 0 && expected.SequenceEqual(applied)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Database schema is not current.");
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("Database readiness check failed.");
        }
    }
}
