# Phase 0 Research — Spec 004 (Dashboard)

This file resolves every "needs-research" knob the plan exposes. Each entry uses
the **Decision → Rationale → Alternatives Considered** structure.

---

## R-001 — Reuse Spec 002's `ActiveTimerDto` or introduce a dashboard-specific shape?

**Decision**: Introduce a **new** `DashboardActiveTimerDto` in
`TrackFlow.Application/Dashboard/DTOs/` rather than reusing the existing
`TrackFlow.Application/TimeTracking/DTOs/ActiveTimerDto`.

**Rationale**: The existing Spec 002 `ActiveTimerDto` is shaped for the Time
Tracker page — it carries `IsRunning: bool`, `Project: ProjectRefDto?`, and
`Task: TaskRefDto?` (nested ref objects). The dashboard's wire shape (per
`product-plan/sections/dashboard/types.ts`) is **flat**: `projectId`,
`projectName`, `clientName`, `description`, `startedAt`, `elapsedSeconds`,
`billable`, `hourlyRate`. The two shapes share **no nested types** — flattening
the existing DTO would break the Time Tracker contract; expanding the dashboard
DTO to include the Time Tracker's nested refs would break Constitution V (the
dashboard `types.ts` says `projectName: string`, not a nested ref). Two distinct
DTOs is the only path that keeps both contracts faithful.

**Alternatives considered**:
- *"Share one DTO with both shapes via union":* rejected — JSON would carry a
  shape that matches neither contract.
- *"Modify the Spec 002 DTO":* rejected — breaks Time Tracker tests and would
  force Spec 002's frontend to re-map.
- *"Compute the dashboard fields client-side":* rejected — Constitution VIII
  forbids client-side business logic; the join `Project ⨝ Client` belongs
  server-side.

---

## R-002 — Reuse Spec 003's `BudgetDto` or introduce a dashboard-specific shape?

**Decision**: Introduce a **new** `DashboardBudgetDto` in the dashboard's DTO
folder with the literal shape `{ type: "time" | "money", amount: number }`.

**Rationale**: Spec 003's `BudgetDto` carries the same two fields but uses a
custom JSON converter to flatten the embedded `Budget` value object. The
section's `types.ts` for the dashboard expects the **flattened** shape directly
on the wire. A dashboard-owned DTO sidesteps the converter and keeps the
projection straight (`.Select(p => new ActiveProjectDto { Budget = new
DashboardBudgetDto { Type = p.BudgetType.ToWire(), Amount = p.BudgetAmount }})`).

**Alternatives considered**:
- *"Reuse the existing `BudgetDto`":* possible but couples two contracts; if
  Spec 003 ever evolves the converter (e.g., adds a `currency` field), the
  dashboard contract would silently widen.
- *"Add a shared `Common/DTOs/BudgetDto`":* rejected as premature consolidation
  with no shared owner; revisit in Spec 005 when Reports also need a budget
  shape and a real shared owner emerges.

---

## R-003 — Where to compute local-zone day / week boundaries?

**Decision**: A new pure helper `LocalCalendar` (no DI, no DB) in
`TrackFlow.Application/Dashboard/` exposing three static methods:

```csharp
public static DateOnly TodayIn(string ianaTz, DateTimeOffset utcNow);
public static DateOnly WeekStartIn(string ianaTz, DateTimeOffset utcNow);
public static (DateTimeOffset startUtc, DateTimeOffset endExclusiveUtc) ToUtcRange(
    DateOnly localDate, string ianaTz);
```

`WeekStartIn` returns the Monday of the local week. `ToUtcRange` is used by the
LINQ projections to filter `TimeEntries.StartedAt` against UTC ranges that
correspond to the user's local day boundaries (EF Core cannot evaluate
arbitrary time-zone math inside SQL; we precompute the UTC range and use a
plain `>= startUtc AND < endExclusiveUtc` filter that hits the existing
`IX_TimeEntries_UserId_StartedAt` index).

**Rationale**: The existing `frontend/src/lib/timezone.ts` covers the client
side but the server-side aggregates **must** be authoritative (Constitution
VIII). `LocalCalendar` is pure, has no side effects, takes the clock as a
parameter, and stays trivially unit-testable across DST transitions. Naming
follows the Spec 002 `LocalCalendar`-equivalent helper used by
`TimesheetWeekQuery`.

**Alternatives considered**:
- *"Compute boundaries inside each projection query":* rejected — duplicates
  DST logic across five queries.
- *"Push the tz parameter into EF and let the database compute":* rejected —
  SQL Server's `AT TIME ZONE` exists but is finicky with EF Core query
  translation; the team has already been burned (per
  `project_spec003_learnings.md` — EF SQL Server functions must be tested in
  API.Tests). Precomputing UTC ranges keeps the projection SQL clean.
