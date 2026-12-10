using CatCafe.Server.Infrastructure.Persistence.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CatCafe.Server.Infrastructure.Persistence.Configurations;

public sealed class EventLogConfiguration : IEntityTypeConfiguration<CatCafeEventLog>
{
    public void Configure(EntityTypeBuilder<CatCafeEventLog> builder)
    {
        builder.ToTable("event_logs");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id");

        builder.Property(e => e.AggregateId)
            .HasColumnName("aggregate_id");

        builder.Property(e => e.EventType)
            .HasColumnName("event_type")
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(e => e.Payload)
            .HasColumnName("payload")
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(e => e.TraceId)
            .HasColumnName("trace_id")
            .HasMaxLength(64);

        builder.Property(e => e.CorrelationId)
            .HasColumnName("correlation_id")
            .HasMaxLength(64);

        builder.Property(e => e.OccurredOnUtc)
            .HasColumnName("occurred_on_utc")
            .IsRequired();

        builder.HasIndex(e => e.OccurredOnUtc)
            .HasDatabaseName("IX_event_logs_occurred_on_utc");

        builder.HasIndex(e => e.AggregateId)
            .HasDatabaseName("IX_event_logs_aggregate_id");
    }
}
