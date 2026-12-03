using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Afterform.Web.Data;

public static class PortalPersistence
{
    public static IServiceCollection AddPortalPersistence(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<PortalDbContext>(options => options.UseMySQL(connectionString)
            // The application boundary logs these failures by type after the exception propagates.
            .ConfigureWarnings(warnings => warnings.Ignore(CoreEventId.QueryIterationFailed, CoreEventId.SaveChangesFailed)));
        services.AddIdentityCore<PortalUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            // HTTP validation applies the portable Unicode and UTF-16 rules.
            options.User.AllowedUserNameCharacters = string.Empty;
            options.Password.RequiredLength = 12;
            options.Password.RequiredUniqueChars = 1;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.AllowedForNewUsers = false;
        }).AddRoles<IdentityRole>().AddEntityFrameworkStores<PortalDbContext>();
        services.AddScoped<ILookupNormalizer, PortalText>();
        return services;
    }
}