- *"Take the tz from the JWT instead of the query string":* rejected — the
  JWT does not currently carry tz; adding a claim is out of scope.

---

## R-004 — How does the running-timer contribution land in `daySummary` /
   `weekSummary` without double-counting if the timer stops mid-request?

**Decision**: `DashboardService.GetAsync` reads the `ActiveTimer` **once** at
the start of the request (UTC = `clock.UtcNow`), then passes that single
snapshot to both the day and week projection helpers. Each helper, when
projecting their sums, adds:

```
(in-progress contribution) = (snapshot.StartedAt < endOfDayUtc)
    ? (clamp(snapshotInstant, startOfDayUtc, endOfDayUtc) - max(snapshot.StartedAt, startOfDayUtc))
    : 0
```

…in seconds, plus the corresponding billable / earnings amount, **only when**
the snapshot's `IsActive == true`. The TimeEntries projection already excludes
the in-progress timer because no entry exists yet.

**Rationale**: Removes the race where the timer is stopped between the
`ActiveTimer` read and the `TimeEntries` read — at that point the entry will
appear in `TimeEntries` (because Stop creates the entry inside the same
transaction) **and** the snapshot's `IsActive` would have been `true` at the
beginning. By using a single snapshot taken at the start, we either count the
in-progress contribution OR the materialized entry, never both, never neither.

**Alternatives considered**:
- *"Read ActiveTimer last":* still races the opposite way (under-counts).
- *"Hold a DB transaction across the read":* rejected — read-only endpoints
  should not hold transactions; performance impact on SC-002.
- *"Subtract the running timer's portion from the time-entry sums when the
  entry's range overlaps the snapshot's StartedAt":* rejected — adds complexity
  for an edge case the snapshot approach already handles.

---

## R-005 — Reuse Spec 003's `ClientProjectsQuery` health math or duplicate?

**Decision**: Extract the `burnPercent` / `isOverBudget` / `daysUntilDeadline`
computation from Spec 003's `ClientProjectsQuery` into a shared static helper
`ProjectHealthExpression.For(today: DateOnly)` that returns an
`Expression<Func<Project, ProjectHealthDto>>` consumable by both queries via
LINQ projection composition.

**Rationale**: Constitution IV requires LINQ-projection-only mapping; both
specs need the same math; duplicating the math invites drift (and SC-004 — 100%
correctness — would diverge). An expression-tree builder keeps the projection
inside a single `.Select` without materializing intermediate types. Spec 003's
projection imports the helper without changing its public behavior.

**Alternatives considered**:
- *"Duplicate the math":* rejected — drift risk; doubles the test surface.
- *"Compute health in Application code after materializing":* rejected —
  violates Constitution IV.
- *"Move the health math onto the `Project` domain entity":* tempting but
  the math depends on **aggregated** `TimeEntries` data the entity does not
  carry; pulling those into the entity would denormalize and violate
  Constitution II's "entity owns its invariants" without the matching
  aggregated state ever being safe to keep in memory.

---

## R-006 — Where do `timer-start` / `timer-stop` events come from in the feed?

**Decision**: Introduce a new append-only `TimerEvent` table — see
**Complexity Tracking #1** in `plan.md`. `TimerService.StartAsync` and
`TimerService.StopAsync` each insert one row inside the same DB transaction
they already use. `ActivityFeedQuery` reads from `TimerEvents` with the 30-day
lookback and the `TOP 20` cap.

**Rationale**: Spec 002's `ActiveTimer` is a single-row "current state"
surface that gets overwritten on every Start. There is no way to recover
historical timer events from it. The journal is the smallest viable addition
that delivers FR-051 #2 without inventing a Phase 2-shaped audit log.

**Alternatives considered**:
- *"Derive from `TimeEntries.StartedAt` for start events":* loses the start
  event for the *currently running* timer (no entry exists yet).
- *"Use Spec 002's `ActiveTimer.Timestamps.UpdatedAt`":* polluted by updates
  (e.g., changing description mid-session).
- *"Wait for Spec 007's audit log":* Phase 2; Phase 1 dashboard can't wait.

The journal's column set is a strict subset of what a future audit log would
carry, so Spec 007 can absorb it without a re-migration.

---

## R-007 — Bound the activity-feed query to 20 rows in SQL or in code?

**Decision**: Apply `TOP 20` in SQL (via `.Take(20)`) on each of the three
source projections **independently**, then materialize ≤ 60 rows in memory,
union them, sort, and trim to 20. Synthetic project-status events are
generated last (in memory) and folded into the same sort.

