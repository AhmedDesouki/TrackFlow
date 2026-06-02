# Phase 1 Data Model — Spec 004 (Dashboard)

This file enumerates every persisted-data change and every LINQ projection
the dashboard requires. The dashboard is a **read-only aggregation** over
data shipped by Specs 002 and 003; **one** new column and **one** new table
are the only schema deltas.

---

## §1. Schema Deltas

### §1.1 — `UserPreferences.DailyHoursGoal` (new column)

| Column | Type | Nullable | Default | Constraint |
|---|---|---|---|---|
| `DailyHoursGoal` | `int` | NOT NULL | `8` | `CHECK (DailyHoursGoal BETWEEN 1 AND 24)` |

- Added by migration `20260521_AddDailyHoursGoalAndTimerEvents`.
- Existing rows are populated by SQL Server's `ADD COLUMN ... NOT NULL
  DEFAULT 8` semantics. No application-side backfill needed.
- The default value of `8` satisfies FR-060.
- The range constraint is enforced both at the DB (CHECK) and on the entity
  (`UserPreferences.SetDailyHoursGoal` factory throws `DomainException` on
  values outside `[1, 24]`).
- No editor UI exposed in this spec. The value is set via direct DB update
  (or in a future profile spec).

### §1.2 — `TimerEvents` (new table)

The append-only journal of timer start/stop events used by the activity feed
within a 30-day lookback window (Q6 / FR-051).

| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | NOT NULL | Primary key. `Guid.NewGuid()` at construction. |
| `UserId` | `uniqueidentifier` | NOT NULL | The owning user. |
| `Kind` | `tinyint` | NOT NULL | `0 = Start`, `1 = Stop`. |
| `OccurredAt` | `datetime2(7)` | NOT NULL | UTC instant of the start / stop. |
| `ProjectId` | `uniqueidentifier` | NULL | The project at the time of the event (may differ from the current project of `ActiveTimer` if Spec 002's `UpdateAssignment` later changes it; for Start/Stop pairs they reflect the value at that exact event). |
| `ProjectTaskId` | `uniqueidentifier` | NULL | The task at the time of the event. |
| `IsBillable` | `bit` | NOT NULL | Billable flag at the time of the event. |
| `HourlyRate` | `decimal(18,2)` | NULL | Rate captured at the time of the event. |
| `Description` | `nvarchar(2000)` | NOT NULL | Description at the time of the event. Empty string allowed; capped at 2000 chars by the entity. |
| `CreatedAt` | `datetime2(7)` | NOT NULL | Per Constitution VIII. |
| `UpdatedAt` | `datetime2(7)` | NOT NULL | Per Constitution VIII. Equal to `CreatedAt` for append-only rows. |
| `IsDeleted` | `bit` | NOT NULL | Default `0`. Soft delete reserved for Spec 007. |

**Indexes**:
- `IX_TimerEvents_UserId_OccurredAt_Desc` on `(UserId, OccurredAt DESC)` —
  the activity-feed scan. **Filtered**: `WHERE IsDeleted = 0`. Covering:
  `INCLUDE (Kind, ProjectId, ProjectTaskId, IsBillable, HourlyRate,
  Description)`.
- `IX_TimerEvents_UserId_Kind_OccurredAt` on `(UserId, Kind, OccurredAt)` —
  reserved for future audit queries; small.

---

## §2. Domain Entities

### §2.1 — `TimerEvent` (new — `TrackFlow.Domain/TimeTracking/TimerEvent.cs`)

```csharp
public sealed class TimerEvent
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public TimerEventKind Kind { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public Guid? ProjectId { get; private set; }
    public Guid? ProjectTaskId { get; private set; }
    public bool IsBillable { get; private set; }
    public Money? HourlyRate { get; private set; }
    public string Description { get; private set; } = "";
    public Timestamps Timestamps { get; private set; } = null!;
    public bool IsDeleted { get; private set; }

    private TimerEvent() { }

    public static TimerEvent LogStart(
        Guid userId, Guid? projectId, Guid? taskId,
        bool isBillable, Money? hourlyRate, string description,
        IClock clock);

    public static TimerEvent LogStop(
        Guid userId, Guid? projectId, Guid? taskId,
        bool isBillable, Money? hourlyRate, string description,
        IClock clock);
}

