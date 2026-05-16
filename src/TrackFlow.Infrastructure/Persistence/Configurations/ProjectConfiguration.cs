using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrackFlow.Domain.Projects;

namespace TrackFlow.Infrastructure.Persistence.Configurations;

public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("Projects");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.UserId).IsRequired();
        builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
        builder.Property(p => p.Color).IsRequired().HasMaxLength(16);
        builder.Property(p => p.IsDeleted).IsRequired().HasDefaultValue(false);

        builder.OwnsOne(p => p.DefaultHourlyRate, rate =>
        {
            rate.Property(r => r.Amount).HasColumnName("DefaultHourlyRateAmount").HasColumnType("decimal(18,4)");
            rate.Property(r => r.Currency).HasColumnName("DefaultHourlyRateCurrency").HasMaxLength(3);
        });

        builder.OwnsOne(p => p.Timestamps, ts =>
        {
            ts.Property(t => t.CreatedAt).HasColumnName("CreatedAt").IsRequired();
            ts.Property(t => t.UpdatedAt).HasColumnName("UpdatedAt").IsRequired();
            ts.Ignore(t => t.IsDeleted);
        });

        builder.HasMany(p => p.Tasks)
            .WithOne()
            .HasForeignKey("ProjectId")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => p.UserId)
            .HasDatabaseName("IX_Projects_User")
            .HasFilter("[IsDeleted] = 0");
    }
}
