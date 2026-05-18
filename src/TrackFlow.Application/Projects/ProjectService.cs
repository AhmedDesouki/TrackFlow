using TrackFlow.Application.Common;
using TrackFlow.Application.Projects.DTOs;
using TrackFlow.Application.Projects.Exceptions;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Application.Projects;

public sealed class ProjectService(
    IProjectRepository repository,
    IActiveTimerRepository activeTimers,
    IProjectReader reader,
    IClientRepository clients,
    IColorAccentAllocator colorAccent,
    IClientProjectsQuery projectsQuery,
    IClock clock) : IProjectService
{
    public Task<IReadOnlyList<ProjectOptionDto>> ListAsync(Guid userId, CancellationToken ct, bool includeInactive = false) =>
        reader.ListByUserAsync(userId, ct, includeInactive);

    public async Task<ProjectDto> Create(Guid userId, Guid clientId, DTOs.CreateProjectRequest req, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(req);

        var client = await clients.GetById(clientId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Client {clientId} not found.");

        var allUserProjects = await repository.ListByUserAsync(userId, ct).ConfigureAwait(false);
        var activeColors = allUserProjects
            .Where(p => p.ClientId == clientId && p.Status == ProjectStatus.Active)
            .Select(p => p.ColorAccent)
            .ToList();

        var assignedColor = colorAccent.Allocate(activeColors);

        var trimmedName = req.Name.Trim();
        var nameExists = await repository.NameExistsForClient(clientId, trimmedName, null, ct).ConfigureAwait(false);
        if (nameExists)
            throw new DuplicateProjectNameException(trimmedName);

        var status = req.Status != null ? ProjectStatusWire.FromWire(req.Status) : ProjectStatus.Active;
        var budget = req.Budget.Type == "time"
            ? Budget.Hours(req.Budget.Amount)
            : Budget.Money(req.Budget.Amount);
        Money? rate = req.HourlyRate > 0 ? new Money((decimal)req.HourlyRate, "USD") : null;

        var project = Project.Create(
            userId,
            clientId,
            trimmedName,
            req.Description?.Trim() ?? "",
            status,
            budget,
            rate,
            DateOnly.Parse(req.StartDate, System.Globalization.CultureInfo.InvariantCulture),
            DateOnly.Parse(req.Deadline, System.Globalization.CultureInfo.InvariantCulture),
            req.TeamMembers ?? [],
            assignedColor,
            clock);

        await repository.AddAsync(project, ct).ConfigureAwait(false);
        await repository.SaveChangesAsync(ct).ConfigureAwait(false);

        var dto = await projectsQuery.GetSingle(userId, project.Id, ct).ConfigureAwait(false);
        return dto ?? throw new NotFoundException($"Project {project.Id} not found after create.");
    }

    public async Task<ProjectDto> Update(Guid userId, Guid projectId, DTOs.UpdateProjectRequest req, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(req);

        var project = await repository.GetByIdWithTasks(projectId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Project {projectId} not found.");

        if (req.Name != null)
        {
            var trimmedName = req.Name.Trim();
            var nameExists = await repository.NameExistsForClient(project.ClientId, trimmedName, projectId, ct).ConfigureAwait(false);
            if (nameExists)
                throw new DuplicateProjectNameException(trimmedName);
            project.Rename(trimmedName, clock);
        }

        if (req.Description != null)
            project.UpdateDescription(req.Description, clock);

        if (req.Status != null)
            project.SetStatus(ProjectStatusWire.FromWire(req.Status), clock);

        if (req.Budget != null)
        {
            var newBudget = req.Budget.Type == "time"
                ? Budget.Hours(req.Budget.Amount)
                : Budget.Money(req.Budget.Amount);
            project.ChangeBudget(newBudget, clock);
        }

        if (req.HourlyRate.HasValue)
        {
            var newRate = req.HourlyRate.Value >= 0
                ? new Money((decimal)req.HourlyRate.Value, "USD")
                : null;
            project.UpdateRate(newRate, clock);
        }

        if (req.StartDate != null)
        {
            var hasEntries = await repository.HasAnyTimeEntries(projectId, ct).ConfigureAwait(false);
            if (hasEntries)
                throw new DomainException("StartDate cannot be changed after time entries have been logged.");

            var newStart = DateOnly.Parse(req.StartDate, System.Globalization.CultureInfo.InvariantCulture);
            var endDate = req.Deadline != null
                ? DateOnly.Parse(req.Deadline, System.Globalization.CultureInfo.InvariantCulture)
                : project.Deadline;
            project.Reschedule(newStart, endDate, clock);
        }
        else if (req.Deadline != null)
        {
            var newDeadline = DateOnly.Parse(req.Deadline, System.Globalization.CultureInfo.InvariantCulture);
            project.Reschedule(project.StartDate, newDeadline, clock);
        }

        if (req.TeamMembers != null)
            project.SetTeamMembers(req.TeamMembers, project.Tasks, clock);

        if (req.ColorAccent != null)
            project.Recolor(req.ColorAccent, clock);

        await repository.SaveChangesAsync(ct).ConfigureAwait(false);

        var dto = await projectsQuery.GetSingle(userId, projectId, ct).ConfigureAwait(false);
        return dto ?? throw new NotFoundException($"Project {projectId} not found after update.");
    }

    public Task<ProjectDto?> GetById(Guid userId, Guid projectId, CancellationToken ct) =>
        projectsQuery.GetSingle(userId, projectId, ct);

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
