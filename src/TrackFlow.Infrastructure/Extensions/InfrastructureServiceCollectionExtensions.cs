using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using TrackFlow.Application.Auth.Services;
using TrackFlow.Application.Clients;
using TrackFlow.Application.Dashboard;
using TrackFlow.Application.Health.Services;
using TrackFlow.Application.Projects;
using TrackFlow.Infrastructure.Dashboard.Queries;
using TrackFlow.Infrastructure.Projects.Queries;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Infrastructure.TimeTracking.Queries;
using TrackFlow.Infrastructure.Auth;
using TrackFlow.Infrastructure.Clients;
using TrackFlow.Infrastructure.Clients.Queries;
using TrackFlow.Infrastructure.Cors;
using TrackFlow.Infrastructure.Health;
using TrackFlow.Infrastructure.Persistence;
using TrackFlow.Infrastructure.Persistence.Repositories;
using TrackFlow.Infrastructure.Preferences;
using TrackFlow.Infrastructure.Queries;
using TrackFlow.Infrastructure.Time;

namespace TrackFlow.Infrastructure.Extensions;

public static class InfrastructureServiceCollectionExtensions
{
    private static readonly string[] ColorPalette = ["violet", "amber", "emerald", "sky", "rose", "slate"];

    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<CorsOptions>()
            .Bind(configuration.GetSection(CorsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddDbContext<TrackFlowDbContext>(o =>
            o.UseSqlServer(configuration.GetConnectionString("Default")
                ?? throw new InvalidOperationException("ConnectionStrings:Default is missing.")));

        // AddIdentityCore avoids registering cookie auth schemes (which would override JWT as default).
        services.AddIdentityCore<ApplicationUser>(opt =>
        {
            opt.Password.RequiredLength = 10;
            opt.Password.RequireDigit = true;
            opt.Password.RequireLowercase = true;
            opt.Password.RequireUppercase = false;
            opt.Password.RequireNonAlphanumeric = false;
            opt.User.RequireUniqueEmail = true;
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<TrackFlowDbContext>()
        .AddDefaultTokenProviders();

        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException("Jwt section missing.");

        services.AddAuthentication(o =>
        {
            o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            o.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            o.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(o =>
        {
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = jwt.Audience,
                ValidateLifetime = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                ValidateIssuerSigningKey = true,
            };
        });

        services.AddAuthorization();

        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IDatabaseHealthChecker, DatabaseHealthChecker>();

        services.AddScoped<ITimerEventRepository, TimerEventRepository>();
        services.AddScoped<ITimeEntryRepository, TimeEntryRepository>();
        services.AddScoped<IActiveTimerRepository, ActiveTimerRepository>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IProjectTaskRepository, ProjectTaskRepository>();
        services.AddScoped<IGapDismissalRepository, GapDismissalRepository>();
        services.AddScoped<IClientRepository, ClientRepository>();
        services.AddScoped<IUserPreferencesRepository, UserPreferencesRepository>();

        services.AddScoped<IProjectReader, ProjectReader>();
        services.AddScoped<ITimerProjection, TimerProjection>();
        services.AddScoped<ITimeEntryProjection, TimeEntryProjection>();
        services.AddScoped<IInsightsQuery, InsightsTodayQuery>();
        services.AddScoped<IGapsQuery, GapsTodayQuery>();
        services.AddScoped<ITimesheetWeekQuery, TimesheetWeekQuery>();
        services.AddScoped<IClientListItemsQuery, Clients.Queries.ClientListItemsQuery>();
        services.AddScoped<IClientWithStatsQuery, Clients.Queries.ClientWithStatsQuery>();
        services.AddScoped<IClientTimeSummaryQuery, Clients.Queries.ClientTimeSummaryQuery>();
        services.AddScoped<IClientProjectsQuery, ClientProjectsQuery>();

        services.AddScoped<IActiveTimerForDashboardProjection, ActiveTimerForDashboardProjection>();
        services.AddScoped<IActiveProjectsQuery, ActiveProjectsQuery>();
        services.AddScoped<IActivityFeedQuery, ActivityFeedQuery>();
        services.AddScoped<IDaySummaryQuery, DaySummaryQuery>();
        services.AddScoped<IWeekSummaryQuery, WeekSummaryQuery>();

        services.AddSingleton<IReadOnlyList<string>>(ColorPalette);

        return services;
    }
}
