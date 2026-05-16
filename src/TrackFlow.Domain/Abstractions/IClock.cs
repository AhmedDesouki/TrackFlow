namespace TrackFlow.Domain.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
