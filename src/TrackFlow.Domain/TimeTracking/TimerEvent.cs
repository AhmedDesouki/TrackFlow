using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.TimeTracking;

public sealed class TimerEvent
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public TimerEventKind Kind { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public Guid? ProjectId { get; private set; }
    public Guid? ProjectTaskId { get; private set; }
    public bool IsBillable { get; private set; }
    public Money? HourlyRate { get; private set; }
    public string Description { get; private set; } = "";
    public Timestamps Timestamps { get; private set; } = null!;
    public bool IsDeleted { get; private set; }

    private TimerEvent() { }

    public static TimerEvent LogStart(
        Guid userId,
        Guid? projectId,
        Guid? taskId,
        bool isBillable,
        Money? hourlyRate,
        string description,
        IClock clock) =>
        Create(TimerEventKind.Start, userId, projectId, taskId, isBillable, hourlyRate, description, clock);

    public static TimerEvent LogStop(
        Guid userId,
        Guid? projectId,
        Guid? taskId,
        bool isBillable,
        Money? hourlyRate,
        string description,
        IClock clock) =>
        Create(TimerEventKind.Stop, userId, projectId, taskId, isBillable, hourlyRate, description, clock);

    private static TimerEvent Create(
        TimerEventKind kind,
        Guid userId,
        Guid? projectId,
        Guid? taskId,
        bool isBillable,
        Money? hourlyRate,
        string description,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);

        if (userId == Guid.Empty)
            throw new DomainException("UserId must not be empty.");

        var trimmed = description?.Trim() ?? "";
        if (trimmed.Length > 2000)
            throw new DomainException("Description must not exceed 2000 characters.");

        return new TimerEvent
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Kind = kind,
            OccurredAt = clock.UtcNow,
            ProjectId = projectId,
            ProjectTaskId = taskId,
            IsBillable = isBillable,
            HourlyRate = hourlyRate,
            Description = trimmed,
            Timestamps = Timestamps.New(clock),
            IsDeleted = false
        };
    }
}
