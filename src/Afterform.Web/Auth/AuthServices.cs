using Afterform.Web.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Afterform.Web.Auth;

internal static class AuthServices
{
    internal static IServiceCollection AddAuthWorkflows(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<AuthState>();
        services.AddSingleton<PasswordRecords>();
        services.Replace(ServiceDescriptor.Singleton<IPasswordHasher<PortalUser>>(sp => sp.GetRequiredService<PasswordRecords>()));
        return services;
    }

    internal static void AddAuthHttp(this IServiceCollection services, IConfiguration config, bool local, string webRoot)
    {
        services.AddAuthWorkflows();
        services.AddSingleton(sp => CsrfKeyRing.Read(config, sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton<CsrfProtection>();
        services.AddSingleton<AuthThrottle>();
        services.AddSingleton<RecoveryQueue>();
        services.AddSingleton(RecoveryConfiguration.Read(config, local, webRoot));
        services.AddHostedService<RecoveryWorker>();
        services.AddScoped<SessionCookieEvents>();
        services.AddAuthentication(AuthHttp.Scheme).AddCookie(AuthHttp.Scheme, options =>
        {
            options.Cookie.Name = "af_session";
            options.Cookie.HttpOnly = true;
            options.Cookie.Path = "/";
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.Cookie.IsEssential = true;
            options.CookieManager = new HostCookieManager();
            options.ExpireTimeSpan = AuthState.Absolute;
            options.SlidingExpiration = false;
            options.EventsType = typeof(SessionCookieEvents);
        });
        services.AddAuthorizationBuilder()
            .AddPolicy("Artist", policy => policy.RequireAuthenticatedUser().RequireRole("artist"))
            .AddPolicy("Administrator", policy => policy.RequireAuthenticatedUser().RequireRole("admin"));
    }
}
