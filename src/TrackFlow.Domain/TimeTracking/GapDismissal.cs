using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.TimeTracking;

public sealed class GapDismissal
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string GapKey { get; private set; } = "";
    public DateOnly LocalDate { get; private set; }
    public DateTimeOffset DismissedAt { get; private set; }
    public Timestamps Timestamps { get; private set; } = null!;
    public bool IsDeleted { get; private set; }

    private GapDismissal() { }

    public static GapDismissal Create(Guid userId, string gapKey, DateOnly localDate, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (string.IsNullOrEmpty(gapKey) || gapKey.Length != 64)
            throw new DomainException("GapKey must be exactly 64 characters (SHA-256 hex).");

        var now = clock.UtcNow;
        return new GapDismissal
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            GapKey = gapKey,
            LocalDate = localDate,
            DismissedAt = now,
            Timestamps = Timestamps.New(clock),
            IsDeleted = false
        };
    }
}
