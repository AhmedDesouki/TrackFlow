using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Queries;

public sealed class GapsTodayQuery(
    TrackFlowDbContext db,
    IGapDismissalRepository dismissals,
    IClock clock) : IGapsQuery
{
    // Gaps shorter than or equal to 15 minutes are not surfaced
    private const long MinGapSeconds = 900;

    public async Task<IReadOnlyList<GapSuggestionDto>> ReadTodayAsync(
        Guid userId, string timeZoneId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(timeZoneId);

        TimeZoneInfo tz;
        try { tz = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId); }
        catch (TimeZoneNotFoundException)
        {
            throw new ValidationException($"Unknown time zone: '{timeZoneId}'.");
        }

        var now = clock.UtcNow;
        var localMidnight = TimeZoneInfo.ConvertTimeFromUtc(now.UtcDateTime, tz).Date;
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(localMidnight, tz);
        var toUtc = fromUtc.AddDays(1);
        var localDate = DateOnly.FromDateTime(localMidnight);

        var entries = await db.TimeEntries
            .Where(e => e.UserId == userId
                     && !e.IsDeleted
                     && e.Range.StartedAt >= fromUtc
                     && e.Range.StartedAt < toUtc)
            .OrderBy(e => e.Range.StartedAt)
            .Select(e => new { e.Id, e.Range.StartedAt, e.Range.EndedAt })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var hasActiveTimer = await db.ActiveTimers
            .AnyAsync(t => t.UserId == userId && t.IsActive, ct)
            .ConfigureAwait(false);

        var dismissedKeys = await db.GapDismissals
            .Where(d => d.UserId == userId && d.LocalDate == localDate && !d.IsDeleted)
            .Select(d => d.GapKey)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var dismissedSet = new HashSet<string>(dismissedKeys, StringComparer.Ordinal);
        var gaps = new List<GapSuggestionDto>();

        // Between-entry gaps
        for (var i = 0; i < entries.Count - 1; i++)
        {
            var after = entries[i];
            var before = entries[i + 1];
            var gapStart = after.EndedAt;
            var gapEnd = before.StartedAt;

            if (gapEnd <= gapStart) continue;

            var durSeconds = (long)(gapEnd - gapStart).TotalSeconds;
            if (durSeconds <= MinGapSeconds) continue;

            var key = ComputeKey(after.Id, before.Id, gapStart, gapEnd);
            if (dismissedSet.Contains(key)) continue;

            gaps.Add(new GapSuggestionDto(key, after.Id, before.Id, gapStart, gapEnd, durSeconds, FormatLabel(durSeconds)));
        }

        // Trailing gap: last entry → now, only when no active timer is running
        if (!hasActiveTimer && entries.Count > 0)
        {
            var last = entries[^1];
            var trailStart = last.EndedAt;

            if (now > trailStart)
            {
                var durSeconds = (long)(now - trailStart).TotalSeconds;
                if (durSeconds > MinGapSeconds)
                {
                    // endedAt is omitted (0) for trailing gaps so the key stays stable as time advances
                    var key = ComputeKey(last.Id, null, trailStart, null);
                    if (!dismissedSet.Contains(key))
                        gaps.Add(new GapSuggestionDto(key, last.Id, null, trailStart, now, durSeconds, FormatLabel(durSeconds)));
                }
            }
        }

        return gaps.AsReadOnly();
    }

    public async Task DismissAsync(Guid userId, string gapKey, string timeZoneId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(gapKey);
        ArgumentNullException.ThrowIfNull(timeZoneId);

        TimeZoneInfo tz;
        try { tz = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId); }
        catch (TimeZoneNotFoundException)
        {
            throw new ValidationException($"Unknown time zone: '{timeZoneId}'.");
        }

        var now = clock.UtcNow;
        var localMidnight = TimeZoneInfo.ConvertTimeFromUtc(now.UtcDateTime, tz).Date;
        var localDate = DateOnly.FromDateTime(localMidnight);

        if (await dismissals.ExistsAsync(userId, gapKey, localDate, ct).ConfigureAwait(false))
            return;

        var dismissal = GapDismissal.Create(userId, gapKey, localDate, clock);
        await dismissals.AddAsync(dismissal, ct).ConfigureAwait(false);
        await dismissals.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    // SHA-256 hex of "afterId|beforeId|startSec|endSec" (64 lowercase hex chars)
    // trailing gaps pass null for end → "0" so the key is stable as time advances
    private static string ComputeKey(Guid? afterId, Guid? beforeId, DateTimeOffset start, DateTimeOffset? end)
    {
        var afterStr = afterId?.ToString() ?? "∅";
        var beforeStr = beforeId?.ToString() ?? "∅";
        var startSec = start.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var endSec = end.HasValue
            ? end.Value.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)
            : "0";
        var input = $"{afterStr}|{beforeStr}|{startSec}|{endSec}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash);
    }

    private static string FormatLabel(long seconds)
    {
        var totalMinutes = (int)(seconds / 60);
        if (totalMinutes < 60)
            return $"{totalMinutes} min untracked";
        var hours = totalMinutes / 60;
        var minutes = totalMinutes % 60;
        return minutes > 0
            ? $"{hours}h {minutes}min untracked"
            : $"{hours}h untracked";
    }
}
