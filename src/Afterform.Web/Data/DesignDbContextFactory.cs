using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Afterform.Web.Data;

public sealed class DesignDbContextFactory : IDesignTimeDbContextFactory<PortalDbContext>
{
    public PortalDbContext CreateDbContext(string[] args)
    {
        // Offline migration scaffolding only. Deployment invokes the separate migrate command.
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseMySQL("Server=localhost;Database=afterform;User ID=offline_metadata")
            .Options;
        return new PortalDbContext(options);
    }
}
