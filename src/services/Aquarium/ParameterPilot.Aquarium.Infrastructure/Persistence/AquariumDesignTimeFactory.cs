using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ParameterPilot.Aquarium.Infrastructure.Persistence;

public sealed class AquariumDesignTimeFactory : IDesignTimeDbContextFactory<AquariumDbContext>
{
    public AquariumDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AquariumDbContext>();
        // Generation and scripting need a provider but no database connection or credentials.
        AquariumDbContext.ConfigureSqlServer(options, "Server=127.0.0.1;Database=ReferenceProjectsDb");
        return new AquariumDbContext(options.Options);
    }
}