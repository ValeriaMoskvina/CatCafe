using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CatCafe.Server.Infrastructure.Persistence.Configurations;

public class CatConfiguration : IEntityTypeConfiguration<Cat>
{
    public void Configure(EntityTypeBuilder<Cat> builder)
    {
        builder.ToTable("cats");

        builder.Property<uint>("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("id");

        builder.Property(c => c.Name)
            .HasColumnName("name")
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(c => c.OwnerId)
            .HasColumnName("owner_id")
            .IsRequired();

        builder.HasIndex(c => c.OwnerId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(c => c.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(c => c.Gender)
            .HasColumnName("gender")
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(c => c.Color)
            .HasColumnName("color")
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(c => c.Breed)
            .HasColumnName("breed")
            .HasConversion<string>()
            .HasMaxLength(64);

        builder.Property(c => c.Birthday)
            .HasColumnName("birthday")
            .IsRequired();

        builder.Property(c => c.LastInteractedAtUtc)
            .HasColumnName("last_interacted_at_utc");

        builder.Property(c => c.LastStateUpdatedAtUtc)
            .HasColumnName("last_state_updated_at_utc");

        builder.Ignore(c => c.CurrentPosition);
        builder.Ignore(c => c.CurrentAction);
        builder.Ignore(c => c.MovementVersion);
        builder.Ignore(c => c.IsAlive);

        builder.Property(c => c.Character)
            .HasConversion(
                ch => ch.Type.ToString(),
                val => CatCharacter.FromType(Enum.Parse<CharacterType>(val)))
            .HasColumnName("character_type")
            .HasMaxLength(32)
            .IsRequired();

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
            mb.Property(m => m.Action).HasConversion<string>().HasColumnName("movement_action").HasMaxLength(32);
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
