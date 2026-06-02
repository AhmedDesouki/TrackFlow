using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.Dashboard;
using TrackFlow.Application.Dashboard.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Dashboard.Queries;

public sealed class WeekSummaryQuery(TrackFlowDbContext db) : IWeekSummaryQuery
{
    public async Task<WeekSummaryDto> ExecuteAsync(
        Guid userId, string ianaTz,
        ActiveTimer? snapshotTimer, IClock clock, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(clock);

        var weekStart = LocalCalendar.WeekStartIn(ianaTz, clock.UtcNow);
        var weekEnd = weekStart.AddDays(6);
        var (weekStartUtc, _) = LocalCalendar.ToUtcRange(weekStart, ianaTz);
        var (_, weekEndExclusiveUtc) = LocalCalendar.ToUtcRange(weekEnd.AddDays(1), ianaTz);

        var raw = await db.TimeEntries
            .Where(e => e.UserId == userId && !e.IsDeleted
                        && e.Range.StartedAt >= weekStartUtc && e.Range.StartedAt < weekEndExclusiveUtc)
            .Select(e => new
            {
                StartUtc = e.Range.StartedAt,
                DurationSeconds = (long)EF.Functions.DateDiffSecond(e.Range.StartedAt, e.Range.EndedAt),
                e.IsBillable,
                HourlyRateAmount = e.HourlyRate == null ? 0m : e.HourlyRate.Amount,
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        // Compute 7 UTC day ranges for bucketing
        var dayRanges = Enumerable.Range(0, 7)
            .Select(i =>
            {
                var localDay = weekStart.AddDays(i);
                return LocalCalendar.ToUtcRange(localDay, ianaTz);
            })
            .ToArray();

        var buckets = new (long TotalSeconds, long BillableSeconds, decimal EstimatedEarnings)[7];

        foreach (var e in raw)
        {
            for (var i = 0; i < 7; i++)
            {
                var (s, end) = dayRanges[i];
                if (e.StartUtc >= s && e.StartUtc < end)
                {
                    buckets[i].TotalSeconds += e.DurationSeconds;
                    if (e.IsBillable)
                    {
                        buckets[i].BillableSeconds += e.DurationSeconds;
                        buckets[i].EstimatedEarnings += (e.DurationSeconds / 3600m) * e.HourlyRateAmount;
                    }
                    break;
                }
            }
        }

        // Running-timer contribution to today's bucket (R-004)
        if (snapshotTimer != null && snapshotTimer.IsActive)
        {
            var todayLocal = LocalCalendar.TodayIn(ianaTz, clock.UtcNow);
            var todayIndex = (todayLocal.DayNumber - weekStart.DayNumber);
            if (todayIndex >= 0 && todayIndex < 7)
            {
                var (todayStartUtc, todayEndUtc) = dayRanges[todayIndex];
                if (snapshotTimer.StartedAt < todayEndUtc)
                {
                    var timerStart = snapshotTimer.StartedAt < todayStartUtc ? todayStartUtc : snapshotTimer.StartedAt;
                    var timerEnd = clock.UtcNow < todayEndUtc ? clock.UtcNow : todayEndUtc;
                    var inProgressSeconds = (long)Math.Max(0, (timerEnd - timerStart).TotalSeconds);

                    buckets[todayIndex].TotalSeconds += inProgressSeconds;
                    if (snapshotTimer.IsBillable && snapshotTimer.HourlyRate != null)
                    {
                        buckets[todayIndex].BillableSeconds += inProgressSeconds;
                        buckets[todayIndex].EstimatedEarnings += (inProgressSeconds / 3600m) * snapshotTimer.HourlyRate.Amount;
                    }
                }
            }
        }

        var breakdown = Enumerable.Range(0, 7)
            .Select(i => new DayBreakdownDto(weekStart.AddDays(i), buckets[i].TotalSeconds, buckets[i].BillableSeconds))
            .ToList();

        var totalSeconds = buckets.Sum(b => b.TotalSeconds);
        var billableSeconds = buckets.Sum(b => b.BillableSeconds);
        var estimatedEarnings = buckets.Sum(b => b.EstimatedEarnings);

        return new WeekSummaryDto(weekStart, weekEnd, totalSeconds, billableSeconds,
            totalSeconds - billableSeconds, estimatedEarnings, breakdown);
    }
}