public enum TimerEventKind : byte { Start = 0, Stop = 1 }
```

**Invariants**:
- `UserId != Guid.Empty` (throws `DomainException`).
- `description.Trim().Length <= 2000` (throws if exceeded).
- `OccurredAt = clock.UtcNow` at construction.
- `Timestamps = Timestamps.New(clock)`.
- Both factories produce immutable rows; there is **no** `Edit` / `Reassign`
  / `Update` method. Soft delete is reserved for a future audit spec; this
  spec does not call it.

### §2.2 — `UserPreferences.DailyHoursGoal` (extension —
   `TrackFlow.Domain/Preferences/UserPreferences.cs`)

Extends the existing entity with **one** field and **one** factory method.
The existing `ForUser`, `SetLastSelectedClient`, and (Spec 003) other
methods are unchanged.

```csharp
public sealed class UserPreferences
{
    // ... existing fields ...
    public int DailyHoursGoal { get; private set; }  // NEW

    public static UserPreferences ForUser(Guid userId, IClock clock)
    {
        // ... existing ...
        // NEW: initialize DailyHoursGoal = 8
    }

    public void SetDailyHoursGoal(int value, IClock clock)  // NEW
    {
        if (value < 1 || value > 24)
            throw new DomainException("DailyHoursGoal must be between 1 and 24.");
        DailyHoursGoal = value;
        Timestamps = Timestamps.Touch(clock);
    }
}
```

**Invariants**:
- `1 <= DailyHoursGoal <= 24` (throws `DomainException` on out-of-range).
- Default value at `ForUser` construction is `8`.

### §2.3 — `TimerEventKind` (new enum)

Wire format mapping:
- `Start = 0` ⇒ `"timer-start"` in `ActivityEventDto.type`
- `Stop = 1` ⇒ `"timer-stop"` in `ActivityEventDto.type`

Two pure helper methods:
```csharp
public static string ToWire(this TimerEventKind k);
public static TimerEventKind FromWire(string s);
```

---

## §3. Domain Abstractions

### §3.1 — `ITimerEventRepository` (new —
   `TrackFlow.Domain/Abstractions/ITimerEventRepository.cs`)

```csharp
public interface ITimerEventRepository
{
    Task AppendAsync(TimerEvent ev, CancellationToken ct);
    Task<IReadOnlyList<TimerEvent>> ListRecentAsync(
        Guid userId,
        DateTimeOffset sinceUtc,
        int top,
        CancellationToken ct);
}
```

- `AppendAsync` enlists in the ambient EF `DbContext` transaction; persisted
  on the caller's `SaveChangesAsync`.
- `ListRecentAsync` is **only** called by `ActivityFeedQuery` and returns
  rows that satisfy `WHERE UserId = @u AND OccurredAt >= @since AND IsDeleted
  = 0 ORDER BY OccurredAt DESC TOP @top`.

---

## §4. Application Layer

### §4.1 — Service interfaces (new)

All under `TrackFlow.Application/Dashboard/`:

```csharp
public interface IDashboardService
{
    Task<DashboardDto> GetAsync(Guid userId, string? requestedTz, CancellationToken ct);
}

public interface IDaySummaryQuery
{
    Task<DaySummaryDto> ExecuteAsync(
        Guid userId, string ianaTz, ActiveTimer? snapshotTimer, IClock clock, CancellationToken ct);
}

public interface IWeekSummaryQuery
{
    Task<WeekSummaryDto> ExecuteAsync(
        Guid userId, string ianaTz, ActiveTimer? snapshotTimer, IClock clock, CancellationToken ct);
}

