# Phase 0 Research: Spec 002 — Time Tracker

**Spec**: [spec.md](./spec.md) · **Plan**: [plan.md](./plan.md) · **Date**: 2026-05-15

The spec and constitution lock the bulk of the technology surface: .NET 9 Onion layout, EF Core + SQL Server, JWT-stateless auth, LINQ projections, FluentValidation, Serilog, xUnit + Moq + FluentAssertions on the backend; React 19 + TypeScript + Vite + Tailwind v4 on the frontend (extending Spec 001 — Shell); the seven `product-plan/sections/time-tracker/` components consumed unchanged; the data-shape contract from `types.ts` and `overview.ts`. The three spec-level clarifications (Q1 — project/task scope; Q2 — timer lifecycle; Q3 — timesheet cell reconciliation) are resolved. This research resolves the narrow patterns the spec didn't pin: how the server resolves the user's "today" and "this week" from a UTC clock, how the idempotent timer-start endpoint behaves under concurrent calls, how overlap detection runs server-side, how earnings are extrapolated live on the client, how the multi-table cell-PATCH transaction stays atomic, and how the new screens extend the existing WCAG 2.1 AA CI gate.

No `NEEDS CLARIFICATION` markers remain in the spec.

---

## R-001: Time-zone handling on the server

- **Decision**: Every read endpoint that has a notion of "today" or "this week" accepts an explicit IANA time-zone identifier from the client as a query parameter (`timeZone=America/New_York`, validated against `TimeZoneInfo.GetSystemTimeZones()` at the controller boundary). The server stores all timestamps in UTC (`startedAt`, `endedAt`, `UpdatedAt`); the LINQ projection materializes the local-day range by converting `(UtcNow, timeZoneId) → local midnight → local midnight + 1 day → back to UTC` once at query time, then filtering on `startedAt` within that UTC half-open interval.
- **Rationale**: The client always knows its own time zone (`Intl.DateTimeFormat().resolvedOptions().timeZone`). Pushing the zone to the server keeps it stateless and avoids round-trip-amplified clock errors. Computing the local-day half-open interval in UTC produces a sargable predicate (`StartedAt >= @fromUtc AND StartedAt < @toUtc`) that the `(UserId, StartedAt)` index covers. The user's calendar day is exactly one of these intervals — DST transitions are handled correctly because the boundary is computed once after the zone shift.
- **Alternatives considered**:
  - **Server stores local times directly** — rejected: ambiguous around DST fall-back hours and forces every later spec (Reports, Dashboard) to know each user's zone before reading.
  - **Server holds a per-user `timeZoneId` profile field** — deferred to a later spec. The spec's A-002 already commits to "browser time zone for Phase 1"; adding a profile-side field is a Spec 003+ concern and would require a Foundation contract amendment.
  - **Compute "today" client-side and pass a date range** — rejected: the client would need to negotiate the day boundary with the server's clock anyway (which moments count as "today" when the request lands at 00:00:30 local?). Treating the zone as the inputs and `UtcNow` as the clock keeps the boundary on one side of the wire.

## R-002: Idempotent timer-start endpoint shape

- **Decision**: `POST /api/v1/timer/start` returns **200 OK** with the existing `ActiveTimer` body when one is already running for the authenticated user, or **201 Created** with the freshly created body when none was running. Optional body fields (`projectId`, `taskId`, `description`, `isBillable`) are honored on the create path only — on the idempotent return path, the existing timer's fields are NOT mutated by `start`. To change a running timer, the client uses `PATCH /api/v1/timer`. The endpoint is transaction-wrapped: the read-existing-timer + insert-new-timer pair executes inside a `SERIALIZABLE` transaction against a unique constraint `(UserId, IsActive)` filtered on `IsActive = true`, so a race between two tabs both calling `start` resolves to one row.
- **Rationale**: HTTP-idempotent semantics: same call, same effect. The 200-vs-201 distinction is the standard signal to the client that "you got the existing one" vs "you got a new one" without changing the body shape (which is identical). The unique filtered index plus serializable transaction makes the at-most-one-timer rule (FR-002, SC-005) a database invariant rather than an application-layer race. Refusing to overload `start` with field updates keeps the contract focused — the spec already provides `PATCH /timer` for that.
- **Alternatives considered**:
  - **`POST /timer/start` always 201; second call fails with 409** — rejected: the client would have to handle the 409 by translating to "fetch existing", which is the same idempotent semantics with extra handling code.
  - **Application-layer "if exists return else create" without serializable transaction** — rejected: two simultaneous tabs would each pass the "if exists" check and create duplicates.
  - **Use an upsert primitive (`MERGE` in T-SQL)** — rejected: ties us to SQL Server and adds query complexity without changing the contract surface.

