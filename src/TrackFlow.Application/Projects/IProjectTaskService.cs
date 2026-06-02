using TrackFlow.Application.Projects.DTOs;

namespace TrackFlow.Application.Projects;

public interface IProjectTaskService
{
    Task<TaskDto> CreateAsync(Guid userId, Guid projectId, CreateTaskRequest request, CancellationToken ct);
    Task<TaskDto> UpdateAsync(Guid userId, Guid taskId, UpdateTaskRequest request, CancellationToken ct);
    Task SoftDeleteAsync(Guid userId, Guid taskId, CancellationToken ct);
}
