using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.Projects;

public interface IProjectTaskService
{
    Task<TaskOptionDto> CreateAsync(Guid userId, Guid projectId, CreateTaskRequest request, CancellationToken ct);
    Task<TaskOptionDto> UpdateAsync(Guid userId, Guid taskId, UpdateTaskRequest request, CancellationToken ct);
    Task SoftDeleteAsync(Guid userId, Guid taskId, CancellationToken ct);
}

public sealed record CreateTaskRequest(string Name, bool IsBillable);
public sealed record UpdateTaskRequest(string? Name, bool? IsBillable);