## R-003: Timer stop semantics and atomicity

- **Decision**: `POST /api/v1/timer/stop` is a transactional unit that (a) reads the user's `ActiveTimer`, (b) constructs a `TimeEntry` whose `TimeRange = (timer.startedAt, IClock.UtcNow)` (the server clock — Q2 clarification), (c) inserts the entry, (d) deletes (hard-deletes) the `ActiveTimer` row, (e) returns the new entry. The transaction is `READ COMMITTED` because the unique-filtered index on `(UserId, IsActive)` already prevents the cross-tab race; the entry insert and timer delete are co-committed via `SaveChangesAsync` in the same `DbContext` scope. If the resulting `TimeRange` would have `end == start` (zero elapsed), the domain entity rejects construction (FR-007); the API returns **422 Unprocessable Entity** and the transaction rolls back.
- **Rationale**: Co-committing the entry insert + timer delete is essential — a crash between the two would otherwise leave both a "dangling completed entry" and a still-running timer. Hard-deleting the `ActiveTimer` (rather than soft-deleting) is correct because that row's only purpose is to represent the in-flight state; once stopped there is no longer an active timer to represent. The completed `TimeEntry` retains the full audit trail (GUID, `UpdatedAt`, `IsDeleted`) per Constitution VIII.
- **Alternatives considered**:
  - **Soft-delete the `ActiveTimer`** — rejected: there is at most one row per user anyway and re-using the row identity adds no information. Hard-delete is cheaper and clearer.
  - **Two endpoint calls (stop timer, then create entry)** — rejected: client-orchestrated atomicity is the canonical anti-pattern.

## R-004: Server-side overlap detection (FR-011)

