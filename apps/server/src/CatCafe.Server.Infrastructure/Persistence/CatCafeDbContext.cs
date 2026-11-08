using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Maps;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Infrastructure.Persistence.Outbox;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace CatCafe.Server.Infrastructure.Persistence;

public class CatCafeDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Cat> Cats => Set<Cat>();
    public DbSet<Map> Maps => Set<Map>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public CatCafeDbContext(DbContextOptions<CatCafeDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatCafeDbContext).Assembly);
    }
}
