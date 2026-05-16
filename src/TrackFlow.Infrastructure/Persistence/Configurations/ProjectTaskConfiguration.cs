using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrackFlow.Domain.Projects;

namespace TrackFlow.Infrastructure.Persistence.Configurations;

public sealed class ProjectTaskConfiguration : IEntityTypeConfiguration<ProjectTask>
{
    public void Configure(EntityTypeBuilder<ProjectTask> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("ProjectTasks");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.ProjectId).IsRequired();
        builder.Property(t => t.Name).IsRequired().HasMaxLength(200);
        builder.Property(t => t.IsBillable).IsRequired().HasDefaultValue(false);
        builder.Property(t => t.IsDeleted).IsRequired().HasDefaultValue(false);

        builder.OwnsOne(t => t.Timestamps, ts =>
        {
            ts.Property(s => s.CreatedAt).HasColumnName("CreatedAt").IsRequired();
            ts.Property(s => s.UpdatedAt).HasColumnName("UpdatedAt").IsRequired();
            ts.Ignore(s => s.IsDeleted);
        });

        builder.HasIndex(t => t.ProjectId)
            .HasDatabaseName("IX_ProjectTasks_Project")
            .HasFilter("[IsDeleted] = 0");
    }
}
