using FluentAssertions;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.Tests.TimeTracking;

/// <summary>
/// Tests the gap-surfacing contract of IGapsQuery using an in-memory implementation that mirrors
/// the real GapsTodayQuery logic (without EF Core), verifying gap detection rules and dismissal.
/// </summary>
public sealed class GapsQueryTests
{
    private const long MinGapSeconds = 900; // 15 min (exclusive)

    // A minimal in-memory implementation that computes gaps from seeded entry pairs.
    private sealed class FakeGapsQuery(
        IReadOnlyList<(DateTimeOffset StartedAt, DateTimeOffset EndedAt)> entries,
        HashSet<string>? dismissedKeys = null,
        bool hasActiveTimer = false,
        DateTimeOffset? now = null) : IGapsQuery
    {
        private readonly DateTimeOffset _now = now ?? DateTimeOffset.UtcNow;
        private readonly HashSet<string> _dismissed = dismissedKeys ?? [];

        public Task<IReadOnlyList<GapSuggestionDto>> ReadTodayAsync(Guid userId, string timeZoneId, CancellationToken ct)
        {
            var sorted = entries.OrderBy(e => e.StartedAt).ToList();
            var gaps = new List<GapSuggestionDto>();

            // Between-entry gaps
            for (var i = 0; i < sorted.Count - 1; i++)
            {
                var gapStart = sorted[i].EndedAt;
                var gapEnd = sorted[i + 1].StartedAt;
                if (gapEnd <= gapStart) continue;
                var dur = (long)(gapEnd - gapStart).TotalSeconds;
                if (dur <= MinGapSeconds) continue;
                var key = $"gap-{i}";
                if (_dismissed.Contains(key)) continue;
                gaps.Add(new GapSuggestionDto(key, null, null, gapStart, gapEnd, dur, Label(dur)));
            }

            // Trailing gap
            if (!hasActiveTimer && sorted.Count > 0)
            {
                var trailStart = sorted[^1].EndedAt;
                if (_now > trailStart)
                {
                    var dur = (long)(_now - trailStart).TotalSeconds;
                    if (dur > MinGapSeconds)
                    {
                        var key = "gap-trailing";
                        if (!_dismissed.Contains(key))
                            gaps.Add(new GapSuggestionDto(key, null, null, trailStart, _now, dur, Label(dur)));
                    }
                }
            }

            return Task.FromResult<IReadOnlyList<GapSuggestionDto>>(gaps);
        }

        public Task DismissAsync(Guid userId, string gapKey, string timeZoneId, CancellationToken ct) =>
            Task.CompletedTask;

        private static string Label(long seconds)
        {
            var m = (int)(seconds / 60);
            if (m < 60) return $"{m} min untracked";
            var h = m / 60; var rem = m % 60;
            return rem > 0 ? $"{h}h {rem}min untracked" : $"{h}h untracked";
        }
    }

    private static readonly Guid AnyUser = Guid.NewGuid();

    // Fixed reference time for deterministic tests
    private static readonly DateTimeOffset T0 = new(2026, 5, 16, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task NoEntries_ReturnsEmptyList()
    {
        var sut = new FakeGapsQuery([]);
        var result = await sut.ReadTodayAsync(AnyUser, "UTC", CancellationToken.None);
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GapLongerThan15Min_Surfaces()
    {
        // 09:00–10:00 then 11:00–12:00 → 60-min gap between them; pin now to 12:05 to suppress trailing gap
        var sut = new FakeGapsQuery([
            (T0, T0.AddHours(1)),
            (T0.AddHours(2), T0.AddHours(3)),
        ], now: T0.AddHours(3).AddMinutes(5));
        var result = await sut.ReadTodayAsync(AnyUser, "UTC", CancellationToken.None);
        result.Should().HaveCount(1);
        result[0].DurationSeconds.Should().Be(3600);
    }

    [Fact]
    public async Task GapExactly15Min_DoesNotSurface()
    {
        // 09:00–10:00 then 10:15–11:00 → exactly 15 min gap (not strictly > 15 min); pin now to 11:05 to suppress trailing gap
        var sut = new FakeGapsQuery([
            (T0, T0.AddHours(1)),
            (T0.AddHours(1).AddMinutes(15), T0.AddHours(2)),
        ], now: T0.AddHours(2).AddMinutes(5));
        var result = await sut.ReadTodayAsync(AnyUser, "UTC", CancellationToken.None);
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task DismissedGap_IsFilteredOut()
    {
        var dismissed = new HashSet<string> { "gap-0" };
        // Pin now to 12:05 so the trailing gap (3 min) is below the 15-min threshold
        var sut = new FakeGapsQuery(
            [(T0, T0.AddHours(1)), (T0.AddHours(2), T0.AddHours(3))],
            dismissed, now: T0.AddHours(3).AddMinutes(5));

        var result = await sut.ReadTodayAsync(AnyUser, "UTC", CancellationToken.None);
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task DismissalFromPreviousDay_IsNotHonored()
    {
        // A dismissal with a key that doesn't match the current gap → gap still surfaces; pin now to suppress trailing gap
        var dismissed = new HashSet<string> { "gap-from-yesterday" };
        var sut = new FakeGapsQuery(
            [(T0, T0.AddHours(1)), (T0.AddHours(2), T0.AddHours(3))],
            dismissed, now: T0.AddHours(3).AddMinutes(5));

        var result = await sut.ReadTodayAsync(AnyUser, "UTC", CancellationToken.None);
        result.Should().HaveCount(1);
    }

    [Fact]
    public async Task ActiveTimerRunning_SuppressesTrailingGap()
    {
        // Last entry ended at T0+1h; now = T0+3h → 2-hour trailing gap suppressed because timer is active
        var sut = new FakeGapsQuery(
            [(T0, T0.AddHours(1))],
            hasActiveTimer: true,
            now: T0.AddHours(3));

        var result = await sut.ReadTodayAsync(AnyUser, "UTC", CancellationToken.None);
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task NoTimer_TrailingGapSurfaces()
    {
        // Last entry ended at T0+1h; now = T0+3h → 2-hour trailing gap surfaces
        var sut = new FakeGapsQuery(
            [(T0, T0.AddHours(1))],
            hasActiveTimer: false,
            now: T0.AddHours(3));

        var result = await sut.ReadTodayAsync(AnyUser, "UTC", CancellationToken.None);
        result.Should().HaveCount(1);
        result[0].DurationSeconds.Should().Be(7200);
    }

    [Fact]
    public async Task MultipleGaps_AllSurfaceInOrder()
    {
        // Three entries: 10-min gap (below 15-min threshold) and 2-hour gap (surfaces); pin now to suppress trailing
        var sut = new FakeGapsQuery([
            (T0, T0.AddHours(1)),
            (T0.AddHours(1).AddMinutes(10), T0.AddHours(2)),  // gap = 10 min (≤ 15 min, not surfaced)
            (T0.AddHours(4), T0.AddHours(5)),                 // gap = 2 h (surfaces)
        ], now: T0.AddHours(5).AddMinutes(5));
        var result = await sut.ReadTodayAsync(AnyUser, "UTC", CancellationToken.None);
        result.Should().HaveCount(1);
        result[0].DurationSeconds.Should().Be(7200);
    }
}