- **Decision**: Overlap detection runs as a single `IQueryable<bool>` predicate at the repository layer: `db.TimeEntries.Where(t => t.UserId == userId && !t.IsDeleted && t.StartedAt < candidate.EndedAt && t.EndedAt > candidate.StartedAt).AnyAsync()`. For the active-timer overlap check (FR-011 third bullet), a parallel `AnyAsync` against `ActiveTimers` uses `t.StartedAt < candidate.EndedAt` (the active timer's end is `+∞` until stop, so a candidate whose `endedAt > activeTimer.startedAt` overlaps). The two checks short-circuit in the order: zero-or-negative-duration → entry overlap → active-timer overlap. The first failing check produces an RFC 7807 problem with `errors: { "interval": ["overlaps entry <id>"] | ["overlaps the running timer"] }`. On `PATCH`, the entry being edited is excluded from its own overlap check via `t.Id != candidate.Id`.
- **Rationale**: The half-open interval comparison `(a.start < b.end) AND (a.end > b.start)` is the canonical interval-overlap test and is **index-friendly** with the `(UserId, StartedAt)` composite index (SQL Server can range-scan on `StartedAt` and filter on the second predicate in-row). Two short range-scans are cheaper than materializing the day's entries and looping in C#, and they preserve Constitution IV — no post-materialization logic.
- **Alternatives considered**:
  - **Materialize the day and check in C#** — rejected: more code, slower on large days, and would push business logic into Application layer that belongs in a query predicate.
  - **DB-level constraint (an `EXCLUDE` constraint)** — rejected: SQL Server has no native overlap-exclusion constraint. T-SQL triggers or a check constraint with a function would re-implement what the application-layer predicate does, with worse error messages.

## R-005: Server clock abstraction (`IClock`)

- **Decision**: Reuse the existing `IClock` interface and `SystemClock` implementation from Foundation (`TrackFlow.Domain/Abstractions/IClock.cs`, `TrackFlow.Infrastructure/Time/SystemClock.cs`). Every place that needs the current moment — `start`, `stop`, `Update`'s `UpdatedAt`, the "today" query window, etc. — receives `IClock` via constructor injection and calls `clock.UtcNow`. Domain tests inject a `FakeClock` returning a fixed `DateTimeOffset` for deterministic invariant assertions.
- **Rationale**: Constitution III bans `new` for services and demands testable dependencies. Foundation already established this abstraction for JWT-expiry math (`expiresAt = clock.UtcNow + 8h`); the same abstraction extends without ceremony to timer math. `DateTimeOffset` (rather than `DateTime`) keeps the type honest about UTC vs local — a constant source of subtle bugs avoided by the type system.
- **Alternatives considered**:
  - **Static `DateTime.UtcNow` calls in entities** — rejected: untestable and violates Constitution III.
  - **Pass a `DateTimeOffset` parameter to every domain method that needs "now"** — rejected: leaks the abstraction into every caller; injecting `IClock` once is cleaner.

## R-006: Live elapsed-time and earnings extrapolation on the client (FR-005, FR-020)

- **Decision**: A single `useActiveTimer()` hook (TanStack Query under the hood) holds the most recent server payload `{ id, startedAt, isBillable, hourlyRate, ... }`. The hook also subscribes to a `setInterval(_, 1000)` that updates a local `nowTick` state every second; the rendered elapsed seconds = `Math.floor((nowTick - new Date(startedAt).getTime()) / 1000)`. Estimated earnings = `(elapsedSeconds / 3600) * hourlyRate` (when billable). On reload, the freshly-fetched server payload provides the canonical `startedAt`; the per-second tick resumes from the difference. The hook clears the interval when the timer becomes inactive or when the component unmounts.
- **Rationale**: This places ALL elapsed-time computation on the client UI tier (a UI-state concern per Constitution VIII), with the server clock as the single source of truth (Q2 clarification). Reloads recover exact elapsed time because the server holds `startedAt`. The 1 Hz tick keeps SC-008 drift bounded to under one second per minute trivially.
- **Alternatives considered**:
  - **Server pushes elapsed-time updates via SSE / WebSocket** — rejected for Phase 1: heavyweight transport for a value the client can compute correctly from `startedAt`. Real-time push becomes interesting when multi-device sync ships (Phase 3).
  - **Animate elapsed time via `requestAnimationFrame`** — rejected: 60 fps for a once-per-second display wastes CPU on a feature that is constantly visible in the UI chrome.

## R-007: Quarter-hour quantization for the timesheet (A-007)

- **Decision**: The timesheet cell PATCH accepts a decimal hours value, normalizes it to the nearest 0.25 server-side via `Math.Round(input * 4) / 4`, and returns the normalized value in the response. The UI displays the normalized value after save and emits a transient toast "Rounded to 1.75 h" only when the rounded value differs from the input. The minimum non-zero value is `0.25`; zero clears the cell (treated as a delete-all-entries operation for that cell).
- **Rationale**: Quantizing server-side (rather than client-side) keeps the rounding rule in one place and prevents drift if a future spec adds another timesheet client (mobile, desktop). The visible "rounded to" toast is a courtesy — it makes the rule self-explanatory without an explicit help affordance.
- **Alternatives considered**:
  - **Free-form decimal** — rejected: produces ugly column totals (`3.7666…` h on a Friday) and inconsistent invoicing in Spec 005.
  - **Six-minute (0.1 h) increments** — rejected: spec A-007 commits to 0.25.

## R-008: Project color palette (FR-028)

- **Decision**: `Project.color` is a constrained string accepting the locked Design OS palette enum: `'violet' | 'amber' | 'emerald' | 'sky' | 'rose' | 'slate'`. The set is sourced from the colors `product-plan/sections/time-tracker/sample-data.json` uses (`violet`, `emerald`, `slate`) plus the secondary accents documented in `product-plan/README.md`. Server-side validation rejects any other string. The frontend's `ManageProjectsModal` exposes a six-swatch picker; new projects default to the next color round-robin from the user's existing project count.
- **Rationale**: Constraining to the locked palette enforces Constitution VII at the data layer — a future spec cannot introduce off-palette accents by mistake. Hex strings would invite drift.
- **Alternatives considered**:
  - **Hex color strings** — rejected: allows off-palette values and pushes color governance to code review.
  - **Color from the project's hashed name** — rejected: surprising and non-editable.

## R-009: Gap dismissal persistence (FR-018)

- **Decision**: A small `GapDismissals` table stores `(UserId, GapKey, LocalDate, DismissedAtUtc, UpdatedAt, IsDeleted)`. The `GapKey` is a deterministic hash of `(afterEntryId ?? "∅", beforeEntryId ?? "∅", startedAtUtcSecond, endedAtUtcSecond)` so a gap's identity is stable across reads but invalidates the moment either bounding entry's interval shifts. `LocalDate` (a `date` column, not `datetime`) is the user's local-day of the gap's `startedAt`. The `GapsTodayQuery` joins the derived gap list with `GapDismissals` for the user's current local-date and excludes matches. A nightly cleanup job is **not** introduced — rows are functionally retired the moment the local-date no longer matches "today", and storage cost is trivial (a row per dismissed gap, perhaps a few rows per user per week).
- **Rationale**: FR-018 demands that dismissals survive a reload **within the same local day** but **not into the next day**. Server-side persistence with a local-date key satisfies both clauses without inventing a client-side cache. The deterministic `GapKey` keeps the join cheap (B-tree index on `(UserId, LocalDate, GapKey)`) and self-invalidates when the user shifts an entry that bounded the dismissed gap — the natural and expected outcome.
- **Alternatives considered**:
  - **Client-side `sessionStorage`** — rejected: doesn't survive a page reload reliably across browsers and forks the source of truth between tabs.
  - **Client-side `localStorage`** — rejected: surfaces "I dismissed it on Chrome, why does it still show on my phone?" UX bugs once Phase 3 multi-device sync ships.
  - **Server-side without `LocalDate`, with explicit cleanup at midnight** — rejected: complicates the rollover with a background job for what a date filter handles for free.

## R-010: Insights aggregation strategy (FR-019, FR-020, SC-008)

- **Decision**: `GET /api/v1/insights/today?timeZone=…` issues a single `IQueryable` projection that materializes the insights summary directly: a `Select(g => new InsightsSummaryDto { ... })` on a `GroupBy(_ => 1)` over the day's entries, with the `activeTimer.startedAt` joined in as a sub-query and added to `totalSeconds` and (if billable) `billableSeconds` via `EF.Functions.DateDiffSecond(activeTimer.startedAt, clock.UtcNow)`. The endpoint is intentionally cheap (one round trip, fully sargable). The frontend's `useInsightsToday()` hook layers the per-second client-side extrapolation on top (R-006) so the user sees sub-second updates without refetching.
- **Rationale**: Materializing the aggregate at the query level satisfies Constitution IV. The hybrid (server-aggregated baseline + 1 Hz client extrapolation) gives SC-008's "< 1 s drift per minute" almost for free. Re-fetching the baseline once on every `start` / `stop` / `update` mutation invalidation re-bases the extrapolation cheaply.
- **Alternatives considered**:
  - **Materialize entries client-side and aggregate in JavaScript** — rejected: violates Constitution V (the aggregate is part of the wire contract per `types.ts`) and would re-compute totals on every render.
  - **Polling the insights endpoint every second** — rejected: 60 requests per minute per user is wasteful when the algebra is trivial.

## R-011: Hourly-rate snapshot on entries (A-004)

- **Decision**: `TimeEntry.HourlyRate` is a stored `Money` value (the snapshot). On create, the `TimeEntryService` reads the project's `defaultHourlyRate` at that moment and copies it onto the entry. On `PATCH`, the client may explicitly send a new `hourlyRate` to overwrite — there is no automatic re-read of the project's rate. Earnings is a stored decimal derived at insert / edit time from `(durationSeconds / 3600) * hourlyRate.amount`, also persisted. Both fields are NULL when the entry is non-billable.
- **Rationale**: A historical invoice generated from an entry must remain stable when a project's rate changes later. Storing both `hourlyRate` and `earnings` is mild denormalization that the constitution accepts because each value is the result of a domain decision at the moment of capture; re-deriving from a live rate would produce different invoices on the same entry over time.
- **Alternatives considered**:
  - **Compute earnings on every read from a live project rate** — rejected: produces inconsistent past invoices, a category of bug the constitution's API-first stance is meant to prevent.
  - **Store only `hourlyRate`, derive `earnings` at read** — rejected: every read endpoint would re-compute; LINQ projection is cheap, but `earnings` is part of the wire contract (`TimeEntry.earnings` in `types.ts`) and projecting it from `(duration, rate)` in every query is wasted work.

## R-012: Timesheet cell PATCH transaction (FR-026, Q3)

- **Decision**: `PATCH /api/v1/timesheet/cell` accepts `{ projectId, taskId?, localDate, hoursValue, confirmedReplacementCount? }`. The endpoint executes inside a `READ COMMITTED` transaction:
  1. Project the day's local-time window into UTC via R-001.
  2. Query the candidate entries `WHERE UserId = @u AND ProjectId = @p AND (TaskId = @t OR (TaskId IS NULL AND @t IS NULL)) AND !IsDeleted AND StartedAt >= @fromUtc AND StartedAt < @toUtc`.
  3. If the candidate count is `>= 2` and `confirmedReplacementCount != candidateCount`, return **409 Conflict** with `{ "code": "confirmation-required", "candidateCount": N }`. The client re-sends with `confirmedReplacementCount = N` after the user confirms.
  4. Soft-delete every candidate entry (`IsDeleted = true`, `UpdatedAt = clock.UtcNow`).
  5. If `hoursValue > 0`, insert one new `TimeEntry` with `startedAt = 09:00 local (converted to UTC)`, `endedAt = startedAt + hoursValue * 3600 s`, `description` per FR-026, `isBillable` from the task's billable flag, `hourlyRate` snapshot from `Project.defaultHourlyRate`.
  6. `SaveChangesAsync()` commits both the soft-delete batch and the insert.
- **Rationale**: The 409-with-`candidateCount` round trip implements the confirmation step server-side, so a malicious client can't bypass it by skipping the dialog. The atomic transaction guarantees the cell never observes a half-completed replacement. Reusing the same overlap-detection predicates (R-004) keeps the candidate query a single index range-scan.
- **Alternatives considered**:
  - **Client-only confirmation** — rejected: trivially bypassable, breaks SC-014's audit of multi-entry replacements.
  - **Hard-delete the replaced entries** — rejected: violates Constitution VIII's soft-delete uniformity; reports/invoices would silently lose history.

## R-013: Single-active-timer enforcement at the database level

- **Decision**: The `ActiveTimers` table carries a **unique filtered index** `(UserId) WHERE IsActive = 1` (created in the EF Core migration as a `HasFilter("[IsActive] = 1")` on `HasIndex`). The `IsActive` column is always `true` for any row in the table; if a future schema wants to preserve a stopped timer's row, the filter is what keeps it unique. Together with the R-002 serializable transaction at `POST /timer/start`, this guarantees FR-002 / SC-005 even under concurrent multi-tab pressure.
- **Rationale**: A database constraint that enforces a business invariant is always preferable to an application-layer check. The unique-filtered index is the SQL Server-native way to express "at most one row per user matching a predicate". The filter is a no-op in the current spec (because we hard-delete on stop) but it future-proofs the table if a later spec keeps stopped rows around.
- **Alternatives considered**:
  - **A `UNIQUE (UserId)` constraint without a filter** — rejected: would prevent a user from ever starting a second timer in their lifetime once a row exists for them.
  - **Application-layer enforcement only** — rejected: races, as discussed in R-002.

## R-014: Frontend cache strategy with TanStack Query

- **Decision**: A single `QueryClient` is created in `frontend/src/main.tsx` and provided via `<QueryClientProvider>` wrapping `<AppRouter />`. Query keys are stable and structured:
  - `['timer']` — the active timer
  - `['timeline', localDateIso]` — the day's entries
  - `['insights', localDateIso]` — the day's insights
  - `['gaps', localDateIso]` — the day's gaps
  - `['timesheet', weekStartingIso]` — the week's grid
  - `['projects']` — the user's projects (with nested tasks)

  Mutation invalidation:
  - `start` → invalidate `['timer']`, `['insights', today]`
  - `stop` → invalidate `['timer']`, `['timeline', today]`, `['insights', today]`, `['gaps', today]`
  - `update-timer` → invalidate `['timer']`, `['insights', today]` (rate change can shift earnings)
  - `create-entry`, `update-entry`, `delete-entry` → invalidate `['timeline', today]`, `['insights', today]`, `['gaps', today]`, plus `['timesheet', currentWeek]` if the entry's day falls in it
  - `update-cell` → invalidate `['timesheet', weekStarting]`, `['timeline', day]`, `['insights', day]`, `['gaps', day]`
  - `dismiss-gap` → invalidate `['gaps', today]`
  - project / task mutations → invalidate `['projects']` (and `['timeline', today]` / `['timesheet', ...]` only if a project rename or color change affects rendered rows)
  Default options: `staleTime: 30_000` for read queries; the active timer overrides to `staleTime: 0` so reload always re-fetches; no automatic background `refetchOnWindowFocus` for Phase 1 (avoids spam when a user switches tabs).
- **Rationale**: Centralizing the cache + invalidation policy in this one file makes it auditable and ensures every mutation surfaces the right read paths. Stable key shapes keep React DevTools and TanStack Query devtools usable for debugging. The conservative `refetchOnWindowFocus: false` matches Phase 1's expectation that the server doesn't push updates — refetches happen as a consequence of explicit user mutation only.
- **Alternatives considered**:
  - **Hand-rolled `useEffect` + `useState` per fetcher** — rejected: every mutation would need to know the entire fan-out of dependent reads, with high risk of stale UI bugs.
  - **SWR** — rejected: TanStack Query is the more capable + better-maintained successor in 2025; the team already converged on it for the upcoming dashboard/reports specs.

## R-015: A11y CI gate extension (FR-041, SC-013)

- **Decision**: Extend Spec 001's `__tests__/a11y/allScreens.axe.test.tsx` with two new test cases plus a separate `timeTrackerScreens.axe.test.tsx` for the dialogs: render `TimeTrackerPage` (Tracker view, Timesheet view), `ManageProjectsModal` (open + new-project form + delete-confirmation), and `ConfirmCellReplaceDialog` (open with N=3 candidates) each inside the same `vitest-axe` harness Shell put in place. Configure `axe-core` rule tags `wcag2a, wcag2aa, wcag21a, wcag21aa` (unchanged from Shell). The build fails on any new violation; existing violations from Shell continue to be the gate's floor.
- **Rationale**: One a11y gate, one rule set. The Shell's gate is the established floor; this spec adds rows to it rather than introducing a separate runner. SC-013 names "zero new Level AA violations" which is what `expect(await axe(container)).toHaveNoViolations()` already enforces.
- **Alternatives considered**:
  - **Add Playwright a11y for "real browser" coverage** — deferred to a later spec; jsdom + axe-core has the same rule engine as a real browser for the WCAG 2.1 AA set.
  - **Manual checklist** — rejected: the spec explicitly demands automation (FR-041 / SC-013).

## R-016: Server response shape for timer `start` idempotency

- **Decision**: `POST /api/v1/timer/start` returns `200 OK` (idempotent existing) or `201 Created` (new), with the body shape `ActiveTimer` from `types.ts` in both cases — same payload, different status code. A `Location: /api/v1/timer` header is set on `201`. The frontend's `useTimerMutations.startTimer()` consumes the body uniformly and the status code is informational (used only for analytics in a later spec).
- **Rationale**: Single response schema simplifies client typing (one `Promise<ApiResult<ActiveTimer>>`) while still letting HTTP do its job of signaling "you got a fresh resource" vs "you got the existing one". This also future-proofs the surface — a later spec could pivot 201-only behavior to a separate endpoint without breaking the body contract.

## R-017: Domain-entity naming (`Task` collision)

- **Decision**: The domain class for an item under a project is named `ProjectTask` (not `Task`) to avoid the C# namespace collision with `System.Threading.Tasks.Task` that every async method already uses. The JSON contract still serializes property names as `task`, `taskId`, `taskName` to honor the `TaskRef` shape in `types.ts`. EF Core configuration names the table `ProjectTasks`.
- **Rationale**: `using TrackFlow.Domain.Projects;` would otherwise conflict with `using System.Threading.Tasks;` at every Application-layer file. Renaming the domain class — while keeping the wire vocabulary unchanged — costs one identifier and saves repeated explicit-qualification noise across the codebase.
- **Alternatives considered**:
  - **Name it `Task`, alias one or the other at every using site** — rejected: chronic friction in every new file.
  - **Name it `TaskItem`** — rejected: less specific; the entity is precisely a task on a project, not a generic to-do item.

## R-018: Money serialization

- **Decision**: `Money` is stored as two columns on the entity: `HourlyRateAmount` (`decimal(18,4)`) and `HourlyRateCurrency` (`char(3)`, fixed `"USD"` for Phase 1). The DTOs flatten it back into a single number field — `hourlyRate: number | null` — and a separate `currency: string` on the `InsightsSummary` shape (matching `types.ts`). On the wire there is no `Money` envelope. The Domain type is the encapsulation; the wire shape conforms to the locked contract.
- **Rationale**: `types.ts` declares `hourlyRate: number | null` and `earnings: number | null`, not `Money` objects. The Money value object provides domain-side type safety (no accidentally adding two USD amounts to two EUR amounts in Phase 3 when multi-currency lands), while the wire stays flat to honor Constitution V.
- **Alternatives considered**:
  - **Drop the Money value object, store decimals directly** — rejected: violates FR-038 and pushes future multi-currency work into every call site.
  - **Serialize `Money` as `{ amount, currency }` on the wire** — rejected: would diverge from `types.ts` and break Constitution V.

## R-019: Migration strategy

- **Decision**: One EF Core migration named `AddTimeTracking` introduces all five new tables (`TimeEntries`, `ActiveTimers`, `Projects`, `ProjectTasks`, `GapDismissals`) plus their indexes in a single `Up()`. The down-migration (`Down()`) drops all five tables and indexes in reverse order. The migration is applied to the dev database via `dotnet ef database update` and rolled into the implementation phase's first task.
- **Rationale**: A single migration per spec is the convention the constitution implies (one spec, one schema delta). Splitting into many small migrations would obscure the link between this spec and the schema change and would make rolling back the spec harder.
- **Alternatives considered**:
  - **Five migrations, one per table** — rejected: more files, no benefit at this scale.
  - **Defer the migration to the implementation phase only** — rejected: writing the migration file is part of the design surface; the columns and indexes are documented in `data-model.md` and the migration is the executable form.
