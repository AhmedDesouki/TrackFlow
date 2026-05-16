using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrackFlow.Domain.TimeTracking;

namespace TrackFlow.Infrastructure.Persistence.Configurations;

public sealed class GapDismissalConfiguration : IEntityTypeConfiguration<GapDismissal>
{
    public void Configure(EntityTypeBuilder<GapDismissal> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("GapDismissals");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.UserId).IsRequired();
        builder.Property(d => d.GapKey).IsRequired().HasMaxLength(64).IsUnicode(false);
        builder.Property(d => d.LocalDate).IsRequired();
        builder.Property(d => d.DismissedAt).IsRequired();
        builder.Property(d => d.IsDeleted).IsRequired().HasDefaultValue(false);

        builder.OwnsOne(d => d.Timestamps, ts =>
        {
            ts.Property(s => s.CreatedAt).HasColumnName("CreatedAt").IsRequired();
            ts.Property(s => s.UpdatedAt).HasColumnName("UpdatedAt").IsRequired();
            ts.Ignore(s => s.IsDeleted);
        });

        // Unique filtered index: per user+day+key, where not deleted
        builder.HasIndex(d => new { d.UserId, d.LocalDate, d.GapKey })
            .IsUnique()
            .HasDatabaseName("UX_GapDismissals_User_Day_Key")
            .HasFilter("[IsDeleted] = 0");
    }
}