**Rationale**: Each source has its own index (`TimerEvents.UserId,OccurredAt
DESC`; `TimeEntries.UserId,EndedAt DESC`; projects' aggregated burn from the
shared health expression). Three independent indexed reads of 20 rows each are
cheaper than a single UNION ALL query, which SQL Server would have a hard time
optimizing across the three different filter shapes. The in-memory merge is
trivial (≤ 60 rows). Synthetic events are always ≤ N_active_projects × 2
(budget + deadline) — at the SC-002 ceiling, that's ≤ 400 rows in memory,
still trivial.

**Alternatives considered**:
- *"Single UNION ALL query with `TOP 20`":* rejected — opaque to the optimizer
  across mixed sources.
- *"Push the merge into a recursive CTE":* over-engineered.
- *"Fetch unbounded and trim client-side":* rejected — wire bloat, latency.

---

## R-008 — How does the front-end timer tick stay decoupled from the poll?

**Decision**: `DashboardPage` keeps a local `useState<number>` `now` updated by
a `setInterval(() => setNow(Date.now()), 1000)`. The Timer Card receives a
derived `elapsedSeconds = Math.floor((now - new Date(activeTimer.startedAt)
.getTime()) / 1000)`, computed in render. The 60 s `useDashboard` poll
overwrites `activeTimer` (and therefore `startedAt`) — but `now` ticks
independently, so the visible elapsed time never jumps backward; if the server
correction shows the timer was stopped, `activeTimer` becomes `null` and the
tick simply stops being rendered.

**Rationale**: Decoupling the visual tick from the network poll prevents the
elapsed counter from freezing for up to 60 seconds between polls. Computing
from `startedAt` (rather than incrementing the last-fetched
`elapsedSeconds`) means a server correction (clock skew, paused tab) can never
produce a counter that runs faster than wall-clock.

**Alternatives considered**:
- *"Increment `elapsedSeconds` directly":* drifts on tab pause / clock skew.
- *"useEffect on `startedAt` change with `setInterval` inside":* same outcome,
  more cleanup.
- *"Use Spec 002's existing `useTimerTick` hook":* exists in the codebase but
  takes the timer as a context dependency we don't want to import; replicating
  ~10 lines is cleaner.

---

## R-009 — Should the dashboard endpoint accept `tz` as query string or as a
   request header?

**Decision**: **Query string** parameter `?tz={IANA}` (matches the convention
Spec 002 already established for `GET /api/v1/timesheet?tz=...`).

**Rationale**: Consistency with existing Spec 002 endpoints. Avoids the
ambiguity of an HTTP header that some intermediaries strip. Easier to test
via cURL / Postman.

**Alternatives considered**:
- *"Custom header `X-Time-Zone`":* against existing convention.
- *"Embed in JWT":* requires reissuing tokens on tz change; out of scope.
- *"Make tz mandatory":* rejected — backwards compatibility with clients that
  do not yet send tz; we fall back to `UserPreferences.TimeZone` then `UTC`.

---

## R-010 — TanStack Query invalidation: explicit `qk.dashboard()` invalidations
   on every touching mutation, or a generic catch-all?

**Decision**: Explicit invalidations in **each** existing mutation hook
(`useTimerMutations`, `useTimeEntryMutations`, `useProjectMutations`,
`useTaskMutations`). Each `onSuccess` callback appends one line:
`queryClient.invalidateQueries({ queryKey: qk.dashboard() })`.

**Rationale**: Matches the existing Spec 003 R-019 invalidation-graph
discipline (every mutation invalidates exactly the keys it should). A generic
catch-all (e.g., invalidating every query on every mutation) would defeat
TanStack Query's cache and create unnecessary refetches.