public interface IActiveProjectsQuery
{
    Task<IReadOnlyList<ActiveProjectDto>> ExecuteAsync(
        Guid userId, string ianaTz, IClock clock, CancellationToken ct);
}

public interface IActivityFeedQuery
{
    Task<IReadOnlyList<ActivityEventDto>> ExecuteAsync(
        Guid userId, string ianaTz, IClock clock, CancellationToken ct);
}

public interface IActiveTimerForDashboardProjection
{
    Task<DashboardActiveTimerDto?> ExecuteAsync(
        Guid userId, IClock clock, CancellationToken ct);
}
```

- Each helper is single-method and single-purpose (ISP).
- `IDashboardService` is the only one wired to `DashboardController`.
- `LocalCalendar` is a static helper, **not** registered in DI (pure function).

### §4.2 — `DashboardService` orchestration

```text
GetAsync(userId, requestedTz, ct):
    ianaTz = ResolveTimeZone(requestedTz, await _prefs.GetAsync(userId, ct))
        // R-016 chain: requested → UserPreferences.TimeZone → "UTC"
    snapshotTimer = await _activeTimerRepo.GetByUserIdAsync(userId, ct)
        // single ActiveTimer read at start of request — R-004
    activeTimerDto = await _activeTimerProjection.ExecuteAsync(userId, _clock, ct)
        // null when snapshotTimer is null
    daySummary = await _daySummaryQuery.ExecuteAsync(
        userId, ianaTz, snapshotTimer, _clock, ct)
    weekSummary = await _weekSummaryQuery.ExecuteAsync(
        userId, ianaTz, snapshotTimer, _clock, ct)
    activeProjects = await _activeProjectsQuery.ExecuteAsync(
        userId, ianaTz, _clock, ct)
    recentActivity = await _activityFeedQuery.ExecuteAsync(
        userId, ianaTz, _clock, ct)
    return new DashboardDto { activeTimer, daySummary, weekSummary,
        activeProjects, recentActivity }
```

- All five queries are dispatched **sequentially** (not parallel) in this
  spec. Parallelism is an optimization deferred to a future spec if SC-002
  proves tight in practice.
- Errors propagate. The controller maps `Exception → 500`.

### §4.3 — DTOs (new — match `product-plan/sections/dashboard/types.ts`
  exactly)

All under `TrackFlow.Application/Dashboard/DTOs/`:

```csharp
public sealed record DashboardDto(
    DashboardActiveTimerDto? ActiveTimer,
    DaySummaryDto DaySummary,
    WeekSummaryDto WeekSummary,
    IReadOnlyList<ActiveProjectDto> ActiveProjects,
    IReadOnlyList<ActivityEventDto> RecentActivity);

public sealed record DashboardActiveTimerDto(
    Guid Id,
    Guid? ProjectId,
    string? ProjectName,   // null when timer has no project or project is soft-deleted (R-015)
    string? ClientName,    // null when no project or project's client is soft-deleted
    string Description,
    DateTimeOffset StartedAt,
    long ElapsedSeconds,
    bool Billable,
    decimal HourlyRate);   // 0 when timer is non-billable (matches types.ts `hourlyRate: number`)

public sealed record DaySummaryDto(
    DateOnly Date,
    long TotalSeconds,
    long BillableSeconds,
    long NonBillableSeconds,
    decimal EstimatedEarnings,
    int GoalPercent);

public sealed record DayBreakdownDto(
    DateOnly Date,
    long TotalSeconds,
    long BillableSeconds);

public sealed record WeekSummaryDto(
    DateOnly WeekStart,
    DateOnly WeekEnd,
    long TotalSeconds,
    long BillableSeconds,
    long NonBillableSeconds,
    decimal EstimatedEarnings,
    IReadOnlyList<DayBreakdownDto> DailyBreakdown);

public sealed record DashboardBudgetDto(string Type, decimal Amount);

public sealed record ProjectHealthDto(
    decimal BurnPercent,
    bool IsOverBudget,
    int DaysUntilDeadline);

