using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TrackFlow.Application.Auth.Services;
using TrackFlow.Application.Auth.Validators;
using TrackFlow.Application.Clients;
using TrackFlow.Application.Dashboard;
using TrackFlow.Application.Preferences;
using TrackFlow.Application.Projects;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.Overlap;

namespace TrackFlow.Application.Extensions;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITimerService, TimerService>();
        services.AddScoped<ITimeEntryService, TimeEntryService>();
        services.AddScoped<ITimesheetService, TimesheetService>();
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<IProjectTaskService, ProjectTaskService>();
        services.AddScoped<IColorAccentAllocator, ColorAccentAllocator>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IClientReadModel, ClientReadModel>();
        services.AddScoped<IUserPreferencesService, UserPreferencesService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<EntryOverlapDetector>();
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
        return services;
    }
}
