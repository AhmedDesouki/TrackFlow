# Phase 1 Data Model: Spec 002 — Time Tracker

**Spec**: [spec.md](./spec.md) · **Plan**: [plan.md](./plan.md) · **Research**: [research.md](./research.md) · **Date**: 2026-05-15

This spec introduces the **first business-domain server entities** in TrackFlow on top of the Foundation `ApplicationUser` (Identity-managed, GUID PK, `Timestamps` value object). Every new entity follows Constitution VIII — `Id` GUID, `Timestamps` (created + updated UTC), `IsDeleted` for soft-delete — and Constitution II — rich behavior on the entity, value objects for concepts.

```
ApplicationUser ─┬─< ActiveTimer            (0..1 per user)
                 ├─< TimeEntry              (0..*)
                 ├─< Project                (0..*)
                 │     └─< ProjectTask      (0..*)
                 └─< GapDismissal           (0..* — local-day scoped)
```

All cross-entity references are by `Id`. Renames and rate changes do not retroactively rewrite a `TimeEntry` (R-011, FR-029).

---

## 1. Value objects

### 1.1 `TimeRange` — `TrackFlow.Domain.ValueObjects.TimeRange`

| Field        | Type             | Required | Notes                                                                          |
| ------------ | ---------------- | -------- | ------------------------------------------------------------------------------ |
| `StartedAt`  | `DateTimeOffset` | yes      | UTC. The constructor stores `UtcDateTime` (R-005); offset is normalized to `Z`.|
| `EndedAt`    | `DateTimeOffset` | yes      | UTC. Same normalization.                                                       |

**Invariants** (constructor throws `DomainException` on violation):

- `EndedAt > StartedAt` (strict inequality — equality is the zero-duration case rejected at FR-007 in the entity layer that uses it for the live-timer case; for stored `TimeEntry`, equality is also rejected).
- Both ends are valid `DateTimeOffset` values (the type system guarantees this).

**Derived properties**:

- `DurationSeconds: long` = `(long)(EndedAt - StartedAt).TotalSeconds`. Used directly by the LINQ projection for `TimeEntryDto.durationSeconds`.

**Behavior**:

- `OverlapsHalfOpen(TimeRange other): bool` — pure check: `StartedAt < other.EndedAt && EndedAt > other.StartedAt`. Used by `EntryOverlapDetector` (R-004).
- `WithEnd(DateTimeOffset newEnd): TimeRange` — returns a new `TimeRange` (record `init`-style); validates the invariant.

### 1.2 `Money` — `TrackFlow.Domain.ValueObjects.Money`

| Field      | Type              | Required | Notes                                                          |
| ---------- | ----------------- | -------- | -------------------------------------------------------------- |
| `Amount`   | `decimal`         | yes      | Stored as `decimal(18,4)` (R-018).                             |
| `Currency` | `string` (3 chars)| yes      | ISO 4217. Phase 1 stores only `"USD"`; the column is `char(3)`.|

**Invariants**:

- `Amount >= 0`.
- `Currency.Length == 3` and matches `[A-Z]{3}`.

**Behavior**:

