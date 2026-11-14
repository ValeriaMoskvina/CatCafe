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

        builder.Property(o => o.Id)
            .HasColumnName("id");

        builder.Property(o => o.Type)
            .HasColumnName("type")
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(o => o.Content)
            .HasColumnName("content")
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(o => o.OccurredOnUtc)
            .HasColumnName("occurred_on_utc")
            .IsRequired();

        builder.Property(o => o.ProcessedOnUtc)
            .HasColumnName("processed_on_utc");

        builder.Property(o => o.Error)
            .HasColumnName("error");

        builder.Property(o => o.RetryCount)
            .HasColumnName("retry_count")
            .HasDefaultValue(0);

        builder.Property(o => o.IsDeadLetter)
            .HasColumnName("is_dead_letter")
            .HasDefaultValue(false);

        builder.Property(o => o.TraceParent)
            .HasColumnName("trace_parent")
            .HasMaxLength(128);

        builder.Property(o => o.TraceState)
            .HasColumnName("trace_state")
            .HasMaxLength(256);

        builder.Property(o => o.CorrelationId)
            .HasColumnName("correlation_id")
            .HasMaxLength(64);

        builder.HasIndex(o => o.OccurredOnUtc)
            .HasFilter("\"processed_on_utc\" IS NULL AND \"is_dead_letter\" = FALSE");
    }
}
