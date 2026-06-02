using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.Dashboard;
using TrackFlow.Application.Dashboard.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Dashboard.Queries;

public sealed class DaySummaryQuery(TrackFlowDbContext db) : IDaySummaryQuery
{
    public async Task<DaySummaryDto> ExecuteAsync(
        Guid userId, string ianaTz, int dailyHoursGoal,
        ActiveTimer? snapshotTimer, IClock clock, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(clock);

        var todayLocal = LocalCalendar.TodayIn(ianaTz, clock.UtcNow);
        var (startUtc, endUtc) = LocalCalendar.ToUtcRange(todayLocal, ianaTz);

        var sums = await db.TimeEntries
            .Where(e => e.UserId == userId && !e.IsDeleted
                        && e.Range.StartedAt >= startUtc && e.Range.StartedAt < endUtc)
            .GroupBy(e => 1)
            .Select(g => new
            {
                TotalSeconds = (long)g.Sum(e => (long)EF.Functions.DateDiffSecond(e.Range.StartedAt, e.Range.EndedAt)),
                BillableSeconds = (long)g.Sum(e => e.IsBillable ? (long)EF.Functions.DateDiffSecond(e.Range.StartedAt, e.Range.EndedAt) : 0L),
                EstimatedEarnings = g.Sum(e =>
                    e.IsBillable && e.HourlyRate != null
                        ? ((decimal)EF.Functions.DateDiffSecond(e.Range.StartedAt, e.Range.EndedAt) / 3600m) * e.HourlyRate.Amount
                        : 0m),
            })
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        var totalSeconds = sums?.TotalSeconds ?? 0L;
        var billableSeconds = sums?.BillableSeconds ?? 0L;
        var estimatedEarnings = sums?.EstimatedEarnings ?? 0m;

        // Running-timer contribution (R-004)
        if (snapshotTimer != null && snapshotTimer.IsActive && snapshotTimer.StartedAt < endUtc)
        {
            var timerStart = snapshotTimer.StartedAt < startUtc ? startUtc : snapshotTimer.StartedAt;
            var timerEnd = clock.UtcNow < endUtc ? clock.UtcNow : endUtc;
            var inProgressSeconds = (long)Math.Max(0, (timerEnd - timerStart).TotalSeconds);

            totalSeconds += inProgressSeconds;
            if (snapshotTimer.IsBillable && snapshotTimer.HourlyRate != null)
            {
                billableSeconds += inProgressSeconds;
                estimatedEarnings += (inProgressSeconds / 3600m) * snapshotTimer.HourlyRate.Amount;
            }
        }

        var goalPercent = dailyHoursGoal > 0
            ? (int)Math.Min(100, Math.Round((double)totalSeconds / (dailyHoursGoal * 3600.0) * 100.0))
            : 0;

        return new DaySummaryDto(todayLocal, totalSeconds, billableSeconds,
            totalSeconds - billableSeconds, estimatedEarnings, goalPercent);
    }
}