- `Money.Zero(currency)`: factory for the zero amount.
- `operator +`, `operator -`, `operator *(decimal scalar)`: same-currency arithmetic; mixed-currency throws `DomainException`. (Spec 002 only uses scalar multiplication for earnings, but the operators land here so Spec 003+ doesn't re-invent them.)

**Wire flattening** (R-018): `TimeEntryDto.hourlyRate` is `number | null`, `TimeEntryDto.earnings` is `number | null`, both serialized as the decimal amount; `InsightsSummaryDto.currency` is a single `string`. No `{ amount, currency }` envelope on the wire.

---

## 2. Entities

### 2.1 `TimeEntry` — `TrackFlow.Domain.TimeTracking.TimeEntry`

A completed unit of recorded work. Entity, GUID PK, rich behavior.

| Field             | Type                | Required | Notes                                                              |
| ----------------- | ------------------- | -------- | ------------------------------------------------------------------ |
| `Id`              | `Guid`              | yes      | Server-generated at `new TimeEntry(...)`.                          |
| `UserId`          | `Guid`              | yes      | FK to `AspNetUsers.Id`. Index `(UserId, StartedAt)`.               |
| `Range`           | `TimeRange`         | yes      | EF Core owned type. Columns: `StartedAt`, `EndedAt`.               |
| `Description`     | `string` (nvarchar(2000)) | no | Empty string when blank, never `null` on storage; nullable at DTO. |
| `ProjectId`       | `Guid?`             | no       | FK to `Projects.Id`. Index `(UserId, ProjectId, StartedAt)`.       |
| `ProjectTaskId`   | `Guid?`             | no       | FK to `ProjectTasks.Id`. Nullable.                                 |
| `IsBillable`      | `bool`              | yes      | Default `false`.                                                   |
| `HourlyRate`      | `Money?`            | no       | EF Core owned type. `null` when non-billable.                      |
| `Earnings`        | `Money?`            | no       | EF Core owned type. `null` when non-billable. Derived at write.    |
| `Timestamps`      | `Timestamps`        | yes      | Owned: `CreatedAt`, `UpdatedAt` UTC.                               |
| `IsDeleted`       | `bool`              | yes      | Default `false`. Soft-delete flag.                                 |

**Invariants** (enforced by constructor + behavior methods):

- `UserId` non-empty.
- `Range` is a valid `TimeRange`.
- If `IsBillable` is `true`, `HourlyRate` and `Earnings` are not `null`.
- If `IsBillable` is `false`, `HourlyRate` and `Earnings` are `null`.
- `Earnings.Amount == (Range.DurationSeconds / 3600m) * HourlyRate.Amount` when billable (recomputed by behavior methods).

**Behavior**:

- `static TimeEntry CreateManual(Guid userId, TimeRange range, string description, Guid? projectId, Guid? taskId, bool isBillable, Money? snapshotRate, IClock clock)` — the canonical create path. Computes `Earnings` from `range.DurationSeconds` and `snapshotRate` when billable. Sets `Timestamps = Timestamps.New(clock.UtcNow)`.
- `static TimeEntry CreateFromTimer(ActiveTimer timer, IClock clock)` — used by `ActiveTimer.Stop`. Same invariants; `Range = new TimeRange(timer.StartedAt, clock.UtcNow)`.
- `void Edit(TimeRange newRange, string newDescription, Guid? newProjectId, Guid? newTaskId, bool newIsBillable, Money? newRate, IClock clock)` — re-applies invariants, recomputes earnings, bumps `UpdatedAt`. Rejects an edit that makes the entry billable without a rate.
- `void SoftDelete(IClock clock)` — sets `IsDeleted = true`, bumps `UpdatedAt`. Idempotent (re-deleting a deleted entry is a no-op).
- The class is `sealed` (Constitution: rich models are the surface; no inheritance hooks).

### 2.2 `ActiveTimer` — `TrackFlow.Domain.TimeTracking.ActiveTimer`

An in-flight timer. At most one per user (enforced by unique filtered index, R-013).

| Field             | Type                | Required | Notes                                                              |
| ----------------- | ------------------- | -------- | ------------------------------------------------------------------ |
| `Id`              | `Guid`              | yes      |                                                                    |
| `UserId`          | `Guid`              | yes      | FK to `AspNetUsers.Id`. Unique filtered index `(UserId) WHERE IsActive = 1`. |
| `StartedAt`       | `DateTimeOffset`    | yes      | UTC server clock at start (`IClock.UtcNow` — R-005).               |
| `Description`     | `string` (nvarchar(2000)) | no | Empty string when blank.                                           |
| `ProjectId`       | `Guid?`             | no       | FK.                                                                |
| `ProjectTaskId`   | `Guid?`             | no       | FK.                                                                |
| `IsBillable`      | `bool`              | yes      | Default `false`.                                                   |
| `HourlyRate`      | `Money?`            | no       | Snapshot of project default at start (or null).                    |
| `IsActive`        | `bool`              | yes      | Always `true` while the row exists (R-013).                        |
| `Timestamps`      | `Timestamps`        | yes      |                                                                    |

**Invariants**:

- `StartedAt` is in the past (the constructor enforces `<= IClock.UtcNow` with a small tolerance for clock skew).
- `IsBillable` ⇒ `HourlyRate != null`.

**Behavior**:

- `static ActiveTimer Start(Guid userId, Guid? projectId, Guid? taskId, string description, bool isBillable, Money? snapshotRate, IClock clock)` — canonical start. Sets `StartedAt = clock.UtcNow`, `IsActive = true`.
- `void UpdateAssignment(string newDescription, Guid? newProjectId, Guid? newTaskId, bool newIsBillable, Money? newRate, IClock clock)` — mutates fields without affecting `StartedAt`. Bumps `UpdatedAt`. Enforces billable-implies-rate invariant.
- `TimeEntry Stop(IClock clock)` — returns the completed `TimeEntry` via `TimeEntry.CreateFromTimer`. **Throws `ZeroElapsedDomainException` when `clock.UtcNow <= StartedAt`** (FR-007). Caller is responsible for `Delete` after a successful stop (the Application service does both inside one DbContext transaction — R-003).
- `void DetachProject()` — used by `ProjectService.SoftDelete` when the deleted project is the one referenced (FR-028a / spec edge case "Project or task deleted while a timer is running"). Sets `ProjectId = null`, `ProjectTaskId = null`. Bumps `UpdatedAt`.

### 2.3 `Project` — `TrackFlow.Domain.Projects.Project`

The minimal owning record for entries. Spec 003 extends.

| Field                | Type                | Required | Notes                                                          |
| -------------------- | ------------------- | -------- | -------------------------------------------------------------- |
| `Id`                 | `Guid`              | yes      |                                                                |
| `UserId`             | `Guid`              | yes      | FK. Index `(UserId, IsDeleted)`.                               |
| `Name`               | `string` (nvarchar(200)) | yes |                                                                |
| `Color`              | `string` (varchar(16))   | yes | Enum constrained to the palette in R-008 (`violet, amber, emerald, sky, rose, slate`). |
| `DefaultHourlyRate`  | `Money?`            | no       | `null` ⇒ unrated.                                              |
| `Timestamps`         | `Timestamps`        | yes      |                                                                |
| `IsDeleted`          | `bool`              | yes      |                                                                |

**Invariants**:

- `Name` is non-empty (trimmed). Length 1–200.
- `Color` is in the allow-list (constructor validates).
- `DefaultHourlyRate?.Amount >= 0`.

**Behavior**:

- `static Project Create(Guid userId, string name, string color, Money? defaultRate, IClock clock)`.
- `void Rename(string newName, IClock clock)`.
- `void SetDefaultRate(Money? newRate, IClock clock)`.
- `void SetColor(string newColor, IClock clock)`.
- `void SoftDelete(IClock clock)`.

### 2.4 `ProjectTask` — `TrackFlow.Domain.Projects.ProjectTask`

Class named `ProjectTask` to avoid the `System.Threading.Tasks.Task` collision (R-017). Wire vocabulary stays `task`.

| Field              | Type                | Required | Notes                                                          |
| ------------------ | ------------------- | -------- | -------------------------------------------------------------- |
| `Id`               | `Guid`              | yes      |                                                                |
| `ProjectId`        | `Guid`              | yes      | FK. Index `(ProjectId, IsDeleted)`.                            |
| `Name`             | `string` (nvarchar(200)) | yes |                                                                |
| `IsBillable`       | `bool`              | yes      |                                                                |
| `Timestamps`       | `Timestamps`        | yes      |                                                                |
| `IsDeleted`        | `bool`              | yes      |                                                                |

**Invariants**:

- `Name` non-empty, length 1–200.
- `ProjectId` non-empty.

**Behavior**:

- `static ProjectTask Create(Guid projectId, string name, bool isBillable, IClock clock)`.
- `void Rename(string newName, IClock clock)`.
- `void SetBillable(bool isBillable, IClock clock)`.
- `void SoftDelete(IClock clock)`.

### 2.5 `GapDismissal` — `TrackFlow.Domain.TimeTracking.GapDismissal`

A tiny per-user, per-local-day, per-gap-key marker used to suppress an already-dismissed gap card within the user's local day (R-009, FR-018).

| Field          | Type           | Required | Notes                                                                                       |
| -------------- | -------------- | -------- | ------------------------------------------------------------------------------------------- |
| `Id`           | `Guid`         | yes      |                                                                                             |
| `UserId`       | `Guid`         | yes      | FK. Index `(UserId, LocalDate, GapKey)`.                                                    |
| `GapKey`       | `string` (varchar(64)) | yes | SHA-256 hash of `(afterEntryId ?? "∅", beforeEntryId ?? "∅", startedAtUtcSecond, endedAtUtcSecond)`. |
| `LocalDate`    | `date`         | yes      | The user's local date the gap belongs to (R-001).                                           |
| `DismissedAt`  | `DateTimeOffset` | yes    | UTC.                                                                                        |
| `Timestamps`   | `Timestamps`   | yes      |                                                                                             |
| `IsDeleted`    | `bool`         | yes      | Default `false`. Used only to soft-delete in the rare case of an admin reset.               |

**Invariants**: `GapKey.Length == 64` (SHA-256 hex), `UserId` non-empty.

---

## 3. Read-only derived views (not stored)

These shapes are computed at query time and returned by the read endpoints. **Each is materialized via a single LINQ projection** (Constitution IV).

### 3.1 `InsightsSummaryDto`

Computed by `InsightsTodayQuery` (R-010). Shape matches `types.ts InsightsSummary` exactly.

```ts
{ date, totalSeconds, billableSeconds, nonBillableSeconds, billableRatio,
  estimatedEarnings, activeTimerIncluded, currency }
```

### 3.2 `GapSuggestionDto`

Computed by `GapsTodayQuery`. The list is derived from the `(UserId, StartedAt)`-ordered scan of today's entries: for each adjacent pair (and between the last entry and `clock.UtcNow` when no timer is running), emit a suggestion whose `durationSeconds > 900`. Entries-with-dismissals join is the only filter beyond that. Shape matches `types.ts GapSuggestion`.

### 3.3 `TimesheetWeekDto`

Computed by `TimesheetWeekQuery`. Groups the user's non-deleted entries within `[weekStarting, weekStarting + 7d)` (UTC bounds derived from the local Mon-start week per R-001) by `(ProjectId, ProjectTaskId)` and projects an array of seven decimal-hour values per row using a server-side `GroupBy` + `Sum` per local-day bucket. Shape matches `types.ts TimesheetWeek` + `TimesheetRow`.

---

## 4. Database schema and indexes

The single EF Core migration `20260515_AddTimeTracking` introduces:

```sql
CREATE TABLE TimeEntries (
  Id              uniqueidentifier PRIMARY KEY,
  UserId          uniqueidentifier NOT NULL REFERENCES AspNetUsers(Id),
  StartedAt       datetimeoffset NOT NULL,
  EndedAt         datetimeoffset NOT NULL,
  Description     nvarchar(2000) NOT NULL DEFAULT '',
  ProjectId       uniqueidentifier NULL REFERENCES Projects(Id),
  ProjectTaskId   uniqueidentifier NULL REFERENCES ProjectTasks(Id),
  IsBillable      bit NOT NULL DEFAULT 0,
  HourlyRateAmount    decimal(18,4) NULL,
  HourlyRateCurrency  char(3) NULL,
  EarningsAmount      decimal(18,4) NULL,
  EarningsCurrency    char(3) NULL,
  CreatedAt       datetimeoffset NOT NULL,
  UpdatedAt       datetimeoffset NOT NULL,
  IsDeleted       bit NOT NULL DEFAULT 0
);
CREATE INDEX IX_TimeEntries_User_Started ON TimeEntries (UserId, StartedAt) WHERE IsDeleted = 0;
CREATE INDEX IX_TimeEntries_User_Project_Started ON TimeEntries (UserId, ProjectId, StartedAt) WHERE IsDeleted = 0;

CREATE TABLE ActiveTimers (
  Id              uniqueidentifier PRIMARY KEY,
  UserId          uniqueidentifier NOT NULL REFERENCES AspNetUsers(Id),
  StartedAt       datetimeoffset NOT NULL,
  Description     nvarchar(2000) NOT NULL DEFAULT '',
  ProjectId       uniqueidentifier NULL REFERENCES Projects(Id),
  ProjectTaskId   uniqueidentifier NULL REFERENCES ProjectTasks(Id),
  IsBillable      bit NOT NULL DEFAULT 0,
  HourlyRateAmount    decimal(18,4) NULL,
  HourlyRateCurrency  char(3) NULL,
  IsActive        bit NOT NULL DEFAULT 1,
  CreatedAt       datetimeoffset NOT NULL,
  UpdatedAt       datetimeoffset NOT NULL
);
CREATE UNIQUE INDEX UX_ActiveTimers_User_Active ON ActiveTimers (UserId) WHERE IsActive = 1;

CREATE TABLE Projects (
  Id              uniqueidentifier PRIMARY KEY,
  UserId          uniqueidentifier NOT NULL REFERENCES AspNetUsers(Id),
  Name            nvarchar(200) NOT NULL,
  Color           varchar(16) NOT NULL,
  DefaultHourlyRateAmount    decimal(18,4) NULL,
  DefaultHourlyRateCurrency  char(3) NULL,
  CreatedAt       datetimeoffset NOT NULL,
  UpdatedAt       datetimeoffset NOT NULL,
  IsDeleted       bit NOT NULL DEFAULT 0
);
CREATE INDEX IX_Projects_User ON Projects (UserId) WHERE IsDeleted = 0;

CREATE TABLE ProjectTasks (
  Id              uniqueidentifier PRIMARY KEY,
  ProjectId       uniqueidentifier NOT NULL REFERENCES Projects(Id),
  Name            nvarchar(200) NOT NULL,
  IsBillable      bit NOT NULL DEFAULT 0,
  CreatedAt       datetimeoffset NOT NULL,
  UpdatedAt       datetimeoffset NOT NULL,
  IsDeleted       bit NOT NULL DEFAULT 0
);
CREATE INDEX IX_ProjectTasks_Project ON ProjectTasks (ProjectId) WHERE IsDeleted = 0;

CREATE TABLE GapDismissals (
  Id              uniqueidentifier PRIMARY KEY,
  UserId          uniqueidentifier NOT NULL REFERENCES AspNetUsers(Id),
  GapKey          varchar(64) NOT NULL,
  LocalDate       date NOT NULL,
  DismissedAt     datetimeoffset NOT NULL,
  CreatedAt       datetimeoffset NOT NULL,
  UpdatedAt       datetimeoffset NOT NULL,
  IsDeleted       bit NOT NULL DEFAULT 0
);
CREATE UNIQUE INDEX UX_GapDismissals_User_Day_Key ON GapDismissals (UserId, LocalDate, GapKey) WHERE IsDeleted = 0;
```

EF Core uses `OwnsOne` for `Timestamps`, `TimeRange`, and `Money` so the C# domain stays encapsulated while the schema is flat. All `Money` columns are `decimal(18,4) NULL` + `char(3) NULL`, NULL together or NOT NULL together (a check constraint enforces the pair).

---

## 5. Lifecycle and state transitions

### 5.1 `ActiveTimer`

```
(none)
   │
   │  TimerService.Start(...)
   ▼
[active]  ← UpdateAssignment(...)  loops here
   │
   │  TimerService.Stop()      (atomic with TimeEntry insert)
   ▼
(deleted — hard delete)
   │
   │ + TimeEntry inserted with Range = (timer.StartedAt, clock.UtcNow)
```

The hard-delete on stop is the **only** place in the spec where a soft-delete is not used. Rationale in R-003.

### 5.2 `TimeEntry`

```
(none)
   │
   │  TimeEntryService.CreateManual / TimerService.Stop / TimesheetService.UpdateCell
   ▼
[active]  ← TimeEntryService.Edit  ← TimesheetService.UpdateCell (when single-replace)
   │
   │  TimeEntryService.SoftDelete / TimesheetService.UpdateCell (when this entry is among the replaced)
   ▼
[soft-deleted]
```

Soft-deleted entries are excluded from every read endpoint (FR-013, FR-016, FR-019, FR-023).

### 5.3 `Project`, `ProjectTask`

```
(none) → [active] → [soft-deleted]
```

A soft-deleted project causes:
- `ActiveTimer.DetachProject()` if the running timer referenced it (FR-028 edge case).
- Completed entries that reference the project keep their reference; their list-endpoint projection still renders the project's name and color (the FK is preserved; the read query joins through it).
- `Project` no longer appears in the dropdown returned by `GET /projects`.

A soft-deleted project's tasks are implicitly hidden from the dropdown but not auto-soft-deleted server-side — the `Tasks` listing endpoint joins on `!Project.IsDeleted` to filter them.

---

## 6. LINQ projection points (Constitution IV)

These are the **only** places entity → DTO mapping happens. No code maps after `.ToListAsync()` / `.FirstOrDefaultAsync()` for any wire response.

| Endpoint                                           | Projection (sketch)                                                                                                                                                                                                                                                                            |
| -------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `GET /api/v1/time-entries?localDate=…`             | `db.TimeEntries.Where(t => t.UserId == u && !t.IsDeleted && t.StartedAt >= fromUtc && t.StartedAt < toUtc).Select(t => new TimeEntryDto { id, startedAt, endedAt, durationSeconds, description, project = t.Project != null ? new ProjectRefDto { id, name = t.Project.Name, color = t.Project.Color } : null, task = …, isBillable, hourlyRate = t.HourlyRate != null ? t.HourlyRate.Amount : (decimal?)null, earnings = t.Earnings != null ? t.Earnings.Amount : (decimal?)null })`. |
| `GET /api/v1/timer`                                | `db.ActiveTimers.Where(t => t.UserId == u && t.IsActive).Select(t => new ActiveTimerDto { id, isRunning = true, startedAt, elapsedSeconds = EF.Functions.DateDiffSecond(t.StartedAt, clock.UtcNow), description, project, task, isBillable, hourlyRate }).FirstOrDefaultAsync()`.             |
| `GET /api/v1/projects`                             | `db.Projects.Where(p => p.UserId == u && !p.IsDeleted).Select(p => new ProjectOptionDto { id, name, client = (string?)null, color, defaultRate = p.DefaultHourlyRate != null ? p.DefaultHourlyRate.Amount : (decimal?)null, tasks = p.Tasks.Where(t => !t.IsDeleted).Select(t => new TaskOptionDto { id, name, isBillable }).ToList() })`. |
| `GET /api/v1/insights/today?timeZone=…`            | `db.TimeEntries.Where(today-window).GroupBy(_ => 1).Select(g => new InsightsSummaryDto { date, totalSeconds = g.Sum(...), billableSeconds = g.Where(billable).Sum(...), … })` plus active-timer sub-query.                                                                                   |
| `GET /api/v1/gaps/today?timeZone=…`                | Two-step: project `db.TimeEntries.Where(today-window).OrderBy(StartedAt).Select(new { id, StartedAt, EndedAt }).ToListAsync()` (this is a thin projection used purely as the input to the in-memory windowing — itself NOT a DTO mapping), then a left-anti-join against `db.GapDismissals.Where(LocalDate == today)` to filter out dismissed gaps, and a final `.Select(new GapSuggestionDto { ... })` projection materializes the wire shape. The intermediate scan is allowed under Constitution IV because the wire mapping (`GapSuggestionDto`) still happens via a projection over a queryable; no entity-shaped objects ever leak past the query boundary. |
| `GET /api/v1/timesheet?weekStarting=…&timeZone=…`  | `db.TimeEntries.Where(week-window).GroupBy(t => new { t.ProjectId, t.ProjectTaskId }).Select(g => new TimesheetRowDto { project, task, isBillable = g.First().IsBillable, hours = new[]{ Mon, Tue, …, Sun } })` with each `Mon..Sun` computed via `g.Where(local-day == n).Sum(t => t.DurationSeconds) / 3600m`. |

Every other endpoint (`POST`, `PATCH`, `DELETE`) returns either no body, a freshly-fetched projection of the affected resource (re-using the same `Select` lambdas above), or RFC 7807 problem details.

---

## 7. Wire / contract alignment

Every DTO shape is a 1:1 port of an interface in `product-plan/sections/time-tracker/types.ts` (or `product-plan/data-shapes/overview.ts`), serialized as camelCase by the default ASP.NET Core JSON serializer (Constitution V). The mapping table:

| `types.ts` interface           | Backend DTO (C# class)        | Wire fields                                                                          |
| ------------------------------ | ----------------------------- | ------------------------------------------------------------------------------------ |
| `TimeEntry`                    | `TimeEntryDto`                | `id, startedAt, endedAt, durationSeconds, description, project, task, isBillable, hourlyRate, earnings` |
| `ActiveTimer`                  | `ActiveTimerDto`              | `id, isRunning, startedAt, elapsedSeconds, description, project, task, isBillable, hourlyRate` |
| `GapSuggestion`                | `GapSuggestionDto`            | `id, afterEntryId, beforeEntryId, startedAt, endedAt, durationSeconds, label`        |
| `TaskOption`                   | `TaskOptionDto`               | `id, name, isBillable`                                                               |
| `ProjectOption`                | `ProjectOptionDto`            | `id, name, client, color, defaultRate, tasks[]` (`client` always `null` in Phase 1)  |
| `InsightsSummary`              | `InsightsSummaryDto`          | `date, totalSeconds, billableSeconds, nonBillableSeconds, billableRatio, estimatedEarnings, activeTimerIncluded, currency` |
| `TimesheetRow`                 | `TimesheetRowDto`             | `project, task, hours, isBillable`                                                   |
| `TimesheetWeek`                | `TimesheetWeekDto`            | `weekStarting, days, rows`                                                           |
| `ProjectRef`, `TaskRef` (small) | `ProjectRefDto`, `TaskRefDto`| `id, name, color` / `id, name`                                                       |

A `ContractShapeTests` xUnit integration test (SC-011) runs each endpoint and asserts JSON property presence + types against the locked `types.ts` set — the test fails if a property is added, dropped, or renamed.
