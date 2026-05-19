using TrackFlow.Application.Common;
using TrackFlow.Application.Projects.DTOs;
using TrackFlow.Application.Projects.Exceptions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.Projects;
using DomainTaskStatus = TrackFlow.Domain.Projects.TaskStatus;

namespace TrackFlow.Application.Projects;

public sealed class ProjectTaskService(
    IProjectTaskRepository taskRepository,
    IProjectRepository projectRepository,
    IClientProjectsQuery projectsQuery,
    IClock clock) : IProjectTaskService
{
    public async Task<TaskDto> CreateAsync(Guid userId, Guid projectId, CreateTaskRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var project = await projectRepository.GetByIdWithTasks(projectId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Project {projectId} not found.");

        if (request.Assignee != null
            && !project.TeamMembers.Contains(request.Assignee, StringComparer.OrdinalIgnoreCase))
            throw new AssigneeNotInTeamException($"Assignee '{request.Assignee}' must be in the project's team members.");

        DateOnly? dueDate = null;
        if (request.DueDate != null)
        {
            dueDate = DateOnly.Parse(request.DueDate, System.Globalization.CultureInfo.InvariantCulture);
            if (dueDate < project.StartDate)
                throw new DomainException($"DueDate must be on or after the project start date ({project.StartDate:yyyy-MM-dd}).");
        }

        var trimmedName = request.Name.Trim();
        var nameExists = await taskRepository.NameExistsForProject(projectId, trimmedName, null, ct).ConfigureAwait(false);
        if (nameExists)
            throw new DuplicateTaskNameException($"A task with name '{trimmedName}' already exists in this project.");

        var taskType = TaskTypeWire.FromWire(request.Type);
        var taskStatus = request.Status != null ? TaskStatusWire.FromWire(request.Status) : DomainTaskStatus.Open;
        decimal? estimatedHours = request.EstimatedHours.HasValue ? (decimal?)request.EstimatedHours.Value : null;

        var task = ProjectTask.Create(
            project.Id,
            trimmedName,
            taskType,
            taskStatus,
            request.Billable,
            request.Assignee,
            estimatedHours,
            dueDate,
            project.TeamMembers,
            clock);

        await taskRepository.AddAsync(task, ct).ConfigureAwait(false);
        await taskRepository.SaveChangesAsync(ct).ConfigureAwait(false);

        var projectDto = await projectsQuery.GetSingle(userId, projectId, ct).ConfigureAwait(false);
        var taskDto = projectDto?.Tasks.FirstOrDefault(t => t.Id == task.Id);
        return taskDto ?? throw new NotFoundException($"Task {task.Id} not found after create.");
    }

    public async Task<TaskDto> UpdateAsync(Guid userId, Guid taskId, UpdateTaskRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var task = await taskRepository.GetByIdAsync(taskId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Task {taskId} not found.");

        var project = await projectRepository.GetByIdWithTasks(task.ProjectId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Project {task.ProjectId} not found.");

        if (request.Name != null)
        {
            var trimmedName = request.Name.Trim();
            var nameExists = await taskRepository.NameExistsForProject(project.Id, trimmedName, taskId, ct).ConfigureAwait(false);
            if (nameExists)
                throw new DuplicateTaskNameException($"A task with name '{trimmedName}' already exists in this project.");
            task.Rename(trimmedName, clock);
        }

        if (request.Status != null)
            task.SetStatus(TaskStatusWire.FromWire(request.Status), clock);

        if (request.Billable.HasValue)
            task.SetBillable(request.Billable.Value, clock);

        if (request.Assignee != null)
        {
            if (!project.TeamMembers.Contains(request.Assignee, StringComparer.OrdinalIgnoreCase))
                throw new AssigneeNotInTeamException($"Assignee '{request.Assignee}' must be in the project's team members.");
            task.Assign(request.Assignee, project.TeamMembers, clock);
        }

        if (request.EstimatedHours.HasValue)
            task.SetEstimate((decimal?)request.EstimatedHours.Value, clock);

        if (request.DueDate != null)
        {
            var due = DateOnly.Parse(request.DueDate, System.Globalization.CultureInfo.InvariantCulture);
            if (due < project.StartDate)
                throw new DomainException($"DueDate must be on or after the project start date ({project.StartDate:yyyy-MM-dd}).");
            task.SetDueDate(due, clock);
        }

        await taskRepository.SaveChangesAsync(ct).ConfigureAwait(false);

        var projectDto = await projectsQuery.GetSingle(userId, project.Id, ct).ConfigureAwait(false);
        var taskDto = projectDto?.Tasks.FirstOrDefault(t => t.Id == taskId);
        return taskDto ?? throw new NotFoundException($"Task {taskId} not found after update.");
    }

    public async Task SoftDeleteAsync(Guid userId, Guid taskId, CancellationToken ct)
    {
        var task = await taskRepository.GetByIdAsync(taskId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Task {taskId} not found.");

        task.SoftDelete(clock);
        await taskRepository.SaveChangesAsync(ct).ConfigureAwait(false);
    }
}
