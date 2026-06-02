using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TrackFlow.API.Filters;
using TrackFlow.API.Json;
using TrackFlow.Domain.ValueObjects;
using DomainProjects = TrackFlow.Domain.Projects;

namespace TrackFlow.API.Extensions;

internal static class PresentationServiceCollectionExtensions
{
    public static IServiceCollection AddPresentationServices(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddControllers(o => o.Filters.Add<ApiExceptionFilter>()).AddJsonOptions(o =>
        {
            o.JsonSerializerOptions.Converters.Add(new DashedLowercaseEnumConverter<BudgetType>());
            o.JsonSerializerOptions.Converters.Add(new DashedLowercaseEnumConverter<DomainProjects.ProjectStatus>());
            o.JsonSerializerOptions.Converters.Add(new DashedLowercaseEnumConverter<DomainProjects.TaskStatus>());
            o.JsonSerializerOptions.Converters.Add(new DashedLowercaseEnumConverter<DomainProjects.TaskType>());
        });
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        services.AddCors(opt => opt.AddPolicy("TrackFlowDefault", b =>
        {
            var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                ?? Array.Empty<string>();
            b.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
        }));

        return services;
    }
}
