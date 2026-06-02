using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrackFlow.Domain.TimeTracking;

namespace TrackFlow.Infrastructure.Persistence.Configurations;

public sealed class TimeEntryConfiguration : IEntityTypeConfiguration<TimeEntry>
{
    public void Configure(EntityTypeBuilder<TimeEntry> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("TimeEntries");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.UserId).IsRequired();
        builder.Property(t => t.Description).IsRequired().HasMaxLength(2000).HasDefaultValue("");
        builder.Property(t => t.IsBillable).IsRequired().HasDefaultValue(false);
        builder.Property(t => t.IsDeleted).IsRequired().HasDefaultValue(false);

        builder.OwnsOne(t => t.Range, range =>
        {
            range.Property(r => r.StartedAt).HasColumnName("StartedAt").IsRequired();
            range.Property(r => r.EndedAt).HasColumnName("EndedAt").IsRequired();
            range.HasIndex(r => r.StartedAt)
                .HasDatabaseName("IX_TimeEntries_User_Started")
                .HasFilter("[IsDeleted] = 0");
        });

        builder.OwnsOne(t => t.HourlyRate, rate =>
        {
            rate.Property(r => r.Amount).HasColumnName("HourlyRateAmount").HasColumnType("decimal(18,4)");
            rate.Property(r => r.Currency).HasColumnName("HourlyRateCurrency").HasMaxLength(3);
        });

        builder.OwnsOne(t => t.Earnings, earn =>
        {
            earn.Property(r => r.Amount).HasColumnName("EarningsAmount").HasColumnType("decimal(18,4)");
            earn.Property(r => r.Currency).HasColumnName("EarningsCurrency").HasMaxLength(3);
        });

        builder.OwnsOne(t => t.Timestamps, ts =>
        {
            ts.Property(s => s.CreatedAt).HasColumnName("CreatedAt").IsRequired();
            ts.Property(s => s.UpdatedAt).HasColumnName("UpdatedAt").IsRequired();
            ts.Ignore(s => s.IsDeleted);
        });

        builder.HasIndex(t => t.UserId)
            .HasDatabaseName("IX_TimeEntries_UserId")
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(t => new { t.UserId, t.ProjectId })
            .HasDatabaseName("IX_TimeEntries_User_Project")
            .HasFilter("[IsDeleted] = 0");
    }
}
