using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrackFlow.Domain.TimeTracking;

namespace TrackFlow.Infrastructure.Persistence.Configurations;

public sealed class ActiveTimerConfiguration : IEntityTypeConfiguration<ActiveTimer>
{
    public void Configure(EntityTypeBuilder<ActiveTimer> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("ActiveTimers");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.UserId).IsRequired();
        builder.Property(t => t.StartedAt).IsRequired();
        builder.Property(t => t.Description).IsRequired().HasMaxLength(2000).HasDefaultValue("");
        builder.Property(t => t.IsBillable).IsRequired().HasDefaultValue(false);
        builder.Property(t => t.IsActive).IsRequired().HasDefaultValue(true);

        builder.OwnsOne(t => t.HourlyRate, rate =>
        {
            rate.Property(r => r.Amount).HasColumnName("HourlyRateAmount").HasColumnType("decimal(18,4)");
            rate.Property(r => r.Currency).HasColumnName("HourlyRateCurrency").HasMaxLength(3);
        });

        builder.OwnsOne(t => t.Timestamps, ts =>
        {
            ts.Property(s => s.CreatedAt).HasColumnName("CreatedAt").IsRequired();
            ts.Property(s => s.UpdatedAt).HasColumnName("UpdatedAt").IsRequired();
            ts.Ignore(s => s.IsDeleted);
        });

        // Unique filtered index: at most one active timer per user
        builder.HasIndex(t => t.UserId)
            .IsUnique()
            .HasDatabaseName("UX_ActiveTimers_User_Active")
            .HasFilter("[IsActive] = 1");
    }
}
