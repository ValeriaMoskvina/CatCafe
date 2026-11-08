using CatCafe.Server.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CatCafe.Server.Infrastructure.Persistence.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasColumnName("id");

        builder.Property(r => r.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(r => r.TokenHash)
            .HasColumnName("token_hash")
            .IsRequired()
            .HasMaxLength(128);

        builder.HasIndex(r => r.TokenHash)
            .IsUnique();

        builder.Property(r => r.FamilyId)
            .HasColumnName("family_id")
            .IsRequired();

        builder.HasIndex(r => r.FamilyId);

        builder.Property(r => r.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(r => r.ExpiresAtUtc)
            .HasColumnName("expires_at_utc")
            .IsRequired();

        builder.Property(r => r.UsedAtUtc)
            .HasColumnName("used_at_utc");

        builder.Property(r => r.IsRevoked)
            .HasColumnName("is_revoked")
            .IsRequired();

        builder.Property(r => r.RevokedReason)
            .HasColumnName("revoked_reason")
            .HasMaxLength(256);

        builder.Property(r => r.ReplacedByTokenId)
            .HasColumnName("replaced_by_token_id");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
