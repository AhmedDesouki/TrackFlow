using TrackFlow.Application.Common;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Application.TimeTracking;

public sealed class TimerService(
    IActiveTimerRepository timers,
    ITimeEntryRepository entries,
    IProjectRepository projects,
    ITimerEventRepository events,
    IClock clock,
    ITimerProjection projection) : ITimerService
{
    public Task<ActiveTimerDto?> GetActiveAsync(Guid userId, CancellationToken ct) =>
        projection.GetActiveTimerDtoAsync(userId, ct);

    public async Task<(ActiveTimerDto Dto, bool Created)> StartAsync(Guid userId, StartTimerRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        Money? snapshotRate = null;
        if ((request.IsBillable ?? false) && request.ProjectId.HasValue)
        {
            var project = await projects.GetByIdAsync(request.ProjectId.Value, userId, ct).ConfigureAwait(false);
            snapshotRate = project?.HourlyRate;
        }

        var timer = ActiveTimer.Start(
            userId,
            request.ProjectId,
            request.TaskId,
            request.Description ?? "",
            request.IsBillable ?? false,
            snapshotRate,
            clock);

        var created = await timers.AddIfNoneActiveAsync(timer, ct).ConfigureAwait(false);

        if (created)
        {
            await events.AppendAsync(
                TimerEvent.LogStart(
                    userId, timer.ProjectId, timer.ProjectTaskId,
                    timer.IsBillable, timer.HourlyRate, timer.Description, clock),
                ct).ConfigureAwait(false);
        }

        var dto = await projection.GetActiveTimerDtoAsync(userId, ct).ConfigureAwait(false);
        return (dto!, created);
    }

    public async Task<TimeEntryDto> StopAsync(Guid userId, CancellationToken ct)
    {
        var timer = await timers.GetByUserAsync(userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("No active timer found.");

        // Domain method validates clock > StartedAt; throws ZeroElapsedDomainException otherwise
        var entry = timer.Stop(clock);

        await entries.AddAsync(entry, ct).ConfigureAwait(false);
        await timers.RemoveAsync(timer, ct).ConfigureAwait(false);
        await events.AppendAsync(
            TimerEvent.LogStop(
                userId, timer.ProjectId, timer.ProjectTaskId,
                timer.IsBillable, timer.HourlyRate, timer.Description, clock),
            ct).ConfigureAwait(false);
        await timers.SaveChangesAsync(ct).ConfigureAwait(false);

        var dto = await projection.GetTimeEntryDtoAsync(entry.Id, userId, ct).ConfigureAwait(false);
        return dto ?? throw new NotFoundException("Stopped entry not found after save.");
    }

    public async Task<ActiveTimerDto> UpdateAsync(Guid userId, UpdateTimerRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var timer = await timers.GetByUserAsync(userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("No active timer found.");

        var newRate = request.HourlyRate.HasValue
            ? new Money(request.HourlyRate.Value, "USD")
            : timer.HourlyRate;

        timer.UpdateAssignment(
            request.Description ?? timer.Description,
            request.ProjectId ?? timer.ProjectId,
            request.TaskId ?? timer.ProjectTaskId,
            request.IsBillable ?? timer.IsBillable,
            newRate,
            clock);

        await timers.SaveChangesAsync(ct).ConfigureAwait(false);

        var dto = await projection.GetActiveTimerDtoAsync(userId, ct).ConfigureAwait(false);
        return dto ?? throw new NotFoundException("Active timer not found after update.");
    }
}
