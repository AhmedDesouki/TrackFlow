using TrackFlow.Domain.Common;

namespace TrackFlow.Domain.ValueObjects;

public sealed record TimeRange
{
    public DateTimeOffset StartedAt { get; }
    public DateTimeOffset EndedAt { get; }

    public TimeRange(DateTimeOffset startedAt, DateTimeOffset endedAt)
    {
        var startUtc = startedAt.ToUniversalTime();
        var endUtc = endedAt.ToUniversalTime();
        if (endUtc <= startUtc)
            throw new DomainException("EndedAt must be after StartedAt.");
        StartedAt = startUtc;
        EndedAt = endUtc;
    }

    public long DurationSeconds => (long)(EndedAt - StartedAt).TotalSeconds;

    public bool OverlapsHalfOpen(TimeRange other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return StartedAt < other.EndedAt && EndedAt > other.StartedAt;
    }

    public TimeRange WithEnd(DateTimeOffset newEnd) => new(StartedAt, newEnd);
}
