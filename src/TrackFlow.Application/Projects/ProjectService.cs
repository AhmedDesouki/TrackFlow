using TrackFlow.Application.Common;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Application.Projects;

public sealed class ProjectService(
    IProjectRepository repository,
    IActiveTimerRepository activeTimers,
    IProjectReader reader,
    IClock clock) : IProjectService
{
    public Task<IReadOnlyList<ProjectOptionDto>> ListAsync(Guid userId, CancellationToken ct) =>
        reader.ListByUserAsync(userId, ct);

    public async Task<ProjectOptionDto> CreateAsync(Guid userId, CreateProjectRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        Money? rate = request.DefaultHourlyRate.HasValue
            ? new Money(request.DefaultHourlyRate.Value, "USD")
            : null;

        var project = Project.Create(
            userId,
            Guid.NewGuid(),
            request.Name,
            "",
            ProjectStatus.Active,
            Budget.Hours(1),
            rate,
            DateOnly.FromDateTime(DateTime.UtcNow),
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            [],
            request.Color,
            clock);
        await repository.AddAsync(project, ct).ConfigureAwait(false);
        await repository.SaveChangesAsync(ct).ConfigureAwait(false);

        return new ProjectOptionDto(
            project.Id,
            project.Name,
            null,
            project.ColorAccent,
            project.HourlyRate?.Amount,
            []);
    }

    public async Task<ProjectOptionDto> UpdateAsync(Guid userId, Guid projectId, UpdateProjectRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var project = await repository.GetByIdAsync(projectId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Project {projectId} not found.");

        if (request.Name is not null)
            project.Rename(request.Name, clock);
        if (request.Color is not null)
            project.Recolor(request.Color, clock);
        if (request.DefaultHourlyRate.HasValue)
            project.UpdateRate(new Money(request.DefaultHourlyRate.Value, "USD"), clock);

        await repository.SaveChangesAsync(ct).ConfigureAwait(false);

        var dto = await reader.GetByIdAsync(project.Id, userId, ct).ConfigureAwait(false);
        return dto ?? throw new NotFoundException($"Project {projectId} not found after update.");
    }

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
