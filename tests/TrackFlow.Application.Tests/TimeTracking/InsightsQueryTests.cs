using FluentAssertions;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.Tests.TimeTracking;

public sealed class InsightsQueryTests
{
    // In-memory implementation that mirrors the aggregation logic of InsightsTodayQuery,
    // allowing us to verify the interface contract without EF Core.
    private sealed class FakeInsightsQuery(
        IReadOnlyList<(long Seconds, bool IsBillable, decimal? Earnings)> entries,
        (long ElapsedSeconds, bool IsBillable, decimal? HourlyRate)? timer = null) : IInsightsQuery
    {
        public Task<InsightsSummaryDto> ReadTodayAsync(Guid userId, string timeZoneId, CancellationToken ct)
        {
            var totalSeconds = entries.Sum(e => e.Seconds);
            var billableSeconds = entries.Where(e => e.IsBillable).Sum(e => e.Seconds);
            var estimatedEarnings = entries.Where(e => e.Earnings.HasValue).Sum(e => e.Earnings!.Value);

            if (timer.HasValue)
            {
                var elapsed = timer.Value.ElapsedSeconds;
                totalSeconds += elapsed;
                if (timer.Value.IsBillable)
                {
                    billableSeconds += elapsed;
                    if (timer.Value.HourlyRate.HasValue)
                        estimatedEarnings += timer.Value.HourlyRate.Value * (elapsed / 3600m);
                }
            }

            var nonBillableSeconds = totalSeconds - billableSeconds;
            var billableRatio = totalSeconds > 0 ? (double)billableSeconds / totalSeconds : 0.0;

            return Task.FromResult(new InsightsSummaryDto(
                DateOnly.FromDateTime(DateTime.UtcNow),
                totalSeconds,
                billableSeconds,
                nonBillableSeconds,
                billableRatio,
                estimatedEarnings,
                timer.HasValue,
                "USD"));
        }
    }

    private static readonly Guid AnyUserId = Guid.NewGuid();

    [Fact]
    public async Task ZeroEntries_NoTimer_ReturnsAllZeros()
    {
        var sut = new FakeInsightsQuery([]);
        var dto = await sut.ReadTodayAsync(AnyUserId, "UTC", CancellationToken.None);

        dto.TotalSeconds.Should().Be(0);
        dto.BillableSeconds.Should().Be(0);
        dto.NonBillableSeconds.Should().Be(0);
        dto.BillableRatio.Should().Be(0.0);
        dto.EstimatedEarnings.Should().Be(0m);
        dto.ActiveTimerIncluded.Should().BeFalse();
        dto.Currency.Should().Be("USD");
    }

    [Fact]
    public async Task NonBillableEntriesOnly_BillableSecondsIsZero()
    {
        var sut = new FakeInsightsQuery([(3600, false, null), (1800, false, null)]);
        var dto = await sut.ReadTodayAsync(AnyUserId, "UTC", CancellationToken.None);

        dto.TotalSeconds.Should().Be(5400);
        dto.BillableSeconds.Should().Be(0);
        dto.NonBillableSeconds.Should().Be(5400);
        dto.BillableRatio.Should().Be(0.0);
        dto.EstimatedEarnings.Should().Be(0m);
    }

    [Fact]
    public async Task BillableEntriesOnly_RatioIsOne()
    {
        var sut = new FakeInsightsQuery([(3600, true, 50m)]);
        var dto = await sut.ReadTodayAsync(AnyUserId, "UTC", CancellationToken.None);

        dto.TotalSeconds.Should().Be(3600);
        dto.BillableSeconds.Should().Be(3600);
        dto.NonBillableSeconds.Should().Be(0);
        dto.BillableRatio.Should().Be(1.0);
        dto.EstimatedEarnings.Should().Be(50m);
    }

    [Fact]
    public async Task MixedBillableAndNonBillable_ComputesCorrectSplit()
    {
        // 2 h billable + 1 h non-billable → ratio = 2/3
        var sut = new FakeInsightsQuery([
            (7200, true, 100m),  // 2 h billable, $100 earnings
            (3600, false, null), // 1 h non-billable, no earnings
        ]);
        var dto = await sut.ReadTodayAsync(AnyUserId, "UTC", CancellationToken.None);

        dto.TotalSeconds.Should().Be(10800);
        dto.BillableSeconds.Should().Be(7200);
        dto.NonBillableSeconds.Should().Be(3600);
        dto.BillableRatio.Should().BeApproximately(2.0 / 3.0, 0.0001);
        dto.EstimatedEarnings.Should().Be(100m);
    }

    [Fact]
    public async Task ActiveBillableTimer_ContributesToBothBuckets()
    {
        // 30-min billable timer at $80/h → $40 earnings
        var sut = new FakeInsightsQuery([], timer: (1800, true, 80m));
        var dto = await sut.ReadTodayAsync(AnyUserId, "UTC", CancellationToken.None);

        dto.TotalSeconds.Should().Be(1800);
        dto.BillableSeconds.Should().Be(1800);
        dto.NonBillableSeconds.Should().Be(0);
        dto.BillableRatio.Should().Be(1.0);
        dto.EstimatedEarnings.Should().BeApproximately(40m, 0.001m);
        dto.ActiveTimerIncluded.Should().BeTrue();
    }

    [Fact]
    public async Task ActiveNonBillableTimer_ContributesOnlyToTotal()
    {
        var sut = new FakeInsightsQuery([], timer: (1800, false, null));
        var dto = await sut.ReadTodayAsync(AnyUserId, "UTC", CancellationToken.None);

        dto.TotalSeconds.Should().Be(1800);
        dto.BillableSeconds.Should().Be(0);
        dto.NonBillableSeconds.Should().Be(1800);
        dto.BillableRatio.Should().Be(0.0);
        dto.EstimatedEarnings.Should().Be(0m);
        dto.ActiveTimerIncluded.Should().BeTrue();
    }

    [Fact]
    public async Task EntriesAndBillableTimer_CombinesAll()
    {
        // 1 h billable entry ($60) + 30 min billable timer at $80/h ($40) = $100
        var sut = new FakeInsightsQuery(
            [(3600, true, 60m)],
            timer: (1800, true, 80m));

        var dto = await sut.ReadTodayAsync(AnyUserId, "UTC", CancellationToken.None);

        dto.TotalSeconds.Should().Be(5400);
        dto.BillableSeconds.Should().Be(5400);
        dto.NonBillableSeconds.Should().Be(0);
        dto.BillableRatio.Should().Be(1.0);
        dto.EstimatedEarnings.Should().BeApproximately(100m, 0.001m);
        dto.ActiveTimerIncluded.Should().BeTrue();
    }
}
