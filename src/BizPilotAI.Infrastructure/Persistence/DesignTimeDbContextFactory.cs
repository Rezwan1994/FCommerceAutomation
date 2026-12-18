using BizPilotAI.Application.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BizPilotAI.Infrastructure.Persistence;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<BizPilotDbContext>
{
    public BizPilotDbContext CreateDbContext(string[] args)
    {
        var conn = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                   ?? "Host=localhost;Port=5432;Database=bizpilot_ai;Username=postgres;Password=postgres";

        var optionsBuilder = new DbContextOptionsBuilder<BizPilotDbContext>();
        optionsBuilder
            .UseNpgsql(conn)
            .UseSnakeCaseNamingConvention();

        return new BizPilotDbContext(optionsBuilder.Options, new TenantContext());
    }
}