public sealed record ActiveProjectDto(
    Guid Id,
    string Name,
    string ClientName,
    string Status,
    DashboardBudgetDto Budget,
    decimal HourlyRate,
    decimal LoggedHours,
    decimal LoggedAmount,
    decimal BillableHours,
    DateOnly Deadline,
    IReadOnlyList<string> TeamMembers,
    ProjectHealthDto Health,
    string ColorAccent);

public sealed record ActivityEventDto(
    string Id,
    string Type,           // "timer-start" | "timer-stop" | "time-entry" | "project-status"
    DateTimeOffset Timestamp,
    string Title,
    string Description,
    string? ProjectName,
    string? ClientName,
    long? DurationSeconds,
    bool? Billable,
    string? Severity);     // "info" | "warning" | "success"
```

- Property names serialize as camelCase via the default ASP.NET Core JSON
  serializer (Constitution V).
- `null` values are emitted as `null` (not omitted) for fields the `types.ts`
  contract declares as nullable.
- The `DashboardContractShapeTests` integration test pins this exactly.

---

## §5. LINQ Projection Points (one per query)

Each entry below shows the projection terminus. **No mapping happens after
`.ToListAsync()` / `.FirstOrDefaultAsync()` anywhere.** (Constitution IV)

### §5.1 — `ActiveTimerForDashboardProjection`

```csharp
return await _db.ActiveTimers
    .Where(t => t.UserId == userId && t.IsActive)
    .Select(t => new DashboardActiveTimerDto(
        t.Id,
        t.ProjectId,
        t.ProjectId == null
            ? null
            : _db.Projects
                .Where(p => p.Id == t.ProjectId && !p.IsDeleted)
                .Select(p => p.Name)
                .FirstOrDefault(),
        t.ProjectId == null
            ? null
            : _db.Projects
                .Where(p => p.Id == t.ProjectId && !p.IsDeleted)
                .Join(_db.Clients.Where(c => !c.IsDeleted),
                      p => p.ClientId, c => c.Id, (p, c) => c.Name)
                .FirstOrDefault(),
        t.Description,
        t.StartedAt,
        (long)Math.Floor((clock.UtcNow - t.StartedAt).TotalSeconds),
        t.IsBillable,
        t.HourlyRate == null ? 0m : t.HourlyRate.Amount))
    .FirstOrDefaultAsync(ct);
```

### §5.2 — `DaySummaryQuery`

```csharp
var todayLocal = LocalCalendar.TodayIn(ianaTz, clock.UtcNow);
var (startUtc, endUtc) = LocalCalendar.ToUtcRange(todayLocal, ianaTz);

var sums = await _db.TimeEntries
    .Where(e => e.UserId == userId && !e.IsDeleted
                && e.Range.Start >= startUtc && e.Range.Start < endUtc)
    .GroupBy(e => 1)  // single aggregate row
    .Select(g => new
    {
        TotalSeconds = g.Sum(e => e.Range.DurationSeconds),
        BillableSeconds = g.Sum(e => e.IsBillable ? e.Range.DurationSeconds : 0),
        EstimatedEarnings = g.Sum(e =>
            e.IsBillable && e.HourlyRate != null
                ? (e.Range.DurationSeconds / 3600m) * e.HourlyRate.Amount
                : 0m)
    })
    .FirstOrDefaultAsync(ct) ?? new { TotalSeconds = 0L, BillableSeconds = 0L, EstimatedEarnings = 0m };

// In-memory: add running-timer contribution (R-004) and compute goalPercent (R-017)
var withTimer = ApplyRunningTimerContribution(sums, snapshotTimer, startUtc, endUtc, clock);
var goalPercent = ComputeGoalPercent(withTimer.TotalSeconds, prefs.DailyHoursGoal);

return new DaySummaryDto(todayLocal,
    withTimer.TotalSeconds,
    withTimer.BillableSeconds,
    withTimer.TotalSeconds - withTimer.BillableSeconds,
    withTimer.EstimatedEarnings,
    goalPercent);
