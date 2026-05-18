using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Infrastructure.Persistence.Configurations;

public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("Projects", t =>
        {
            t.HasCheckConstraint("CK_Projects_DeadlineAfterStart", "[Deadline] >= [StartDate]");
            t.HasCheckConstraint("CK_Projects_BudgetAmount", "[BudgetAmount] > 0");
        });
        builder.HasKey(p => p.Id);

        builder.Property(p => p.UserId).IsRequired();
        builder.Property(p => p.ClientId).IsRequired();
        builder.Property(p => p.Name).IsRequired().HasMaxLength(120);
        builder.Property(p => p.Description)
            .IsRequired()
            .HasMaxLength(2000)
            .HasDefaultValue("");
        builder.Property(p => p.Status)
            .IsRequired()
            .HasColumnType("varchar(16)")
            .HasDefaultValueSql("'active'")
            .HasConversion(
                v => ProjectStatusWire.ToWire(v),
                v => ProjectStatusWire.FromWire(v));
        builder.Property(p => p.StartDate)
            .IsRequired()
            .HasColumnType("date");
        builder.Property(p => p.Deadline)
            .IsRequired()
            .HasColumnType("date");
        builder.Property(p => p.ColorAccent).IsRequired().HasMaxLength(16);
        builder.Property(p => p.IsDeleted).IsRequired().HasDefaultValue(false);

        builder.OwnsOne(p => p.Budget, b =>
        {
            b.Property(bd => bd.Type)
                .HasColumnName("BudgetType")
                .HasColumnType("varchar(8)")
                .IsRequired()
                .HasConversion(
                    v => BudgetTypeWire.ToWire(v),
                    v => BudgetTypeWire.FromWire(v));
            b.Property(bd => bd.Amount)
                .HasColumnName("BudgetAmount")
                .HasColumnType("decimal(18,4)")
                .IsRequired();
        });

        builder.OwnsOne(p => p.HourlyRate, rate =>
        {
            rate.Property(r => r.Amount).HasColumnName("HourlyRateAmount").HasColumnType("decimal(18,4)");
            rate.Property(r => r.Currency).HasColumnName("HourlyRateCurrency").HasMaxLength(3);
        });

        builder.Property(p => p.TeamMembers)
            .HasField("_teamMembers")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasColumnName("TeamMembersJson")
            .HasColumnType("nvarchar(max)")
            .IsRequired()
            .HasDefaultValueSql("N'[]'")
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => (IReadOnlyList<string>)(JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>()));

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

        builder.HasIndex(p => new { p.ClientId, p.Status, p.Deadline })
            .HasDatabaseName("IX_Projects_Client_Status_Deadline")
            .HasFilter("[IsDeleted] = 0");
    }
}
