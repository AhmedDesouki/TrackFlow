using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.TimeTracking;

public sealed class TimeEntry
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public TimeRange Range { get; private set; } = null!;
    public string Description { get; private set; } = "";
    public Guid? ProjectId { get; private set; }
    public Guid? ProjectTaskId { get; private set; }
    public bool IsBillable { get; private set; }
    public Money? HourlyRate { get; private set; }
    public Money? Earnings { get; private set; }
    public Timestamps Timestamps { get; private set; } = null!;
    public bool IsDeleted { get; private set; }

    private TimeEntry() { }

    public static TimeEntry CreateManual(
        Guid userId,
        TimeRange range,
        string description,
        Guid? projectId,
        Guid? taskId,
        bool isBillable,
        Money? snapshotRate,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(range);
        ArgumentNullException.ThrowIfNull(clock);

        if (isBillable && snapshotRate is null)
            throw new DomainException("A billable time entry must have an hourly rate.");

        var earnings = isBillable && snapshotRate is not null
            ? snapshotRate * (range.DurationSeconds / 3600m)
            : null;

        return new TimeEntry
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Range = range,
            Description = description?.Trim() ?? "",
            ProjectId = projectId,
            ProjectTaskId = taskId,
            IsBillable = isBillable,
            HourlyRate = isBillable ? snapshotRate : null,
            Earnings = earnings,
            Timestamps = Timestamps.New(clock),
            IsDeleted = false
        };
    }

    public static TimeEntry CreateFromTimer(ActiveTimer timer, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(timer);
        ArgumentNullException.ThrowIfNull(clock);
        var range = new TimeRange(timer.StartedAt, clock.UtcNow);
        return CreateManual(
            timer.UserId,
            range,
            timer.Description,
            timer.ProjectId,
            timer.ProjectTaskId,
            timer.IsBillable,
            timer.HourlyRate,
            clock);
    }

    public void Edit(
        TimeRange newRange,
        string newDescription,
        Guid? newProjectId,
        Guid? newTaskId,
        bool newIsBillable,
        Money? newRate,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(newRange);
        ArgumentNullException.ThrowIfNull(clock);

        if (newIsBillable && newRate is null)
            throw new DomainException("A billable time entry must have an hourly rate.");

        Range = newRange;
        Description = newDescription?.Trim() ?? "";
        ProjectId = newProjectId;
        ProjectTaskId = newTaskId;
        IsBillable = newIsBillable;
        HourlyRate = newIsBillable ? newRate : null;
        Earnings = newIsBillable && newRate is not null
            ? newRate * (newRange.DurationSeconds / 3600m)
            : null;
        Timestamps = Timestamps.Touch(clock);
    }

    public void SoftDelete(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (IsDeleted) return;
        IsDeleted = true;
        Timestamps = Timestamps.Touch(clock);
    }
}