```

### §5.3 — `WeekSummaryQuery`

```csharp
var weekStart = LocalCalendar.WeekStartIn(ianaTz, clock.UtcNow);
var weekEnd = weekStart.AddDays(6);
var (weekStartUtc, weekEndUtc) = LocalCalendar.ToUtcRange(weekStart, ianaTz);
var (_, weekEndExclusiveUtc) = LocalCalendar.ToUtcRange(weekEnd.AddDays(1), ianaTz);

var dailyRaw = await _db.TimeEntries
    .Where(e => e.UserId == userId && !e.IsDeleted
                && e.Range.Start >= weekStartUtc && e.Range.Start < weekEndExclusiveUtc)
    .Select(e => new
    {
        LocalDateOrdinal = ...,  // (e.Range.Start AT TIME ZONE ianaTz).Date difference from weekStart
        DurationSeconds = e.Range.DurationSeconds,
        IsBillable = e.IsBillable,
        HourlyRate = e.HourlyRate == null ? 0m : e.HourlyRate.Amount
    })
    .ToListAsync(ct);

// In-memory: bucket into 7 days, add running-timer contribution to today's
// bucket (R-004), compute totals.
return BuildWeekSummary(weekStart, dailyRaw, snapshotTimer, clock);
```

> **Note (R-003)**: We compute the "local date ordinal" for each entry by
> precomputing 7 UTC sub-ranges (one per local day in the week) and using a
> `CASE` expression — or equivalently by tagging each row's start with the
> local date in C# after fetching. The SC-002 row ceiling (~100 rows per
> week) makes the in-memory bucket essentially free, so we tag in C# rather
> than fight the SQL.

### §5.4 — `ActivityFeedQuery`

Three independent indexed reads, unioned in memory, sorted, trimmed to 20.

```csharp
var lookbackUtc = clock.UtcNow.AddDays(-30);

// 1. timer events
var timerEvents = await _timerEventRepo
    .ListRecentAsync(userId, lookbackUtc, top: 20, ct);
// projection inside repo:
//   .Where(e => e.UserId == userId && !e.IsDeleted && e.OccurredAt >= lookbackUtc)
//   .OrderByDescending(e => e.OccurredAt)
//   .Take(20)
//   .Select(e => new ActivityEventDto(...))

// 2. time entries
var entryEvents = await _db.TimeEntries
    .Where(e => e.UserId == userId && !e.IsDeleted && e.Range.End >= lookbackUtc)
    .OrderByDescending(e => e.Range.End)
    .Take(20)
    .Select(e => new ActivityEventDto(
        "te-" + e.Id.ToString(),
        "time-entry",
        e.Range.End,
        "Time logged",
        e.Description,
        e.ProjectId == null ? null : _db.Projects.Where(p => p.Id == e.ProjectId).Select(p => p.Name).FirstOrDefault(),
        e.ProjectId == null ? null : _db.Projects.Where(p => p.Id == e.ProjectId).Join(_db.Clients, p => p.ClientId, c => c.Id, (p, c) => c.Name).FirstOrDefault(),
        e.Range.DurationSeconds,
        e.IsBillable,
        null))
    .ToListAsync(ct);

// 3. synthetic project-status events (no DB time bound)
var statusEvents = await BuildProjectStatusEventsAsync(userId, clock, ct);
//   Reuses ProjectHealthExpression (R-005) over the user's active+on-hold projects.
//   Each project emits 0..2 events (budget threshold/over-budget + deadline approaching/overdue).
//   timestamp = clock.UtcNow for every synthetic event (Q7 / FR-052).

return timerEvents.Concat(entryEvents).Concat(statusEvents)
    .OrderByDescending(e => e.Timestamp)
    .ThenBy(e => EventTypePriority(e.Type))
    .ThenBy(e => e.Id)
    .Take(20)
    .ToList();
