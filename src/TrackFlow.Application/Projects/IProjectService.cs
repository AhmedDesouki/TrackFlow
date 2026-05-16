using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.Projects;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectOptionDto>> ListAsync(Guid userId, CancellationToken ct);
    Task<ProjectOptionDto> CreateAsync(Guid userId, CreateProjectRequest request, CancellationToken ct);
    Task<ProjectOptionDto> UpdateAsync(Guid userId, Guid projectId, UpdateProjectRequest request, CancellationToken ct);
    Task SoftDeleteAsync(Guid userId, Guid projectId, CancellationToken ct);
}

public sealed record CreateProjectRequest(string Name, string Color, decimal? DefaultHourlyRate);
public sealed record UpdateProjectRequest(string? Name, string? Color, decimal? DefaultHourlyRate);
