using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrackFlow.Domain.Preferences;

namespace TrackFlow.Infrastructure.Persistence.Configurations;

public sealed class UserPreferencesConfiguration : IEntityTypeConfiguration<UserPreferences>
{
    public void Configure(EntityTypeBuilder<UserPreferences> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("UserPreferences");
        builder.HasKey(p => p.UserId);

        builder.Property(p => p.UserId).IsRequired().ValueGeneratedNever();
        builder.Property(p => p.LastSelectedClientId);
        builder.Property(p => p.IsDeleted).IsRequired().HasDefaultValue(false);

        builder.HasOne<Domain.Clients.Client>()
            .WithMany()
            .HasForeignKey(p => p.LastSelectedClientId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.OwnsOne(p => p.Timestamps, ts =>
        {
            ts.Property(t => t.CreatedAt).HasColumnName("CreatedAt").IsRequired();
            ts.Property(t => t.UpdatedAt).HasColumnName("UpdatedAt").IsRequired();
            ts.Ignore(t => t.IsDeleted);
        });

        builder.Property(p => p.DailyHoursGoal)
            .IsRequired()
            .HasDefaultValue(8);
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_UserPreferences_DailyHoursGoal",
            "[DailyHoursGoal] BETWEEN 1 AND 24"));
    }
}
