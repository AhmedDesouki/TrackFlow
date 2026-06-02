using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrackFlow.Domain.Clients;

namespace TrackFlow.Infrastructure.Persistence.Configurations;

public sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("Clients");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.UserId).IsRequired();
        builder.Property(c => c.Name).IsRequired().HasMaxLength(120);
        builder.Property(c => c.Industry).IsRequired().HasMaxLength(60);
        builder.Property(c => c.Email).IsRequired().HasMaxLength(254);
        builder.Property(c => c.Phone).HasMaxLength(30);
        builder.Property(c => c.Website).HasMaxLength(2048);
        builder.Property(c => c.Notes).HasMaxLength(2000).HasDefaultValue("").IsRequired();
        builder.Property(c => c.AvatarColor).IsRequired().HasMaxLength(16);
        builder.Property(c => c.IsDeleted).IsRequired().HasDefaultValue(false);

        builder.Property<string>("NameLower")
            .HasComputedColumnSql("LOWER(LTRIM(RTRIM([Name])))", stored: true)
            .HasMaxLength(120);

        builder.OwnsOne(c => c.Timestamps, ts =>
        {
            ts.Property(t => t.CreatedAt).HasColumnName("CreatedAt").IsRequired();
            ts.Property(t => t.UpdatedAt).HasColumnName("UpdatedAt").IsRequired();
            ts.Ignore(t => t.IsDeleted);
        });

        builder.HasIndex("UserId", "NameLower")
            .HasDatabaseName("UX_Clients_User_NameCi")
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(c => new { c.UserId, c.Name })
            .HasDatabaseName("IX_Clients_User_Name")
            .HasFilter("[IsDeleted] = 0");
    }
}
