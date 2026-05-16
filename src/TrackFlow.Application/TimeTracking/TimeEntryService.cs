using FluentValidation;
using TrackFlow.Application.Common;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Application.TimeTracking.Overlap;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Application.TimeTracking;

public sealed class TimeEntryService(
    ITimeEntryProjection projection,
    ITimeEntryRepository repository,
    IProjectRepository projects,
    EntryOverlapDetector overlapDetector,
    IClock clock) : ITimeEntryService
{
    public async Task<IReadOnlyList<TimeEntryDto>> ListByLocalDayAsync(
        Guid userId, DateOnly localDate, string timeZoneId, CancellationToken ct)
    {
        TimeZoneInfo tz;
        try
        {
            tz = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            throw new ValidationException($"Unknown time zone: '{timeZoneId}'.");
        }

        var localMidnight = localDate.ToDateTime(TimeOnly.MinValue);
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(localMidnight, tz);
        var toUtc = fromUtc.AddDays(1);

        return await projection.ListInUtcWindowAsync(userId, fromUtc, toUtc, ct).ConfigureAwait(false);
    }

    public async Task<TimeEntryDto> CreateManualAsync(
        Guid userId, CreateTimeEntryRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        Money? snapshotRate = ResolveRate(request.IsBillable, request.ProjectId, request.HourlyRate);

        // If billable and no rate resolved (no project), domain will throw — let it propagate
        if (request.IsBillable && snapshotRate is null && request.ProjectId.HasValue)
        {
            var project = await projects.GetByIdAsync(request.ProjectId.Value, userId, ct).ConfigureAwait(false);
            snapshotRate = project?.DefaultHourlyRate;
        }

        var range = new TimeRange(request.StartedAt, request.EndedAt);

        var overlap = await overlapDetector.CheckAsync(userId, range, excludeEntryId: null, ct).ConfigureAwait(false);
        if (overlap != OverlapResult.None)
            throw new OverlapException($"Interval overlaps an existing {(overlap == OverlapResult.OverlapsTimer ? "active timer" : "time entry")}.");

        var entry = TimeEntry.CreateManual(
            userId, range, request.Description ?? "",
            request.ProjectId, request.TaskId,
            request.IsBillable, snapshotRate, clock);

        await repository.AddAsync(entry, ct).ConfigureAwait(false);
        await repository.SaveChangesAsync(ct).ConfigureAwait(false);

        var dto = await projection.GetEntryDtoAsync(entry.Id, userId, ct).ConfigureAwait(false);
        return dto ?? throw new NotFoundException("Created entry not found after save.");
    }

    public async Task<TimeEntryDto> EditAsync(
        Guid userId, Guid entryId, UpdateTimeEntryRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var entry = await repository.GetByIdAsync(entryId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Time entry {entryId} not found.");

        var newRange = (request.StartedAt.HasValue && request.EndedAt.HasValue)
            ? new TimeRange(request.StartedAt.Value, request.EndedAt.Value)
            : entry.Range;

        var newIsBillable = request.IsBillable ?? entry.IsBillable;
        Money? newRate = request.HourlyRate.HasValue
            ? new Money(request.HourlyRate.Value, "USD")
            : entry.HourlyRate;

        if (newRange != entry.Range)
        {
            var overlap = await overlapDetector.CheckAsync(userId, newRange, excludeEntryId: entryId, ct).ConfigureAwait(false);
            if (overlap != OverlapResult.None)
                throw new OverlapException($"Interval overlaps an existing {(overlap == OverlapResult.OverlapsTimer ? "active timer" : "time entry")}.");
        }

        entry.Edit(newRange,
            request.Description ?? entry.Description,
            request.ProjectId ?? entry.ProjectId,
            request.TaskId ?? entry.ProjectTaskId,
            newIsBillable, newRate, clock);

        await repository.SaveChangesAsync(ct).ConfigureAwait(false);

        var dto = await projection.GetEntryDtoAsync(entry.Id, userId, ct).ConfigureAwait(false);
        return dto ?? throw new NotFoundException($"Entry {entryId} not found after update.");
    }

    public async Task SoftDeleteAsync(Guid userId, Guid entryId, CancellationToken ct)
    {
        var entry = await repository.GetByIdAsync(entryId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Time entry {entryId} not found.");

        entry.SoftDelete(clock);
        await repository.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private static Money? ResolveRate(bool isBillable, Guid? projectId, decimal? hourlyRate)
    {
        if (!isBillable) return null;
        return hourlyRate.HasValue ? new Money(hourlyRate.Value, "USD") : null;
    }
}
