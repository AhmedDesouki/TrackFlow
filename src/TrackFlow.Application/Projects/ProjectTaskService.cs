using TrackFlow.Application.Common;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;
using DomainTaskStatus = TrackFlow.Domain.Projects.TaskStatus;

namespace TrackFlow.Application.Projects;

public sealed class ProjectTaskService(
    IProjectTaskRepository taskRepository,
    IProjectRepository projectRepository,
    IClock clock) : IProjectTaskService
{
    public async Task<TaskOptionDto> CreateAsync(Guid userId, Guid projectId, CreateTaskRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var project = await projectRepository.GetByIdAsync(projectId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Project {projectId} not found.");

        var task = ProjectTask.Create(project.Id, request.Name, TaskType.Category, DomainTaskStatus.Open, request.IsBillable, null, null, null, Array.Empty<string>(), clock);
        await taskRepository.AddAsync(task, ct).ConfigureAwait(false);
        await taskRepository.SaveChangesAsync(ct).ConfigureAwait(false);

        return new TaskOptionDto(task.Id, task.Name, task.IsBillable);
    }

    public async Task<TaskOptionDto> UpdateAsync(Guid userId, Guid taskId, UpdateTaskRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var task = await taskRepository.GetByIdAsync(taskId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Task {taskId} not found.");

        if (request.Name is not null)
            task.Rename(request.Name, clock);
        if (request.IsBillable.HasValue)
            task.SetBillable(request.IsBillable.Value, clock);

        await taskRepository.SaveChangesAsync(ct).ConfigureAwait(false);
        return new TaskOptionDto(task.Id, task.Name, task.IsBillable);
    }

    public async Task SoftDeleteAsync(Guid userId, Guid taskId, CancellationToken ct)
    {
        var task = await taskRepository.GetByIdAsync(taskId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Task {taskId} not found.");

        task.SoftDelete(clock);
        await taskRepository.SaveChangesAsync(ct).ConfigureAwait(false);
    }
}
