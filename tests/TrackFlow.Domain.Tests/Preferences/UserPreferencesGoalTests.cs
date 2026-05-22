using FluentAssertions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.Preferences;

namespace TrackFlow.Domain.Tests.Preferences;

public sealed class UserPreferencesGoalTests
{
    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow { get; } = now;
    }

    private static readonly DateTimeOffset Now = new(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);
    private static readonly IClock Clock = new FixedClock(Now);
    private static readonly FixedClock LaterClock = new FixedClock(Now.AddHours(1));

    private static UserPreferences MakePrefs() => UserPreferences.ForUser(Guid.NewGuid(), Clock);

    [Fact]
    public void ForUser_Initializes_DailyHoursGoal_To_8()
    {
        var prefs = MakePrefs();
        prefs.DailyHoursGoal.Should().Be(8);
    }

    [Fact]
    public void SetDailyHoursGoal_8_Succeeds_And_BumpsUpdatedAt()
    {
        var prefs = MakePrefs();
        prefs.SetDailyHoursGoal(8, LaterClock);
        prefs.DailyHoursGoal.Should().Be(8);
        prefs.Timestamps.UpdatedAt.Should().Be(LaterClock.UtcNow);
    }

    [Fact]
    public void SetDailyHoursGoal_1_Succeeds()
    {
        var prefs = MakePrefs();
        prefs.SetDailyHoursGoal(1, LaterClock);
        prefs.DailyHoursGoal.Should().Be(1);
    }

    [Fact]
    public void SetDailyHoursGoal_24_Succeeds()
    {
        var prefs = MakePrefs();
        prefs.SetDailyHoursGoal(24, LaterClock);
        prefs.DailyHoursGoal.Should().Be(24);
    }

    [Fact]
    public void SetDailyHoursGoal_0_Throws_DomainException() =>
        FluentActions.Invoking(() => MakePrefs().SetDailyHoursGoal(0, LaterClock))
            .Should().Throw<DomainException>();

    [Fact]
    public void SetDailyHoursGoal_25_Throws_DomainException() =>
        FluentActions.Invoking(() => MakePrefs().SetDailyHoursGoal(25, LaterClock))
            .Should().Throw<DomainException>();

    [Fact]
    public void SetDailyHoursGoal_Negative_Throws_DomainException() =>
        FluentActions.Invoking(() => MakePrefs().SetDailyHoursGoal(-1, LaterClock))
            .Should().Throw<DomainException>();

    [Fact]
    public void SetDailyHoursGoal_NullClock_Throws_ArgumentNullException() =>
        FluentActions.Invoking(() => MakePrefs().SetDailyHoursGoal(8, null!))
            .Should().Throw<ArgumentNullException>();
}
