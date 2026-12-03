using Afterform.Web.Auth;
using Afterform.Web.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Afterform.IntegrationTests;

internal static class FoundationFixture
{
    internal static ServiceProvider Services(TimeProvider? clock = null, IInterceptor? interceptor = null)
    {
        var config = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        if (config["AFTERFORM_TEST_DATABASE"] != "isolated-compose" ||
            config["Database:Host"] != "db" || config["Database:Name"] != "afterform" ||
            config["Database:User"] != "af_app")
            throw new InvalidOperationException("Use the isolated Phase 2 Compose verification service.");
        var services = new ServiceCollection();
        services.AddLogging();
        if (clock is not null)
            services.AddSingleton(clock);
        services.AddPortalPersistence(DatabaseConnection.Read(config, allowPrivateNetworkTls: true));
        if (interceptor is not null)
            services.ConfigureDbContext<PortalDbContext>(options => options.AddInterceptors(interceptor));
        services.AddAuthWorkflows();
        return services.BuildServiceProvider();
    }

    internal static HttpClient Http() => new()
    {
        BaseAddress = new Uri(Environment.GetEnvironmentVariable("AFTERFORM_TEST_APP_URL") == "http://app:8080"
            ? "http://app:8080" : throw new InvalidOperationException("Use the isolated Compose verification service.")),
        Timeout = TimeSpan.FromSeconds(15)
    };
}
