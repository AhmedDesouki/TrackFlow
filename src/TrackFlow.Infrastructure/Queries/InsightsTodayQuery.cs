using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Queries;

public sealed class InsightsTodayQuery(TrackFlowDbContext db, IClock clock) : IInsightsQuery
{
    public async Task<InsightsSummaryDto> ReadTodayAsync(Guid userId, string timeZoneId, CancellationToken ct)
    {
        TimeZoneInfo tz;
        try
        {
            tz = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            throw new ValidationException($"Unknown time zone: '{timeZoneId}'.");
        }

        var now = clock.UtcNow;
        var localMidnight = TimeZoneInfo.ConvertTimeFromUtc(now.UtcDateTime, tz).Date;
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(localMidnight, tz);
        var toUtc = fromUtc.AddDays(1);

        // Project to { seconds, isBillable, earnings } — avoids entity materialization
        var entries = await db.TimeEntries
            .Where(e => e.UserId == userId
                     && !e.IsDeleted
                     && e.Range.StartedAt >= fromUtc
                     && e.Range.StartedAt < toUtc)
            .Select(e => new
            {
                Seconds = EF.Functions.DateDiffSecond(e.Range.StartedAt, e.Range.EndedAt),
                e.IsBillable,
                Earnings = e.Earnings != null ? (decimal?)e.Earnings.Amount : null,
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var timerInfo = await db.ActiveTimers
            .Where(t => t.UserId == userId && t.IsActive && t.StartedAt >= fromUtc)
            .Select(t => new
            {
                ElapsedSeconds = EF.Functions.DateDiffSecond(t.StartedAt, now),
                t.IsBillable,
                HourlyRate = t.HourlyRate != null ? (decimal?)t.HourlyRate.Amount : null,
            })
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        var totalSeconds = entries.Sum(e => (long)e.Seconds);
        var billableSeconds = entries.Where(e => e.IsBillable).Sum(e => (long)e.Seconds);
        var estimatedEarnings = entries.Where(e => e.Earnings.HasValue).Sum(e => e.Earnings!.Value);
        var activeTimerIncluded = timerInfo is not null;

        if (timerInfo is not null)
        {
            var elapsed = (long)timerInfo.ElapsedSeconds;
            totalSeconds += elapsed;
            if (timerInfo.IsBillable)
            {
                billableSeconds += elapsed;
                if (timerInfo.HourlyRate.HasValue)
                    estimatedEarnings += timerInfo.HourlyRate.Value * (elapsed / 3600m);
            }
        }

        var nonBillableSeconds = totalSeconds - billableSeconds;
        var billableRatio = totalSeconds > 0 ? (double)billableSeconds / totalSeconds : 0.0;
        var localToday = DateOnly.FromDateTime(localMidnight);

        return new InsightsSummaryDto(
            localToday,
            totalSeconds,
            billableSeconds,
            nonBillableSeconds,
            billableRatio,
            estimatedEarnings,
            activeTimerIncluded,
            "USD");
    }
}
