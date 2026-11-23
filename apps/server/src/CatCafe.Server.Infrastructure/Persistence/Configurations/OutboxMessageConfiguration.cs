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

        builder.Property(o => o.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired()
            .HasDefaultValue(OutboxStatus.Pending);

        builder.Property(o => o.Attempts)
            .HasColumnName("attempts")
            .HasDefaultValue(0);

        builder.Property(o => o.LastUpdatedUtc)
            .HasColumnName("last_updated_utc")
            .IsRequired();

        builder.Property(o => o.LeasedBy)
            .HasColumnName("leased_by")
            .HasMaxLength(128);

        builder.Property(o => o.LeaseExpiresAtUtc)
            .HasColumnName("lease_expires_at_utc");

        builder.Property(o => o.TraceParent)
            .HasColumnName("trace_parent")
            .HasMaxLength(128);

        builder.Property(o => o.TraceState)
            .HasColumnName("trace_state")
            .HasMaxLength(256);

        builder.Property(o => o.CorrelationId)
            .HasColumnName("correlation_id")
            .HasMaxLength(64);

        builder.Ignore(o => o.RetryCount);
        builder.Ignore(o => o.IsDeadLetter);

        builder.HasIndex(o => new { o.Status, o.LeaseExpiresAtUtc, o.OccurredOnUtc })
            .HasDatabaseName("IX_outbox_messages_status_lease")
            .HasFilter("\"status\" IN ('Pending', 'Processing', 'Failed')");
    }
}
