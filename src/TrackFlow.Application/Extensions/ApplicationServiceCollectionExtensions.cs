using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TrackFlow.Application.Auth.Services;
using TrackFlow.Application.Auth.Validators;

namespace TrackFlow.Application.Extensions;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
        return services;
    }
}