**Alternatives considered**:
- *"Server-Sent Events / WebSockets push from the API":* explicitly out of
  scope (spec's Out-of-Scope list).
- *"`refetchInterval: 0` on mutations":* irrelevant — invalidation is the
  right primitive.
- *"Wrap all mutation hooks in a single `useDashboardAwareMutation`":*
  premature abstraction; the four-line addition stays grep-able.

---

## R-011 — Soft-delete behavior for the new `TimerEvent` rows.

**Decision**: `TimerEvent` carries `IsDeleted bool DEFAULT false` per
Constitution VIII but **no soft-delete affordance** is exposed in this spec.
The journal is append-only from the application's perspective. A future audit
spec (Spec 007) may introduce a retention / purge job that flips `IsDeleted`
or hard-deletes.

**Rationale**: Constitution requires the column; the spec requires nothing
about deletion. Defaulting to never-deleted is the safest forward-compat
choice. `ActivityFeedQuery` filters `WHERE IsDeleted = 0` like every other
query in the codebase.

**Alternatives considered**:
- *"Hard delete after 90 days":* out of scope; introduces a background job.
- *"No `IsDeleted` column at all":* violates Constitution VIII.

---

## R-012 — Migration ordering when SQL Server is empty (fresh dev DB) versus
   when prior Spec 003 migrations are applied.

**Decision**: The new migration `20260521_AddDailyHoursGoalAndTimerEvents`
is purely additive — `ADD COLUMN DailyHoursGoal int NOT NULL DEFAULT 8` on
`UserPreferences` and `CREATE TABLE TimerEvents`. No data backfill required:
existing `UserPreferences` rows get the `DEFAULT 8` automatically, and the
`TimerEvents` table starts empty.

**Rationale**: The simplest possible migration. Fresh dev DBs and prod DBs
(if any existed) take the same path. No "fix-up" SQL.

**Alternatives considered**:
- *"Backfill historical timer events from existing TimeEntries":* rejected —
  loses fidelity (the `Description` at start time is unknown; the start
  event's `IsBillable` etc. would have to be guessed).
- *"Two migrations":* rejected — no compelling separation of concerns; one
  migration tells the same story.

---

## R-013 — Should `DashboardController` accept an `Accept` header negotiation?

**Decision**: Default JSON only. No content negotiation, no CSV / XML
representation.

**Rationale**: The wire contract is JSON per `types.ts`. Future CSV exports
of dashboard data would belong in Spec 005 (Reports).

**Alternatives considered**:
- *"Add CSV export":* out of scope; lives in Spec 005.

---

## R-014 — What happens to the `User Preferences` row for users created before
   this migration?

**Decision**: The `UserPreferences` row is created lazily by the existing
`IUserPreferencesService.GetAsync` (Spec 003 already auto-creates a row on
first read). After the migration, every newly-created row gets
`DailyHoursGoal = 8` from the SQL DEFAULT. Existing rows (any user who had
already accessed the preferences endpoint before this migration) also get
`DailyHoursGoal = 8` because the migration's `ALTER TABLE ... ADD COLUMN ...
NOT NULL DEFAULT 8` sets the value on every existing row at migration time.

**Rationale**: This is exactly the behavior FR-060 mandates ("default 8 for
existing rows that lack it"). No application code needed.

**Alternatives considered**: none — this is how `ADD COLUMN ... DEFAULT ...`
works in SQL Server.

---

## R-015 — Where does the dashboard's `clientName` come from when the running
   timer's project has been **soft-deleted** since the timer started?

**Decision**: `ActiveTimerForDashboardProjection` uses a LEFT JOIN to
`Projects` and `Clients` and filters by `IsDeleted = 0` on both. If the
project is now deleted, `projectName` and `clientName` come back as `null`
and the Timer Card renders without a project label (the Design OS export
already handles `null` gracefully — `description` still renders, `Stop` still
works).

**Rationale**: Mirrors the Spec 003 R-008 (ProjectReader soft-delete gap)
learning logged in memory. The running timer's `ProjectId` does **not** get
cleared when its project is soft-deleted (we don't mutate one entity from
another's lifecycle); the projection handles it.

**Alternatives considered**:
- *"Eagerly clear ProjectId on project soft-delete":* domain coupling; risks
  forgetting to do the same for tasks; out of scope.
- *"Throw on soft-deleted project at dashboard read":* user-hostile.

---

## R-016 — Time-zone resolution chain for the `tz` parameter.

**Decision**: `tz` resolution chain in `DashboardService.GetAsync`:

1. If the request query string `tz` is present and is a valid IANA tz string,
   use it.
2. Else if `UserPreferences.TimeZone` is non-empty for the user, use that.
3. Else default to `"UTC"`.

If the resolved tz string is not recognized by .NET's `TimeZoneInfo
.FindSystemTimeZoneById`, fall back to `"UTC"` silently and log a `Warning`.

**Rationale**: Matches the Spec 002 timesheet `tz` resolution chain (already
in `TimesheetWeekQuery`). Silent fallback prevents 500 errors when a client
sends a tz the server doesn't recognize (e.g., a very old IANA name). The
warning lets ops notice the drift.

**Alternatives considered**:
- *"Reject invalid tz with 400":* fail-fast but disrupts the dashboard fetch
  for a recoverable case.
- *"Skip the UserPreferences lookup and only honor the query string":*
  rejected — wastes the preferences row that already exists for other reasons.

---

## R-017 — How is `goalPercent` clamped in the projection?

**Decision**: Computed server-side in `DaySummaryQuery` as
`Math.Min(100, (int)Math.Round((double)totalSeconds / (dailyHoursGoal *
3600.0) * 100.0))`. The clamp happens in C# code after the SQL query returns
the raw `totalSeconds` and the `dailyHoursGoal` row.

**Rationale**: Pushing the clamp into SQL is awkward (mixed numeric types).
The integer clamp in code is one line and is unit-testable in isolation. The
test matrix covers 0 / 50 / 100 / 150 / overflow.

**Alternatives considered**:
- *"Compute client-side":* rejected — Constitution VIII forbids client-side
  business logic; the server is the source of truth.
- *"Return raw and let UI clamp":* mixes presentation with semantics; the
  spec explicitly says `0–100`.

---

## R-018 — `useDashboard` polling: does it interfere with the existing
   per-query refetch intervals from Spec 002 (e.g., `useActiveTimer` polling)?

**Decision**: `useActiveTimer` (Spec 002) continues to poll on its own
schedule (used by the Time Tracker page). The dashboard's `useDashboard`
hook polls **its own** key (`['dashboard']`), and the dashboard page does
**not** use `useActiveTimer` — the dashboard's payload includes its own
`activeTimer` shape. The two queries never collide; they have different
keys and different lifecycles. When the user navigates from the dashboard
to the Time Tracker, the `useDashboard` query unmounts (no more polling)
and `useActiveTimer` mounts.

**Rationale**: Different queries, different keys, different shapes (R-001).
React Query's per-query interval timers are isolated.

**Alternatives considered**:
- *"Have the dashboard read `useActiveTimer` instead of fetching its own
  active timer":* rejected — would require flattening the existing nested
  refs client-side (Constitution VIII violation) and would couple the two
  query keys.

---

## R-019 — Cross-spec query-key invalidation map (extends Spec 003 R-019).

**Decision**: Extend the existing TanStack invalidation map exactly as
follows:

| Mutation | Existing invalidations (Spec 002 / 003) | NEW (this spec) |
|---|---|---|
| `useTimerMutations.startMutation` | `['activeTimer']`, `['timeEntries']` | `['dashboard']` |
| `useTimerMutations.stopMutation` | `['activeTimer']`, `['timeEntries']`, `['timesheetWeek', tz]`, `['insightsToday']`, `['gapsToday']`, `clientProjects(*, *)`, `clientTimeSummary(*)`, `client(*)` (the bulk Spec 003 invalidation) | `['dashboard']` |
| `useTimerMutations.updateMutation` | `['activeTimer']` | `['dashboard']` |
| `useTimeEntryMutations.createMutation` | `['timeEntries']`, `['timesheetWeek', tz]`, `['insightsToday']`, `clientProjects(*, *)`, `clientTimeSummary(*)`, `client(*)` | `['dashboard']` |
| `useTimeEntryMutations.updateMutation` | same as createMutation | `['dashboard']` |
| `useTimeEntryMutations.deleteMutation` | same as createMutation | `['dashboard']` |
| `useProjectMutations.createMutation` | `clientProjects(*, *)`, `projectOptions()` | `['dashboard']` |
| `useProjectMutations.patchMutation` | same | `['dashboard']` |
| `useProjectMutations.setStatusMutation` | same | `['dashboard']` |
| `useProjectMutations.recolorMutation` | same | `['dashboard']` |
| `useTaskMutations.createMutation` | `client(*)`, `clientProjects(*, *)` | `['dashboard']` |
| `useTaskMutations.patchMutation` | same | `['dashboard']` |
| `useTaskMutations.setStatusMutation` | same | `['dashboard']` |
| `useTaskMutations.assignMutation` | same | `['dashboard']` |

Only the **NEW** column is in scope for this spec — the existing
invalidations are untouched.

**Rationale**: Every mutation that could change any of the dashboard's five
regions invalidates the dashboard key, satisfying FR-091's 2-second budget.

**Alternatives considered**: see R-010.

---

## R-020 — Time-zone DB type: store `UserPreferences.TimeZone` as plain
   `nvarchar(64)` or as an indexed type?

**Decision**: **Not in scope for this spec.** `UserPreferences.TimeZone` is
read but not modified here. (Spec 003 already added the column.) This entry
exists only to confirm the field is consumed for the FR-016 fallback chain
without modification.

---

## Summary

All twenty research items resolved. Plan can proceed to Phase 1 (data model
+ contracts) without unresolved blockers. The two documented complexity
deviations (`TimerEvent` entity + `DashboardErrorState` component) are tracked
in `plan.md` under Complexity Tracking.
