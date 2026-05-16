using System.Globalization;
using FluentValidation;
using TrackFlow.Application.Common;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Application.TimeTracking;

public sealed class TimesheetService(
    ITimesheetWeekQuery weekQuery,
    ITimeEntryRepository entries,
    IProjectRepository projects,
    IProjectTaskRepository tasks,
    IClock clock) : ITimesheetService
{
    // ── ReadWeekAsync ─────────────────────────────────────────────────────────

    public async Task<TimesheetWeekDto> ReadWeekAsync(
        Guid userId, DateOnly weekStarting, string timeZoneId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(timeZoneId);

        if (weekStarting.DayOfWeek != DayOfWeek.Monday)
            throw new ValidationException(
                $"weekStarting must be a Monday; '{weekStarting:yyyy-MM-dd}' is a {weekStarting.DayOfWeek}.");

        TimeZoneInfo tz;
        try { tz = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId); }
        catch (TimeZoneNotFoundException)
        {
            throw new ValidationException($"Unknown time zone: '{timeZoneId}'.");
        }

        return await weekQuery.ReadAsync(userId, weekStarting, tz, ct).ConfigureAwait(false);
    }

    // ── UpdateCellAsync ───────────────────────────────────────────────────────

    public async Task<UpdateTimesheetCellResult> UpdateCellAsync(
        Guid userId, UpdateTimesheetCellRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        TimeZoneInfo tz;
        try { tz = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZone); }
        catch (TimeZoneNotFoundException)
        {
            throw new ValidationException($"Unknown time zone: '{request.TimeZone}'.");
        }

        // Quantize to nearest 0.25 h
        var rounded = Math.Round(request.HoursValue * 4m, MidpointRounding.AwayFromZero) / 4m;

        // Compute UTC day window for the requested local date
        var localMidnight = request.LocalDate.ToDateTime(TimeOnly.MinValue);
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(localMidnight, tz);
        var toUtc = fromUtc.AddDays(1);

        // Load all entries for the user on that day
        var dayEntries = await entries
            .ListInUtcWindowAsync(userId, fromUtc, toUtc, ct)
            .ConfigureAwait(false);

        // Candidate entries: same project+task combination
        var candidates = dayEntries
            .Where(e => e.ProjectId == request.ProjectId && e.ProjectTaskId == request.TaskId)
            .ToList();

        // Confirmation gate: 2+ candidates require an explicit confirmed count
        if (candidates.Count >= 2)
        {
            var confirmed = request.ConfirmedReplacementCount;
            if (confirmed is null || confirmed != candidates.Count)
                throw new ConfirmationRequiredException(candidates.Count);
        }

        var replacedIds = candidates.Select(e => e.Id).ToList();

        // Soft-delete every candidate
        foreach (var candidate in candidates)
            candidate.SoftDelete(clock);

        // If hoursValue is 0 → clear cell (no new entry)
        if (rounded == 0m)
        {
            await entries.SaveChangesAsync(ct).ConfigureAwait(false);
            return new UpdateTimesheetCellResult(null, 0m, replacedIds);
        }

        // Resolve project (must exist and belong to this user)
        var project = await projects.GetByIdAsync(request.ProjectId, userId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Project {request.ProjectId} not found.");

        // Resolve task if provided
        bool isBillable;
        Money? snapshotRate = null;
        if (request.TaskId.HasValue)
        {
            var task = await tasks.GetByIdAsync(request.TaskId.Value, userId, ct).ConfigureAwait(false)
                ?? throw new NotFoundException($"Task {request.TaskId} not found.");
            isBillable = task.IsBillable;
        }
        else
        {
            isBillable = false;
        }

        if (isBillable && project.DefaultHourlyRate is not null)
            snapshotRate = project.DefaultHourlyRate;

        // Build bucket entry description
        string description;
        if (candidates.Count == 0)
            description = string.Empty;
        else if (candidates.Count == 1)
            description = candidates[0].Description;
        else
        {
            var n = candidates.Count;
            var concatenated = string.Join("; ", candidates.Select(e => e.Description));
            description = $"Merged from {n.ToString(CultureInfo.InvariantCulture)} entries: {concatenated}";
        }

        // Bucket entry: startedAt = 09:00 local → UTC, endedAt = start + hours
        var bucketStart = TimeZoneInfo.ConvertTimeToUtc(
            request.LocalDate.ToDateTime(new TimeOnly(9, 0)), tz);
        var bucketEnd = bucketStart.AddSeconds((double)(rounded * 3600m));

        var newEntry = TimeEntry.CreateManual(
            userId,
            new TimeRange(bucketStart, bucketEnd),
            description,
            request.ProjectId,
            request.TaskId,
            isBillable,
            snapshotRate,
            clock);

        await entries.AddAsync(newEntry, ct).ConfigureAwait(false);
        await entries.SaveChangesAsync(ct).ConfigureAwait(false);

        return new UpdateTimesheetCellResult(newEntry.Id, rounded, replacedIds);
    }
}
