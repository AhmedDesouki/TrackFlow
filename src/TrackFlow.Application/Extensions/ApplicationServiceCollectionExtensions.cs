using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TrackFlow.Application.Auth.Services;
using TrackFlow.Application.Auth.Validators;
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
        services.AddScoped<EntryOverlapDetector>();
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
        return services;
    }
}
