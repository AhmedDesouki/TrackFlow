# Contract: Time-Zone Handling

**Spec**: [../spec.md](../spec.md) — A-002, FR-014, FR-022, FR-023, R-001

This document fixes how Spec 002 reconciles UTC wire timestamps with the user's
notion of "today" and "this week (Monday through Sunday)". It applies uniformly
to every read endpoint that takes a `timeZone` query parameter
(`/time-entries`, `/insights/today`, `/gaps/today`, `/timesheet`) and to the
`PATCH /timesheet/cell` request that supplies `localDate` + `timeZone`.

## Wire vs storage vs display

| Layer    | Representation                                                                   |
| -------- | -------------------------------------------------------------------------------- |
| Storage  | UTC `datetimeoffset`. All persisted `StartedAt`, `EndedAt`, `UpdatedAt` are UTC. |
| Wire     | ISO 8601 with a `Z` suffix (e.g., `2026-05-15T14:23:00Z`).                       |
| Display  | Converted to the user's local zone by the frontend at render time.               |

The server **never** stores or persists a local time. The server **never**
returns a non-UTC ISO timestamp on the wire. The frontend **never** sends a
non-UTC ISO timestamp to the server.

## Validation of the `timeZone` parameter

- Required on every endpoint that exposes "today" or "this week" semantics.
- Validated by `TimeZoneInfo.FindSystemTimeZoneById(value)` (resolves IANA IDs on
  modern .NET runtimes — `America/New_York`, `Europe/Berlin`, `Asia/Tokyo`,
  `UTC`, etc.).
- On unknown / malformed values, the endpoint returns **400 Bad Request** with
  `errors.timeZone = ["Unknown IANA time zone identifier."]`.

## Conversion algorithm — "today"

1. Parse `timeZone` to a `TimeZoneInfo` (above).
2. `localNow = TimeZoneInfo.ConvertTimeFromUtc(clock.UtcNow, tz)`.
3. `localMidnight = localNow.Date` (00:00 local).
4. `localNextMidnight = localMidnight.AddDays(1)`.
5. `fromUtc = TimeZoneInfo.ConvertTimeToUtc(localMidnight, tz)`.
6. `toUtc   = TimeZoneInfo.ConvertTimeToUtc(localNextMidnight, tz)`.
7. The "today" window is the half-open UTC interval `[fromUtc, toUtc)`.

Predicate used in EF Core projections: `StartedAt >= @fromUtc && StartedAt <
@toUtc`. The `(UserId, StartedAt)` filtered index covers this scan.

## Conversion algorithm — "this week" (Mon-start)

1. Parse `timeZone` and obtain `localNow` per above.
2. `localToday = localNow.Date`.
3. `daysSinceMonday = ((int)localToday.DayOfWeek + 6) % 7`  (.NET's `DayOfWeek.Sunday == 0`).
4. `localWeekStart = localToday.AddDays(-daysSinceMonday)`  (Monday 00:00 local).
5. `localWeekEnd = localWeekStart.AddDays(7)`  (next Monday 00:00 local).
6. Convert both to UTC as above.
7. The week window is the half-open UTC interval.

When `weekStarting` is supplied explicitly (e.g., a navigation to a prior week),
the server verifies that `weekStarting` IS a Monday in the requested zone; if
not, it returns **400 Bad Request** with `errors.weekStarting = ["Must be a
Monday in the supplied time zone."]`.

## DST edge cases

- **Spring-forward day**: the local day is 23 hours long. The UTC half-open
  interval `[fromUtc, toUtc)` is correspondingly 23 hours wide; no entry can
  land inside the "missing" hour, so the predicate handles it for free.
- **Fall-back day**: the local day is 25 hours long. The UTC half-open interval
  is 25 hours wide. Entries created during the "doubled" hour are stored at the
  exact UTC instant they occurred and are correctly attributed to the day they
  belong to.
- **Timer running across the DST boundary**: `StartedAt` and `EndedAt` are both
  UTC; their difference is correctly 23 h or 25 h depending on direction. The
  timesheet's per-day attribution (R-001) is based on the local-day buckets
  derived above, so a single entry that spans the boundary contributes to two
  days (FR edge case "Timer running across midnight").

## Per-day attribution in the timesheet (FR-023)

A single entry can fall partly in two local days (the "Timer running across
midnight" edge case). The `TimesheetWeekQuery` apportions its `durationSeconds`
to each affected day via:

```
for (entry in entriesInWeek):
  for (day in Mon..Sun):
    dayStartUtc = (week-relative local-midnight) → UTC
    dayEndUtc   = (next day's local-midnight)   → UTC
    overlapSec  = max(0, min(entry.EndedAt, dayEndUtc) - max(entry.StartedAt, dayStartUtc))
    hours[day] += overlapSec / 3600
```

This is computed inside the LINQ projection via `EF.Functions.DateDiffSecond`
between the clamped UTC bounds for each day bucket — no post-materialization
loop.

## Where the client gets `timeZone`

`Intl.DateTimeFormat().resolvedOptions().timeZone` — the browser's resolved IANA
identifier. The frontend captures this once at the top of `useTimelineToday`,
`useInsightsToday`, `useGapsToday`, and `useTimesheetWeek` and includes it in
every relevant query key (so a user who changes their OS time zone gets fresh
data on the next tab focus). The value is also echoed into `PATCH
/timesheet/cell` request bodies so the server reads the same local-day window
as the client expected.

## Forward compatibility

A future spec may introduce a user-set "workspace time zone" stored on the user
profile. When that lands, the resolution order becomes:

1. The request-level `timeZone` query parameter (this spec's behavior).
2. The user's workspace `timeZone` if (1) is absent.
3. `UTC` as a hard fallback.

Until that spec ships, (1) is mandatory.
