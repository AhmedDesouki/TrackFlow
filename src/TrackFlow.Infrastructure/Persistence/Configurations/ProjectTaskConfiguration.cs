using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrackFlow.Domain.Projects;
using DomainTaskStatus = TrackFlow.Domain.Projects.TaskStatus;

namespace TrackFlow.Infrastructure.Persistence.Configurations;

public sealed class ProjectTaskConfiguration : IEntityTypeConfiguration<ProjectTask>
{
    public void Configure(EntityTypeBuilder<ProjectTask> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("ProjectTasks", t =>
            t.HasCheckConstraint("CK_ProjectTasks_EstimatedHours", "[EstimatedHours] IS NULL OR [EstimatedHours] >= 0"));
        builder.HasKey(t => t.Id);

        builder.Property(t => t.ProjectId).IsRequired();
        builder.Property(t => t.Name).IsRequired().HasMaxLength(120);
        builder.Property(t => t.IsBillable).IsRequired().HasDefaultValue(false);
        builder.Property(t => t.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(t => t.Type)
            .IsRequired()
            .HasColumnType("varchar(16)")
            .HasDefaultValueSql("'category'")
            .HasConversion(
                v => TaskTypeWire.ToWire(v),
                v => TaskTypeWire.FromWire(v));
        builder.Property(t => t.Status)
            .IsRequired()
            .HasColumnType("varchar(16)")
            .HasDefaultValueSql("'open'")
            .HasConversion(
                v => TaskStatusWire.ToWire(v),
                v => TaskStatusWire.FromWire(v));
        builder.Property(t => t.Assignee).HasMaxLength(120);
        builder.Property(t => t.EstimatedHours).HasColumnType("decimal(9,2)");
        builder.Property(t => t.DueDate).HasColumnType("date");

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