```

`EventTypePriority` matches the spec's tie-break order (`project-status` →
`timer-start` → `timer-stop` → `time-entry`).

### §5.5 — `ActiveProjectsQuery`

```csharp
var todayLocal = LocalCalendar.TodayIn(ianaTz, clock.UtcNow);

return await _db.Projects
    .Where(p => p.UserId == userId && !p.IsDeleted && p.Status == ProjectStatus.Active)
    .Select(p => new ActiveProjectDto(
        p.Id, p.Name,
        _db.Clients.Where(c => c.Id == p.ClientId && !c.IsDeleted).Select(c => c.Name).FirstOrDefault() ?? "",
        ProjectStatusWire.Active,
        new DashboardBudgetDto(p.Budget.Type.ToWire(), p.Budget.Amount),
        p.HourlyRate == null ? 0m : p.HourlyRate.Amount,
        // loggedHours / loggedAmount / billableHours via grouped subquery
        ProjectHealthExpression.LoggedHours(_db, p),
        ProjectHealthExpression.LoggedAmount(_db, p),
        ProjectHealthExpression.BillableHours(_db, p),
        p.Deadline,
        p.TeamMembers.AsReadOnlyList(),
        new ProjectHealthDto(
            ProjectHealthExpression.BurnPercent(_db, p),
            ProjectHealthExpression.IsOverBudget(_db, p),
            (p.Deadline.DayNumber - todayLocal.DayNumber)),
        p.ColorAccent))
    // FR-040 severity sort happens client-side (in memory) after materialization
    .ToListAsync(ct);
```

The severity sort is applied **in memory** after the projection because the
sort expression involves multiple computed fields whose SQL translation
would be brittle. The candidate set is small (≤ 200 rows). The materialized
DTOs do not undergo any mapping — only sorting (allowed by Constitution IV).

---

## §6. Endpoint Wire Surface

`GET /api/v1/dashboard?tz={IANA}` →

```json
{
  "activeTimer": { ... } | null,
  "daySummary":  { ... },
  "weekSummary": { ... },
  "activeProjects": [ ... ],
  "recentActivity": [ ... ]
}
```

Pinned by `contracts/dashboard.yaml` and `DashboardContractShapeTests`.

---

## §7. Time-Zone Behavior

- The `tz` query parameter follows R-016's resolution chain (request → user
  prefs → `"UTC"`).
- `LocalCalendar.TodayIn(tz, utcNow)` and `LocalCalendar.WeekStartIn(tz,
  utcNow)` return a `DateOnly` (no time component).
- `LocalCalendar.ToUtcRange(localDate, tz)` returns the UTC `[start,
  endExclusive)` range — used to filter `TimeEntries.Range.Start` against
  the existing `IX_TimeEntries_UserId_StartedAt` index.
- DST transitions: covered by `LocalCalendarTests.cs` — March (spring
  forward) and November (fall back) in `America/New_York` plus
  `Australia/Sydney`. The 7-day breakdown always contains exactly 7 rows
  even on DST-transition weeks (one row per local calendar date).

---

## §8. Validation & Errors

- `GET /api/v1/dashboard` returns `200` on success, `401` when not
  authenticated, `500` on internal error (no other failure modes — the
  endpoint takes no body and has only one query parameter, which silently
  falls back to UTC on invalid tz per R-016).
- The endpoint MUST NOT return `400` for invalid `tz`. The R-016 fallback
  ensures the user always gets a payload.

---

## §9. Out-of-Scope Data Concerns

Confirmed for the planner:

- No new entities beyond `TimerEvent`.
- No domain-event publication / outbox table (Spec 007).
- No persisted `project-status` events (Q2 / Q7).
- No "abandoned timer" cap or auto-stop.
- No client-side persistence keys added.
- No changes to `Project`, `ProjectTask`, `Client`, `TimeEntry`,
  `ActiveTimer`, or `Timestamps`.

The data model is ready for `contracts/dashboard.yaml` to pin the wire
shape and for `/speckit-tasks` to generate the implementation tasks.
