using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Users;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace CatCafe.Server.Infrastructure.Persistence;

public class CatCafeDbContext : DbContext
{
    public CatCafeDbContext(DbContextOptions<CatCafeDbContext> options) : base(options)
    {
    }

    public DbSet<Cat> Cats => Set<Cat>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();

        modelBuilder.Entity<Cat>(builder =>
        {
            builder.ToTable("cats");
            builder.HasKey(c => c.Id);
            builder.Property(c => c.Name).IsRequired().HasMaxLength(64);
            builder.Property(c => c.OwnerId).IsRequired();
            builder.Property(c => c.Birthday).IsRequired();
            builder.Property(c => c.Gender).IsRequired();
            builder.Property(c => c.Color).IsRequired();
            builder.Property(c => c.Breed).IsRequired();
            builder.Property(c => c.CurrentAction).IsRequired();
            builder.Property(c => c.MovementVersion).IsRequired();

            builder.ComplexProperty(c => c.CurrentPosition, p =>
            {
                p.Property(x => x.X).HasColumnName("position_x").IsRequired();
                p.Property(x => x.Y).HasColumnName("position_y").IsRequired();
            });

            builder.ComplexProperty(c => c.Character, ch =>
            {
                ch.Property(x => x.Temperament).HasColumnName("temperament").IsRequired();
                ch.Property(x => x.SatietyCoefficient).HasColumnName("satiety_coefficient").IsRequired();
                ch.Property(x => x.HappinessCoefficient).HasColumnName("happiness_coefficient").IsRequired();
                ch.Property(x => x.TactilityCoefficient).HasColumnName("tactility_coefficient").IsRequired();
                ch.Property(x => x.EnergyCoefficient).HasColumnName("energy_coefficient").IsRequired();
            });

            builder.ComplexProperty(c => c.State, s =>
            {
                s.Property(x => x.Satiety).HasColumnName("state_satiety").IsRequired();
                s.Property(x => x.Happiness).HasColumnName("state_happiness").IsRequired();
                s.Property(x => x.Health).HasColumnName("state_health").IsRequired();
                s.Property(x => x.Energy).HasColumnName("state_energy").IsRequired();
                s.Property(x => x.DeathTime).HasColumnName("state_death_time").IsRequired();
            });

            builder.Ignore(c => c.DomainEvents);
        });

        modelBuilder.Entity<User>(builder =>
        {
            builder.ToTable("users");
            builder.HasKey(u => u.Id);
            builder.Property(u => u.UserName).IsRequired().HasMaxLength(128);
            builder.Property(u => u.Email).IsRequired().HasMaxLength(256);
            builder.HasIndex(u => u.Email).IsUnique();
            builder.Ignore(u => u.DomainEvents);
            builder.Ignore(u => u.CatIds);
        });
    }
}
