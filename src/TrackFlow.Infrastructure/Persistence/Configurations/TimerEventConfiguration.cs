using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrackFlow.Domain.TimeTracking;

namespace TrackFlow.Infrastructure.Persistence.Configurations;

public sealed class TimerEventConfiguration : IEntityTypeConfiguration<TimerEvent>
{
    public void Configure(EntityTypeBuilder<TimerEvent> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("TimerEvents");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.UserId).IsRequired();
        builder.Property(e => e.Kind).HasConversion<byte>().IsRequired();
        builder.Property(e => e.OccurredAt).HasColumnType("datetime2(7)").IsRequired();
        builder.Property(e => e.ProjectId);
        builder.Property(e => e.ProjectTaskId);
        builder.Property(e => e.IsBillable).IsRequired();
        builder.Property(e => e.Description)
            .HasColumnType("nvarchar(2000)")
            .IsRequired()
            .HasDefaultValue("");
        builder.Property(e => e.IsDeleted).IsRequired().HasDefaultValue(false);

        builder.OwnsOne(e => e.HourlyRate, m =>
        {
            m.Property(p => p.Amount).HasColumnName("HourlyRate").HasColumnType("decimal(18,2)");
            m.Property(p => p.Currency).HasColumnName("HourlyRateCurrency").HasMaxLength(3);
        });

        builder.OwnsOne(e => e.Timestamps, t =>
        {
            t.Property(p => p.CreatedAt).HasColumnName("CreatedAt").IsRequired();
            t.Property(p => p.UpdatedAt).HasColumnName("UpdatedAt").IsRequired();
            t.Ignore(p => p.IsDeleted);
        });

        builder.HasIndex(e => new { e.UserId, e.OccurredAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_TimerEvents_UserId_OccurredAt_Desc")
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(e => new { e.UserId, e.Kind, e.OccurredAt })
            .HasDatabaseName("IX_TimerEvents_UserId_Kind_OccurredAt");
    }
}
