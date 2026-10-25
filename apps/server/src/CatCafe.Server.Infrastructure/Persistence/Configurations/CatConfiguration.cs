using CatCafe.Server.Domain.Cats;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CatCafe.Server.Infrastructure.Persistence.Configurations;

public class CatConfiguration : IEntityTypeConfiguration<Cat>
{
    public void Configure(EntityTypeBuilder<Cat> builder)
    {
        builder.ToTable("cats");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(c => c.OwnerId)
            .IsRequired();

        builder.HasIndex(c => c.OwnerId);

        builder.Property(c => c.Gender)
            .HasConversion<string>();

        builder.Property(c => c.Color)
            .HasConversion<string>();

        builder.Property(c => c.Breed)
            .HasConversion<string>();

        // Value Objects mapped as EF Core 8 Complex Types
        builder.ComplexProperty(c => c.Character, cb =>
        {
            cb.Property(ch => ch.Type).HasConversion<string>().HasColumnName("character_type");
            cb.Property(ch => ch.Name).HasColumnName("character_name").HasMaxLength(64);
        });

        builder.ComplexProperty(c => c.Coefficients, cb =>
        {
            cb.Property(coef => coef.Tactility).HasColumnName("coefficient_tactility");
            cb.Property(coef => coef.Happiness).HasColumnName("coefficient_happiness");
            cb.Property(coef => coef.Satiety).HasColumnName("coefficient_satiety");
        });

        builder.ComplexProperty(c => c.State, sb =>
        {
            sb.Property(s => s.Health).HasColumnName("state_health");
            sb.Property(s => s.Hunger).HasColumnName("state_hunger");
            sb.Property(s => s.Happiness).HasColumnName("state_happiness");
            sb.Property(s => s.DeathTime).HasColumnName("state_death_time");
        });

        builder.ComplexProperty(c => c.Movement, mb =>
        {
            mb.Property(m => m.MovementVersion).HasColumnName("movement_version");
            mb.Property(m => m.Action).HasConversion<string>().HasColumnName("movement_action");
            mb.Property(m => m.Speed).HasColumnName("movement_speed");
            mb.Property(m => m.StartedAt).HasColumnName("movement_started_at");

            mb.ComplexProperty(m => m.StartPosition, pb =>
            {
                pb.Property(p => p.X).HasColumnName("start_pos_x");
                pb.Property(p => p.Y).HasColumnName("start_pos_y");
            });

            mb.ComplexProperty(m => m.TargetPosition, pb =>
            {
                pb.Property(p => p.X).HasColumnName("target_pos_x");
                pb.Property(p => p.Y).HasColumnName("target_pos_y");
            });
        });
    }
}
