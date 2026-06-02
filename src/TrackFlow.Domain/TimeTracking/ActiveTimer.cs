using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.TimeTracking;

public sealed class ActiveTimer
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public string Description { get; private set; } = "";
    public Guid? ProjectId { get; private set; }
    public Guid? ProjectTaskId { get; private set; }
    public bool IsBillable { get; private set; }
    public Money? HourlyRate { get; private set; }
    public bool IsActive { get; private set; } = true;
    public Timestamps Timestamps { get; private set; } = null!;

    private ActiveTimer() { }

    public static ActiveTimer Start(
        Guid userId,
        Guid? projectId,
        Guid? taskId,
        string description,
        bool isBillable,
        Money? snapshotRate,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (isBillable && snapshotRate is null)
            throw new DomainException("A billable timer must have an hourly rate.");

        return new ActiveTimer
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            StartedAt = clock.UtcNow,
            Description = description?.Trim() ?? "",
            ProjectId = projectId,
            ProjectTaskId = taskId,
            IsBillable = isBillable,
            HourlyRate = isBillable ? snapshotRate : null,
            IsActive = true,
            Timestamps = Timestamps.New(clock)
        };
    }

    public void UpdateAssignment(
        string newDescription,
        Guid? newProjectId,
        Guid? newTaskId,
        bool newIsBillable,
        Money? newRate,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (newIsBillable && newRate is null)
            throw new DomainException("A billable timer must have an hourly rate.");

        Description = newDescription?.Trim() ?? "";
        ProjectId = newProjectId;
        ProjectTaskId = newTaskId;
        IsBillable = newIsBillable;
        HourlyRate = newIsBillable ? newRate : null;
        Timestamps = Timestamps.Touch(clock);
    }

    public void DetachProject(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ProjectId = null;
        ProjectTaskId = null;
        Timestamps = Timestamps.Touch(clock);
    }

    public TimeEntry Stop(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (clock.UtcNow <= StartedAt)
            throw new ZeroElapsedDomainException();
        IsActive = false;
        return TimeEntry.CreateFromTimer(this, clock);
    }
}

public sealed class ZeroElapsedDomainException : DomainException
{
    public ZeroElapsedDomainException() : base("Timer has zero or negative elapsed time.") { }
    public ZeroElapsedDomainException(string message) : base(message) { }
    public ZeroElapsedDomainException(string message, Exception innerException) : base(message, innerException) { }
}
