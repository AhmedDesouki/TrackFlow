using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Preferences;

public sealed class UserPreferences
{
    public Guid UserId { get; private set; }
    public Guid? LastSelectedClientId { get; private set; }
    public int DailyHoursGoal { get; private set; }
    public Timestamps Timestamps { get; private set; } = null!;
    public bool IsDeleted { get; private set; }

    private UserPreferences() { }

    public static UserPreferences ForUser(Guid userId, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (userId == Guid.Empty)
            throw new DomainException("UserId must not be empty.");
        return new UserPreferences
        {
            UserId = userId,
            LastSelectedClientId = null,
            DailyHoursGoal = 8,
            Timestamps = Timestamps.New(clock),
            IsDeleted = false
        };
    }

    public void SetLastSelectedClient(Guid? clientId, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        LastSelectedClientId = clientId;
        Timestamps = Timestamps.Touch(clock);
    }

    public void SetDailyHoursGoal(int value, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (value < 1 || value > 24)
            throw new DomainException("DailyHoursGoal must be between 1 and 24.");
        DailyHoursGoal = value;
        Timestamps = Timestamps.Touch(clock);
    }
}
