using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Infrastructure.Time;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
