using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CatCafe.Server.Infrastructure.Persistence;

public sealed class CatCafeDbContextFactory : IDesignTimeDbContextFactory<CatCafeDbContext>
{
    public CatCafeDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=catcafe;Username=postgres;Password=postgres";

        var optionsBuilder = new DbContextOptionsBuilder<CatCafeDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new CatCafeDbContext(optionsBuilder.Options);
    }
}
