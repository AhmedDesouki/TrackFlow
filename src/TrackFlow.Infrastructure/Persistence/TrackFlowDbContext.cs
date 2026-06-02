using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TrackFlow.Domain.Clients;
using TrackFlow.Domain.Preferences;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.TimeTracking;


namespace TrackFlow.Infrastructure.Persistence;

public sealed class TrackFlowDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public TrackFlowDbContext(DbContextOptions<TrackFlowDbContext> options) : base(options) { }

    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<TimerEvent> TimerEvents => Set<TimerEvent>();
    public DbSet<ActiveTimer> ActiveTimers => Set<ActiveTimer>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<GapDismissal> GapDismissals => Set<GapDismissal>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<UserPreferences> UserPreferences => Set<UserPreferences>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(b =>
        {
            b.Property(u => u.CreatedAt).IsRequired();
            b.Property(u => u.UpdatedAt).IsRequired();
            b.HasQueryFilter(u => !u.IsDeleted);
        });

        builder.ApplyConfigurationsFromAssembly(typeof(TrackFlowDbContext).Assembly);
    }
}
