using TrackFlow.Application.Common;
using TrackFlow.Application.Projects.DTOs;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;

namespace TrackFlow.Application.Projects;

public sealed class ProjectService(
    IProjectRepository repository,
    IActiveTimerRepository activeTimers,
    IProjectReader reader,
    IClock clock) : IProjectService
{
    public Task<IReadOnlyList<ProjectOptionDto>> ListAsync(Guid userId, CancellationToken ct) =>
        reader.ListByUserAsync(userId, ct);

    public Task<ProjectDto> Create(Guid userId, Guid clientId, DTOs.CreateProjectRequest req, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in T089.");

    public Task<ProjectDto> Update(Guid userId, Guid projectId, DTOs.UpdateProjectRequest req, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in T089.");

    public Task<ProjectDto?> GetById(Guid userId, Guid projectId, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in T089.");

    public async Task SoftDeleteAsync(Guid userId, Guid projectId, CancellationToken ct)
    {
        var project = await repository.GetByIdAsync(projectId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Project {projectId} not found.");

        var activeTimer = await activeTimers.GetByUserAsync(userId, ct).ConfigureAwait(false);
        if (activeTimer?.ProjectId == projectId)
            activeTimer.DetachProject(clock);

        project.SoftDelete(clock);
        await repository.SaveChangesAsync(ct).ConfigureAwait(false);
    }
}
