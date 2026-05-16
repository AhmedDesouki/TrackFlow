using FluentAssertions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Tests.TimeTracking;

public sealed class TimeEntryTests
{
    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private static readonly DateTimeOffset Base = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly IClock Clock = new FakeClock(Base);
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void CreateManual_NonBillable_HappyPath()
    {
        var range = new TimeRange(Base, Base.AddHours(1));
        var entry = TimeEntry.CreateManual(UserId, range, "Meeting", null, null, false, null, Clock);

        entry.Id.Should().NotBeEmpty();
        entry.IsBillable.Should().BeFalse();
        entry.HourlyRate.Should().BeNull();
        entry.Earnings.Should().BeNull();
        entry.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void CreateManual_Billable_HappyPath()
    {
        var range = new TimeRange(Base, Base.AddSeconds(5400)); // 1.5 hours
        var rate = new Money(120m, "USD");
        var entry = TimeEntry.CreateManual(UserId, range, "Dev", null, null, true, rate, Clock);

        entry.IsBillable.Should().BeTrue();
        entry.HourlyRate!.Amount.Should().Be(120m);
        entry.Earnings!.Amount.Should().Be(180m); // 5400s = 1.5h @ $120
    }

    [Fact]
    public void CreateManual_BillableWithoutRate_Throws()
    {
        var range = new TimeRange(Base, Base.AddHours(1));
        var act = () => TimeEntry.CreateManual(UserId, range, "", null, null, true, null, Clock);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void CreateManual_EarningsIsNull_WhenNotBillable()
    {
        var range = new TimeRange(Base, Base.AddHours(1));
        var entry = TimeEntry.CreateManual(UserId, range, "", null, null, false, null, Clock);
        entry.Earnings.Should().BeNull();
    }

    [Fact]
    public void CreateManual_EarningsComputation_5400SecAt120PerHour()
    {
        var range = new TimeRange(Base, Base.AddSeconds(5400));
        var rate = new Money(120m, "USD");
        var entry = TimeEntry.CreateManual(UserId, range, "", null, null, true, rate, Clock);
        entry.Earnings!.Amount.Should().Be(180m);
    }

    [Fact]
    public void Edit_RecomputesEarnings()
    {
        var range = new TimeRange(Base, Base.AddHours(1));
        var rate = new Money(100m, "USD");
        var entry = TimeEntry.CreateManual(UserId, range, "Dev", null, null, true, rate, Clock);

        var newRange = new TimeRange(Base, Base.AddHours(2));
        entry.Edit(newRange, "Dev2", null, null, true, new Money(50m, "USD"), Clock);

        entry.Earnings!.Amount.Should().Be(100m); // 2h @ $50
    }

    [Fact]
    public void SoftDelete_IsIdempotent()
    {
        var range = new TimeRange(Base, Base.AddHours(1));
        var entry = TimeEntry.CreateManual(UserId, range, "", null, null, false, null, Clock);

        entry.SoftDelete(Clock);
        entry.SoftDelete(Clock);
        entry.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Edit_BillableWithoutRate_Throws()
    {
        var range = new TimeRange(Base, Base.AddHours(1));
        var entry = TimeEntry.CreateManual(UserId, range, "", null, null, false, null, Clock);
        var act = () => entry.Edit(range, "", null, null, true, null, Clock);
        act.Should().Throw<DomainException>();
    }
}
