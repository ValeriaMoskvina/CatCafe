using CatCafe.Server.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CatCafe.Server.Infrastructure.Persistence.Configurations;

public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Type)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(o => o.Content)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(o => o.OccurredOnUtc)
            .IsRequired();

        // Partial index for ultra-fast polling of unprocessed messages
        builder.HasIndex(o => o.OccurredOnUtc)
            .HasFilter("\"processed_on_utc\" IS NULL");
    }
}

