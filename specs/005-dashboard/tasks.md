# Tasks: Spec 004 — Dashboard

**Input**: Design documents from `D:\Side_PRJs\TrackFlow\specs\005-dashboard\`
**Branch**: `005-dashboard`
**Prerequisites**: [`plan.md`](./plan.md), [`spec.md`](./spec.md), [`research.md`](./research.md), [`data-model.md`](./data-model.md), [`contracts/`](./contracts/), [`quickstart.md`](./quickstart.md)

**Tests**: This spec is test-mandatory per Constitution VI. Every Domain entity, every Application service, every API endpoint has its test task. Frontend tests follow `product-plan/sections/dashboard/tests.md`.

**Organization**: Tasks are grouped by user story (US1, US2, US3, US4, US5) so each story can be implemented and validated independently. Within a story, follow **Domain → Application → Infrastructure → API → Frontend**.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Different files, no dependency on incomplete tasks — safe to parallelize
- **[Story]**: `US1` / `US2` / `US3` / `US4` / `US5` — maps to user stories in [`spec.md`](./spec.md)

## Conventions for the implementing model (READ THIS FIRST)

- **One task = one commit**. Commit message format: `[T###] short description`.
- **Constitution rules — NEVER violate**:
  - No `new` for services — constructor inject everything via DI.
  - No AutoMapper / Mapster — entity-to-DTO mapping is **only** via `.Select(...)` LINQ projections inside an IQueryable chain, terminating in `ToListAsync()` / `FirstOrDefaultAsync()`. **Never** map after materialization.
  - No edits anywhere under `product-plan/` — that folder is locked.
  - Domain depends on nothing beyond .NET BCL. No NuGet packages added to `TrackFlow.Domain`.
  - Every new entity carries `Guid` PK + `Timestamps` + `IsDeleted`.
  - Every endpoint is `[Authorize]`, JWT-scoped, returns 401 on missing token; cross-user reads MUST return 404 (never another user's row).
- **When a task says "see data-model.md §X.Y"**, read that section before writing code — the field list, types, and signatures there are normative.
- **When a task says "see plan.md §Foo"**, the section title appears verbatim in `plan.md`.
- **When a task says "see research.md R-NN"**, the named research item explains the decision; don't second-guess it.
- **Wire shape is fixed** by [`contracts/dashboard.yaml`](./contracts/dashboard.yaml) and `product-plan/sections/dashboard/types.ts`. Do not add or rename DTO fields.
- **No new NuGet packages. No new npm packages.** Every dependency you need already exists in the solution.
- **camelCase JSON**: leave the default ASP.NET Core serializer alone; do not add `[JsonPropertyName]` attributes (Constitution V).
- **A11y rule**: every interactive UI element needs a label (FR-092). The axe gate runs in the polish phase but you may run `npm run test` locally after each frontend task.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Verify the branch baseline before extending it.

- [ ] T001 Verify branch state: run `git status` (expected: clean tree on `005-dashboard`) and `git log --oneline -5` (expected: most recent commits are the spec-kit artifacts from `/speckit-specify`, `/speckit-clarify`, `/speckit-plan`). If the tree is dirty, stop and report.
- [ ] T002 Verify Spec 003 baseline is green: `dotnet test TrackFlow.sln` and `cd frontend && npm run test -- --run` MUST both pass before any Spec 004 code change. If either fails, stop and report — the baseline must be solid.
- [ ] T003 [P] Read in this order: [`plan.md`](./plan.md) §Technical Context + §Constitution Check + §Complexity Tracking, [`data-model.md`](./data-model.md) all sections, [`research.md`](./research.md) R-001 through R-020, [`contracts/dashboard.yaml`](./contracts/dashboard.yaml). Confirm you understand: (a) the four-layer Onion dependency direction, (b) the 9 DTO shapes that must match `product-plan/sections/dashboard/types.ts` exactly, (c) the Q1–Q8 clarifications baked into the plan, (d) the two documented deviations (`TimerEvent` entity + `DashboardErrorState` component).

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Domain primitives, schema migration, DI wiring, and frontend infrastructure that EVERY user story needs. **No user-story work begins until Phase 2 is complete.**

### Domain primitives — TimerEvent entity + enum (parallel; pure code)

- [ ] T004 [P] Create enum `TimerEventKind` at `src/TrackFlow.Domain/TimeTracking/TimerEventKind.cs` per [`data-model.md`](./data-model.md) §2.3. Backing type `byte`. Members: `Start = 0`, `Stop = 1`. Add a `public static class TimerEventKindExtensions` in the same file with two extension methods: `public static string ToWire(this TimerEventKind k)` returning `"timer-start"` for `Start` and `"timer-stop"` for `Stop`; and `public static TimerEventKind FromWire(string s)` accepting the same two strings (throw `ArgumentException` otherwise). Add `using System;`.
- [ ] T005 [P] Create entity `TimerEvent` at `src/TrackFlow.Domain/TimeTracking/TimerEvent.cs` per [`data-model.md`](./data-model.md) §2.1. Sealed class. Properties (all `private set`): `Guid Id`, `Guid UserId`, `TimerEventKind Kind`, `DateTimeOffset OccurredAt`, `Guid? ProjectId`, `Guid? ProjectTaskId`, `bool IsBillable`, `Money? HourlyRate`, `string Description = ""`, `Timestamps Timestamps`, `bool IsDeleted`. Private parameterless constructor. Two static factories: `public static TimerEvent LogStart(Guid userId, Guid? projectId, Guid? taskId, bool isBillable, Money? hourlyRate, string description, IClock clock)` and the analogous `LogStop(...)`. Both factories:
  - Throw `DomainException` when `userId == Guid.Empty`.
  - Trim `description`; if trimmed length > 2000 throw `DomainException("Description must not exceed 2000 characters.")`.
  - `Id = Guid.NewGuid()`, `OccurredAt = clock.UtcNow`, `Timestamps = Timestamps.New(clock)`, `IsDeleted = false`.
  - `Kind = TimerEventKind.Start` for `LogStart`, `Stop` for `LogStop`.
  - Use `ArgumentNullException.ThrowIfNull(clock)`.
  - No `Edit` / `Update` / `SoftDelete` methods — the entity is append-only in this spec.

### Domain primitives — TimerEvent tests (parallel; depend on T004, T005)

- [ ] T006 [P] Create `tests/TrackFlow.Domain.Tests/TimeTracking/TimerEventKindTests.cs`. Cover: `ToWire(Start) == "timer-start"`; `ToWire(Stop) == "timer-stop"`; `FromWire("timer-start") == Start`; `FromWire("timer-stop") == Stop`; `FromWire("bogus")` throws `ArgumentException`; round-trip both directions. Use xUnit + FluentAssertions. Take `TestClock` from existing test helpers if a clock is needed (it isn't here — pure enum).
- [ ] T007 [P] Create `tests/TrackFlow.Domain.Tests/TimeTracking/TimerEventTests.cs`. Use a `TestClock` (mirror the existing pattern used in `TrackFlow.Domain.Tests/TimeTracking/TimeEntryTests.cs` — if no `TestClock` helper exists, create one inline: `private sealed class FixedClock(DateTimeOffset now) : IClock { public DateTimeOffset UtcNow => now; }`). Cover:
  - `LogStart` happy path produces `Kind == Start`, `OccurredAt == clock.UtcNow`, `Id != Guid.Empty`, `Timestamps.CreatedAt == clock.UtcNow`.
  - `LogStop` analogous.
  - `userId == Guid.Empty` throws `DomainException`.
  - `description` of 2001 chars throws `DomainException`; 2000 chars is accepted.
  - `description = null` becomes `""` (trim-null-to-empty).
  - `description = "  hello  "` is trimmed to `"hello"`.
  - `clock = null` throws `ArgumentNullException`.
  - `HourlyRate` is optional and preserved as-is when non-null.

### Domain — extend `UserPreferences` (sequential — single file)

- [ ] T008 Extend `src/TrackFlow.Domain/Preferences/UserPreferences.cs` per [`data-model.md`](./data-model.md) §2.2. **Read the existing file first** (it already has `UserId`, `LastSelectedClientId`, `Timestamps`, `IsDeleted`, `ForUser`, `SetLastSelectedClient`). Add:
  - One property: `public int DailyHoursGoal { get; private set; }`.
  - Inside `ForUser`, after `LastSelectedClientId = null`, set `DailyHoursGoal = 8`.
  - One new method `public void SetDailyHoursGoal(int value, IClock clock)`. Body:
    ```csharp
    ArgumentNullException.ThrowIfNull(clock);
    if (value < 1 || value > 24)
        throw new DomainException("DailyHoursGoal must be between 1 and 24.");
    DailyHoursGoal = value;
    Timestamps = Timestamps.Touch(clock);
    ```
  - Do NOT touch any existing field or method beyond `ForUser`. Keep the class `sealed` and the parameterless constructor private.

- [ ] T009 Create `tests/TrackFlow.Domain.Tests/Preferences/UserPreferencesGoalTests.cs`. Cover:
  - `ForUser(...)` initializes `DailyHoursGoal == 8`.
  - `SetDailyHoursGoal(8, clock)` succeeds; `DailyHoursGoal == 8`; `Timestamps.UpdatedAt` is bumped.
  - `SetDailyHoursGoal(1, clock)` succeeds.
  - `SetDailyHoursGoal(24, clock)` succeeds.
  - `SetDailyHoursGoal(0, clock)` throws `DomainException`.
  - `SetDailyHoursGoal(25, clock)` throws `DomainException`.
  - `SetDailyHoursGoal(-1, clock)` throws `DomainException`.
  - `SetDailyHoursGoal(8, null)` throws `ArgumentNullException`.

### Domain — abstractions (interface; depends on T005)

- [ ] T010 [P] Create `src/TrackFlow.Domain/Abstractions/ITimerEventRepository.cs` per [`data-model.md`](./data-model.md) §3.1. Two methods exactly:
  ```csharp
  using TrackFlow.Domain.TimeTracking;
  namespace TrackFlow.Domain.Abstractions;
  public interface ITimerEventRepository
  {
      Task AppendAsync(TimerEvent ev, CancellationToken ct);
      Task<IReadOnlyList<TimerEvent>> ListRecentAsync(
          Guid userId, DateTimeOffset sinceUtc, int top, CancellationToken ct);
  }
  ```
  `AppendAsync` enlists in the ambient EF `DbContext` SaveChanges (called by the orchestrating service). No `SaveChangesAsync` inside the repo.

### Pure helper — LocalCalendar (parallel; pure code)

- [ ] T011 [P] Create `src/TrackFlow.Application/Dashboard/LocalCalendar.cs` per [`data-model.md`](./data-model.md) §7 and [`research.md`](./research.md) R-003. `internal static class LocalCalendar` (or `public` — pick `public` so tests can reach it without InternalsVisibleTo). Three methods:
  ```csharp
  public static DateOnly TodayIn(string ianaTz, DateTimeOffset utcNow);
  public static DateOnly WeekStartIn(string ianaTz, DateTimeOffset utcNow);
  public static (DateTimeOffset startUtc, DateTimeOffset endExclusiveUtc) ToUtcRange(
      DateOnly localDate, string ianaTz);
  ```
  - `TodayIn` resolves the zone via `TimeZoneInfo.FindSystemTimeZoneById(ianaTz)`; falls back to `TimeZoneInfo.Utc` silently when the id is unknown (catch `TimeZoneNotFoundException`). Convert `utcNow` to the zone via `TimeZoneInfo.ConvertTime(utcNow, tz)`, return `DateOnly.FromDateTime(local.DateTime)`.
  - `WeekStartIn` calls `TodayIn` then subtracts `((int)today.DayOfWeek + 6) % 7` days (so Monday is the start; `DayOfWeek.Monday == 1` → subtract 0, `Sunday == 0` → subtract 6).
  - `ToUtcRange(localDate, ianaTz)`: build the local midnight `var localStart = localDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified)`, then convert: `var startUtc = TimeZoneInfo.ConvertTimeToUtc(localStart, tz)`. End-exclusive: `localDate.AddDays(1)` analogously. **Handle the spring-forward "non-existent local time" case** by catching `ArgumentException` from `ConvertTimeToUtc` and adjusting forward by 1 hour and retrying (the 2:00 → 3:00 transition; the missing hour 02:30 doesn't exist locally, so the day still starts at 03:00 UTC-equivalent).
  - All methods are pure; no DI, no caches, no statics that mutate.

- [ ] T012 [P] Create `tests/TrackFlow.Domain.Tests/Common/LocalCalendarTests.cs` (yes, tests live in Domain.Tests for convenience even though the helper lives in Application — there is no `Application.Tests` Common folder convention to violate; if your repo has a `TrackFlow.Application.Tests/Common/` use that instead). Cover:
  - `TodayIn("UTC", new DateTimeOffset(2026, 5, 22, 23, 30, 0, TimeSpan.Zero))` → `DateOnly(2026, 5, 22)`.
  - `TodayIn("America/New_York", new DateTimeOffset(2026, 5, 23, 03, 30, 0, TimeSpan.Zero))` → `DateOnly(2026, 5, 22)` (EDT = UTC-4).
  - `TodayIn("Australia/Sydney", new DateTimeOffset(2026, 5, 22, 18, 0, 0, TimeSpan.Zero))` → `DateOnly(2026, 5, 23)`.
  - `TodayIn("Bogus/Zone", anyUtc)` falls back to UTC.
  - `WeekStartIn("UTC", DateTimeOffset.Parse("2026-05-22T12:00:00Z"))` → `DateOnly(2026, 5, 18)` (the Monday).
  - `WeekStartIn` when today is Sunday returns 6 days back.
  - `ToUtcRange(DateOnly(2026, 5, 22), "America/New_York")` → `start = 2026-05-22T04:00:00Z`, `end = 2026-05-23T04:00:00Z` (EDT, UTC-4).
  - DST spring-forward — `ToUtcRange(DateOnly(2026, 3, 8), "America/New_York")` (the 2026 US DST start) — verify start/end without throwing.
  - DST fall-back — `ToUtcRange(DateOnly(2026, 11, 1), "America/New_York")` — verify length-25-hour window without throwing.

### Infrastructure — EF Core configuration + DbContext (sequential — touches DbContext)

- [ ] T013 [P] Create `src/TrackFlow.Infrastructure/Persistence/Configurations/TimerEventConfiguration.cs` per [`data-model.md`](./data-model.md) §1.2. `internal sealed class TimerEventConfiguration : IEntityTypeConfiguration<TimerEvent>`. Body:
  - `ToTable("TimerEvents")`. PK on `Id`.
  - `Property(e => e.UserId).IsRequired()`.
  - `Property(e => e.Kind).HasConversion<byte>().IsRequired()`.
  - `Property(e => e.OccurredAt).HasColumnType("datetime2(7)").IsRequired()`.
  - `Property(e => e.ProjectId)` and `ProjectTaskId` nullable (no FK — keep loose to allow project soft-delete without cascade).
  - `Property(e => e.IsBillable).IsRequired()`.
  - `OwnsOne(e => e.HourlyRate, m => { m.Property(p => p.Amount).HasColumnName("HourlyRate").HasColumnType("decimal(18,2)"); m.Property(p => p.Currency).HasColumnName("HourlyRateCurrency").HasMaxLength(3); })` — mirror the existing Money owned-type pattern from `TimeEntryConfiguration.cs` (read that file first to mirror exact column names if they diverge).
  - `Property(e => e.Description).HasColumnType("nvarchar(2000)").IsRequired().HasDefaultValue("")`.
  - `OwnsOne(e => e.Timestamps, t => { t.Property(p => p.CreatedAt).HasColumnName("CreatedAt"); t.Property(p => p.UpdatedAt).HasColumnName("UpdatedAt"); })` — mirror existing pattern.
  - `Property(e => e.IsDeleted).IsRequired().HasDefaultValue(false)`.
  - Index `HasIndex(e => new { e.UserId, e.OccurredAt }).IsDescending(false, true).HasDatabaseName("IX_TimerEvents_UserId_OccurredAt_Desc").HasFilter("[IsDeleted] = 0").IncludeProperties(e => new { e.Kind, e.ProjectId, e.ProjectTaskId, e.IsBillable, e.Description })`.
  - Second index `HasIndex(e => new { e.UserId, e.Kind, e.OccurredAt }).HasDatabaseName("IX_TimerEvents_UserId_Kind_OccurredAt")`.

- [ ] T014 Extend `src/TrackFlow.Infrastructure/Persistence/Configurations/UserPreferencesConfiguration.cs` (read the existing file first). Add **one** property mapping after the existing properties:
  ```csharp
  builder.Property(p => p.DailyHoursGoal)
      .IsRequired()
      .HasDefaultValue(8);
  builder.ToTable(t => t.HasCheckConstraint(
      "CK_UserPreferences_DailyHoursGoal",
      "[DailyHoursGoal] BETWEEN 1 AND 24"));
  ```
  Do not modify any existing property mapping.

- [ ] T015 Edit `src/TrackFlow.Infrastructure/Persistence/ApplicationDbContext.cs`. Add one DbSet (alphabetical with the others):
  ```csharp
  public DbSet<TimerEvent> TimerEvents => Set<TimerEvent>();
  ```
  Add `using TrackFlow.Domain.TimeTracking;` if not present. The `OnModelCreating` `ApplyConfigurationsFromAssembly` call should pick up `TimerEventConfiguration` automatically; do not add a manual `Apply` line.

### Infrastructure — Migration (sequential, depends on T013/T014/T015)

- [ ] T016 Generate the migration:
  ```pwsh
  dotnet ef migrations add 20260522_AddDailyHoursGoalAndTimerEvents `
    --project src/TrackFlow.Infrastructure `
    --startup-project src/TrackFlow.API `
    --output-dir Persistence/Migrations
  ```
  Open the generated `Up()` method and verify the operations:
  - `AddColumn("DailyHoursGoal", "UserPreferences", type: "int", nullable: false, defaultValue: 8)` — verify the default literal is in place.
  - `AddCheckConstraint("CK_UserPreferences_DailyHoursGoal", "UserPreferences", "[DailyHoursGoal] BETWEEN 1 AND 24")` — verify.
  - `CreateTable("TimerEvents", ...)` with all the columns from T013.
  - `CreateIndex("IX_TimerEvents_UserId_OccurredAt_Desc", "TimerEvents", new[] { "UserId", "OccurredAt" }, descending: new[] { false, true }, filter: "[IsDeleted] = 0")` and the second index.
  Mirror everything in `Down()`. If the generated SQL is missing any of the above (EF Core occasionally drops include columns from filtered indexes), add a `migrationBuilder.Sql(@"CREATE INDEX ...")` fallback for that specific index.

- [ ] T017 Apply the migration to your dev DB:
  ```pwsh
  dotnet ef database update --project src/TrackFlow.Infrastructure --startup-project src/TrackFlow.API
  ```
  Verify with `sqlcmd -Q "SELECT TOP 1 DailyHoursGoal FROM UserPreferences"` (expected: 8 or empty rowset) and `sqlcmd -Q "SELECT name FROM sys.tables WHERE name = 'TimerEvents'"` (expected: one row). Then run `dotnet test tests/TrackFlow.Domain.Tests` — green expected.

### Infrastructure — TimerEvent repository

- [ ] T018 [P] Create `src/TrackFlow.Infrastructure/TimeTracking/Queries/TimerEventRepository.cs` implementing `ITimerEventRepository`. Constructor takes `ApplicationDbContext db`. Implementations:
  ```csharp
  public Task AppendAsync(TimerEvent ev, CancellationToken ct)
  {
      _db.TimerEvents.Add(ev);
      return Task.CompletedTask; // SaveChanges is owned by the caller's UoW
  }

  public async Task<IReadOnlyList<TimerEvent>> ListRecentAsync(
      Guid userId, DateTimeOffset sinceUtc, int top, CancellationToken ct)
  {
      return await _db.TimerEvents
          .Where(e => e.UserId == userId && !e.IsDeleted && e.OccurredAt >= sinceUtc)
          .OrderByDescending(e => e.OccurredAt)
          .Take(top)
          .ToListAsync(ct);
  }
  ```
  No DTO projection here — the entities are projected to `ActivityEventDto` in the Application layer's `ActivityFeedQuery`. (This is the one place in the codebase where the rule "always project in the repo" bends, justified because the same rows are used twice: shape conversion + cross-source sort. See [`data-model.md`](./data-model.md) §5.4.)

### Application — Extend `TimerService` to append events (sequential)

- [ ] T019 Read `src/TrackFlow.Application/TimeTracking/TimerService.cs` first. Then edit it to inject `ITimerEventRepository` via constructor:
  - Add `private readonly ITimerEventRepository _events;` field.
  - Extend the constructor parameter list to include `ITimerEventRepository events`; assign with `ArgumentNullException.ThrowIfNull(events); _events = events;`.
  - In `StartAsync(...)`, **after** the timer is added to the active-timer repo and **before** the call to `SaveChangesAsync` (or before `UnitOfWork.SaveChangesAsync`, whatever the existing code uses), call:
    ```csharp
    await _events.AppendAsync(
        TimerEvent.LogStart(
            userId, timer.ProjectId, timer.ProjectTaskId,
            timer.IsBillable, timer.HourlyRate, timer.Description, _clock),
        ct).ConfigureAwait(false);
    ```
  - In `StopAsync(...)`, after the timer is stopped and the resulting `TimeEntry` is added, **before** the save call, append:
    ```csharp
    await _events.AppendAsync(
        TimerEvent.LogStop(
            userId, activeTimer.ProjectId, activeTimer.ProjectTaskId,
            activeTimer.IsBillable, activeTimer.HourlyRate, activeTimer.Description, _clock),
        ct).ConfigureAwait(false);
    ```
  - **Do not modify** `UpdateAsync` or `GetActiveAsync` — only Start and Stop journal events.
  - **Do not** modify the public method signatures or the wire contract. Spec 002's tests must still pass.

### Application — register the new services (sequential)

- [ ] T020 Edit `src/TrackFlow.Infrastructure/Extensions/ServiceCollectionExtensions.cs`. Find the `AddInfrastructureServices` method. Add (alphabetical with existing repository registrations):
  ```csharp
  services.AddScoped<ITimerEventRepository, TimerEventRepository>();
  ```
  Required usings: `using TrackFlow.Domain.Abstractions; using TrackFlow.Infrastructure.TimeTracking.Queries;`.

### Frontend foundation — query key + invalidation map (parallel)

- [ ] T021 Edit `frontend/src/hooks/queryKeys.ts`. Add **one line** to the `qk` object (alphabetical with the others):
  ```ts
  dashboard: () => ['dashboard'] as const,
  ```
  Do not touch any existing key.

**Checkpoint Phase 2 complete**: Migration applied; `dotnet test` and `npm run test -- --run` both still green; ready for user-story work.

---

## Phase 3: User Story 1 — See What I'm Working On Right Now (P1) 🎯 MVP

**Story goal**: The dashboard's Timer Card shows the current running timer with live elapsed time, project/client names, billable badge, and earnings; idle state shows the Start CTA. Stop button in the card stops the timer and flips to idle within 1 second.

**Independent test (per spec.md US1)**: With a running timer started from Spec 002, opening `/dashboard` shows the live elapsed time incrementing every second; clicking Stop ends the session and flips the card to idle. With no running timer, the card shows the idle state.

### Application DTOs — DashboardActiveTimerDto (parallel)

- [ ] T022 [P] [US1] Create `src/TrackFlow.Application/Dashboard/DTOs/DashboardActiveTimerDto.cs` per [`data-model.md`](./data-model.md) §4.3. Exactly:
  ```csharp
  namespace TrackFlow.Application.Dashboard.DTOs;
  public sealed record DashboardActiveTimerDto(
      Guid Id,
      Guid? ProjectId,
      string? ProjectName,
      string? ClientName,
      string Description,
      DateTimeOffset StartedAt,
      long ElapsedSeconds,
      bool Billable,
      decimal HourlyRate);
  ```
  Distinct from the existing Spec 002 `ActiveTimerDto` — see [`research.md`](./research.md) R-001.

### Application interface — IActiveTimerForDashboardProjection (parallel)

- [ ] T023 [P] [US1] Create `src/TrackFlow.Application/Dashboard/IActiveTimerForDashboardProjection.cs`:
  ```csharp
  using TrackFlow.Application.Dashboard.DTOs;
  using TrackFlow.Domain.Abstractions;
  namespace TrackFlow.Application.Dashboard;
  public interface IActiveTimerForDashboardProjection
  {
      Task<DashboardActiveTimerDto?> ExecuteAsync(
          Guid userId, IClock clock, CancellationToken ct);
  }
  ```

### Infrastructure — projection (sequential, depends on T022/T023)

- [ ] T024 [US1] Create `src/TrackFlow.Infrastructure/Dashboard/Queries/ActiveTimerForDashboardProjection.cs`. Implements `IActiveTimerForDashboardProjection`. Constructor takes `ApplicationDbContext db`. Body per [`data-model.md`](./data-model.md) §5.1. Use the LINQ projection shown there literally. Key points:
  - Filter `_db.ActiveTimers.Where(t => t.UserId == userId && t.IsActive && !t.IsDeleted)` (check field names — Spec 002 may use `IsActive` flag, may use a different boolean; read `ActiveTimer.cs` to confirm).
  - For `ProjectName` use a correlated sub-projection: `t.ProjectId == null ? null : _db.Projects.Where(p => p.Id == t.ProjectId && !p.IsDeleted).Select(p => p.Name).FirstOrDefault()`.
  - For `ClientName` use a similar correlated sub-projection joined to `Clients`.
  - `ElapsedSeconds` = `(long)Math.Floor((clock.UtcNow - t.StartedAt).TotalSeconds)` — **must** be computed in the projection (server-side via the EF translation, or in C# after fetch if EF cannot translate — if EF complains, switch to projecting `StartedAt` then computing `ElapsedSeconds` in a final `.Select` after `FirstOrDefaultAsync()`).
  - `HourlyRate`: `t.HourlyRate == null ? 0m : t.HourlyRate.Amount` (the wire shape is `number`, not `number | null`).
  - Terminate with `.FirstOrDefaultAsync(ct)`. Returns `null` when no row matches — that null becomes `activeTimer: null` in the dashboard payload.

### Application service helper — ActiveTimerProjectionTests (parallel; depends on T024)

- [ ] T025 [P] [US1] Create `tests/TrackFlow.Application.Tests/Dashboard/ActiveTimerForDashboardProjectionTests.cs`. Use the existing test fixture pattern from `tests/TrackFlow.Application.Tests/TimeTracking/` (read one existing service test file to mirror the setup). The projection sits in Infrastructure so this is technically an Application-test cover; alternatively skip this and rely on the API integration test `DashboardEndpointTests` (T053) — pick **API-integration coverage** for this projection because it depends on a real DB. Mark this task **DONE with note "covered by integration test T053"**. Keep the task as a milestone but write no code.

### Frontend — typed fetcher (parallel)

- [ ] T026 [P] [US1] Create `frontend/src/api/dashboard/dashboard.ts`. Define:
  ```ts
  import type { DashboardProps } from '../../../../product-plan/sections/dashboard/types'
  import { apiClient } from '../client'

  export type DashboardPayload = Omit<DashboardProps,
    | 'onTimerStart' | 'onTimerStop' | 'onLogTime'
    | 'onCreateInvoice' | 'onViewProject' | 'onViewAllActivity'>

  export async function fetchDashboard(tz: string): Promise<DashboardPayload> {
    return apiClient.get<DashboardPayload>(`/api/v1/dashboard?tz=${encodeURIComponent(tz)}`)
  }
  ```
  Read `frontend/src/api/client.ts` to confirm the existing `apiClient.get<T>(url)` signature; mirror it. Do NOT add fetch/axios — reuse what's there.

### Frontend — useDashboard hook (parallel; depends on T021, T026)

- [ ] T027 [P] [US1] Create `frontend/src/hooks/useDashboard.ts`:
  ```ts
  import { useQuery } from '@tanstack/react-query'
  import { qk } from './queryKeys'
  import { fetchDashboard } from '../api/dashboard/dashboard'
  import { detectTimeZone } from '../lib/timezone'

  export function useDashboard() {
    return useQuery({
      queryKey: qk.dashboard(),
      queryFn: () => fetchDashboard(detectTimeZone()),
      refetchInterval: 60_000,
      refetchIntervalInBackground: false,
      refetchOnWindowFocus: true,
      staleTime: 0,
    })
  }
  ```
  Per FR-091a / [`spec.md`](./spec.md) Clarification Q5 / [`research.md`](./research.md) R-018.

### Frontend — pure elapsed helper (parallel)

- [ ] T028 [P] [US1] Create `frontend/src/lib/elapsed.ts`:
  ```ts
  export function elapsedSecondsFrom(startedAtIso: string, now: Date): number {
    const startMs = new Date(startedAtIso).getTime()
    const nowMs = now.getTime()
    return Math.max(0, Math.floor((nowMs - startMs) / 1000))
  }
  ```
  And a small unit test `frontend/src/__tests__/lib/elapsed.test.ts` covering: 0 when `now === startedAt`; 60 for exactly 1 minute later; never negative when `now < startedAt`.

### Frontend — DashboardPage shell + Timer Card wiring (sequential; depends on T027, T028)

- [ ] T029 [US1] Create `frontend/src/pages/dashboard/DashboardPage.tsx`. **Read `product-plan/sections/dashboard/types.ts` first** to confirm the exact `DashboardProps` shape. Structure:
  ```tsx
  import { useEffect, useState } from 'react'
  import { useNavigate } from 'react-router-dom'
  import { Dashboard } from '../../../../product-plan/sections/dashboard/components'
  import { useDashboard } from '../../hooks/useDashboard'
  import { useTimerMutations } from '../../hooks/useTimeTracker'
  import { DashboardErrorState } from './DashboardErrorState'
  import { elapsedSecondsFrom } from '../../lib/elapsed'

  export function DashboardPage() {
    const navigate = useNavigate()
    const dashboardQuery = useDashboard()
    const { stopMutation } = useTimerMutations()

    // 1-Hz tick for client-side elapsed seconds (R-008)
    const [now, setNow] = useState(() => new Date())
    useEffect(() => {
      const id = setInterval(() => setNow(new Date()), 1000)
      return () => clearInterval(id)
    }, [])

    if (dashboardQuery.isLoading) {
      // Render Dashboard with empty/loading data; the locked section handles its own skeletons.
      // For Phase 3 (US1) we still render the empty layout; full per-region skeletons land in US3.
      return <div className="min-h-full bg-slate-50 dark:bg-slate-950" aria-busy="true" />
    }
    if (dashboardQuery.isError) {
      return <DashboardErrorState onRetry={() => dashboardQuery.refetch()} />
    }
    const data = dashboardQuery.data!

    const liveActiveTimer = data.activeTimer
      ? { ...data.activeTimer, elapsedSeconds: elapsedSecondsFrom(data.activeTimer.startedAt, now) }
      : null

    return (
      <Dashboard
        activeTimer={liveActiveTimer}
        daySummary={data.daySummary}
        weekSummary={data.weekSummary}
        activeProjects={data.activeProjects}
        recentActivity={data.recentActivity}
        onTimerStart={() => navigate('/time-tracker')}
        onTimerStop={() => stopMutation.mutate(undefined)}
        onLogTime={() => navigate('/time-tracker')}
        onCreateInvoice={() => { /* US5 will wire toast */ }}
        onViewProject={(projectId) => navigate(`/projects?projectId=${projectId}`)}
        onViewAllActivity={() => { /* US4 will wire toast */ }}
      />
    )
  }
  ```
  **Important**: do not invent new components; only the exported `<Dashboard />` is rendered. The toast wiring for `onCreateInvoice` / `onViewAllActivity` is filled in by US4/US5 tasks; leave the stubs as comments here.

- [ ] T030 [US1] Create `frontend/src/pages/dashboard/DashboardErrorState.tsx` (the auxiliary Complexity Tracking #2 component). Minimal, locked tokens only:
  ```tsx
  import { AlertTriangle, RefreshCw } from 'lucide-react'
  interface Props { onRetry: () => void }
  export function DashboardErrorState({ onRetry }: Props) {
    return (
      <div role="alert" aria-live="assertive"
           className="min-h-full bg-slate-50 dark:bg-slate-950 flex items-center justify-center p-4">
        <div className="max-w-md text-center">
          <AlertTriangle className="w-12 h-12 mx-auto text-amber-500" aria-hidden="true" />
          <h2 className="mt-4 text-xl font-semibold text-slate-900 dark:text-slate-100">
            Couldn't load the dashboard
          </h2>
          <p className="mt-2 text-sm text-slate-600 dark:text-slate-400">
            Something went wrong fetching your latest data. Try again in a moment.
          </p>
          <button type="button" onClick={onRetry}
                  className="mt-6 inline-flex items-center gap-2 rounded-md bg-violet-600 px-4 py-2
                             text-sm font-medium text-white hover:bg-violet-500
                             focus:outline-none focus-visible:ring-2 focus-visible:ring-violet-500"
                  autoFocus>
            <RefreshCw className="w-4 h-4" aria-hidden="true" />
            Retry
          </button>
        </div>
      </div>
    )
  }
  ```
  Only allowed icons: `AlertTriangle`, `RefreshCw`. Only allowed colors: from the locked palette (`slate`, `violet`, `amber`).

- [ ] T031 [US1] Edit `frontend/src/routes/AppRouter.tsx`. Replace:
  ```tsx
  import { DashboardStub } from '../pages/sections/DashboardStub'
  ```
  with:
  ```tsx
  import { DashboardPage } from '../pages/dashboard/DashboardPage'
  ```
  and in the children array replace `{ path: 'dashboard', element: <DashboardStub /> }` with `{ path: 'dashboard', element: <DashboardPage /> }`. Do not delete `DashboardStub.tsx` yet — Phase polish task removes the file.

### Frontend US1 tests

- [ ] T032 [P] [US1] Create `frontend/src/__tests__/pages/dashboard/DashboardPage.timerCard.test.tsx`. Mock `useDashboard` (via `vi.mock('../../../hooks/useDashboard', ...)`) and `useTimerMutations`. Cover:
  - Running-timer payload renders Timer Card with `projectName` and `clientName`; "Live" indicator visible; billable badge `$95/hr` visible when `billable: true` and `hourlyRate: 95`.
  - Idle payload (`activeTimer: null`) renders "No active timer" + "Start timer" primary button.
  - Clicking the Stop button invokes `stopMutation.mutate(undefined)`.
  - Clicking "Start timer" navigates to `/time-tracker` (assert via `useNavigate` mock).
  - Loading state renders an `aria-busy="true"` placeholder.
  - Error state renders the `DashboardErrorState` (mocked Promise rejection in `useDashboard`); clicking Retry calls `refetch`.
  Use the same RTL + `QueryClientProvider` test harness pattern as `frontend/src/__tests__/pages/projects-and-clients/ProjectsAndClientsPage.test.tsx` (read it first to mirror the wrapper).

- [ ] T033 [P] [US1] Create `frontend/src/__tests__/pages/dashboard/DashboardPage.timerTick.test.tsx`. Use `vi.useFakeTimers()`. Mock `useDashboard` to return a payload with `activeTimer.startedAt` 60 s in the past. Render the page; assert `01:00:00` (or whatever the Timer Card's formatted output for `elapsedSeconds: 60` is — read the section's `TimerCard.tsx` to confirm formatting, then assert the literal). Advance fake timers by 1000 ms via `act(() => vi.advanceTimersByTime(1000))`; assert the displayed elapsed value advanced. This verifies R-008 (client-side tick decoupled from poll).

**Checkpoint US1 complete**: `/dashboard` route renders the live Timer Card with stop functionality and routes properly. All US1 tests green.

---

## Phase 4: User Story 2 — See How I'm Doing Today and This Week (P1)

**Story goal**: Today's stats tiles, weekly chart with 7 daily bars (today highlighted), billable %, and earnings. All values computed server-side from real time entries plus the in-progress running timer.

**Independent test (per spec.md US2)**: With 10 logged time entries spread across the current week, dashboard tiles match hand-computed sums; weekly chart renders 7 bars with correct billable/non-billable split.

### Application DTOs (parallel)

- [ ] T034 [P] [US2] Create `src/TrackFlow.Application/Dashboard/DTOs/DaySummaryDto.cs`:
  ```csharp
  namespace TrackFlow.Application.Dashboard.DTOs;
  public sealed record DaySummaryDto(
      DateOnly Date,
      long TotalSeconds,
      long BillableSeconds,
      long NonBillableSeconds,
      decimal EstimatedEarnings,
      int GoalPercent);
  ```

- [ ] T035 [P] [US2] Create `src/TrackFlow.Application/Dashboard/DTOs/DayBreakdownDto.cs`:
  ```csharp
  namespace TrackFlow.Application.Dashboard.DTOs;
  public sealed record DayBreakdownDto(
      DateOnly Date,
      long TotalSeconds,
      long BillableSeconds);
  ```

- [ ] T036 [P] [US2] Create `src/TrackFlow.Application/Dashboard/DTOs/WeekSummaryDto.cs`:
  ```csharp
  namespace TrackFlow.Application.Dashboard.DTOs;
  public sealed record WeekSummaryDto(
      DateOnly WeekStart,
      DateOnly WeekEnd,
      long TotalSeconds,
      long BillableSeconds,
      long NonBillableSeconds,
      decimal EstimatedEarnings,
      IReadOnlyList<DayBreakdownDto> DailyBreakdown);
  ```

### Application interfaces (parallel)

- [ ] T037 [P] [US2] Create `src/TrackFlow.Application/Dashboard/IDaySummaryQuery.cs`:
  ```csharp
  using TrackFlow.Application.Dashboard.DTOs;
  using TrackFlow.Domain.Abstractions;
  using TrackFlow.Domain.TimeTracking;
  namespace TrackFlow.Application.Dashboard;
  public interface IDaySummaryQuery
  {
      Task<DaySummaryDto> ExecuteAsync(
          Guid userId, string ianaTz, int dailyHoursGoal,
          ActiveTimer? snapshotTimer, IClock clock, CancellationToken ct);
  }
  ```

- [ ] T038 [P] [US2] Create `src/TrackFlow.Application/Dashboard/IWeekSummaryQuery.cs`:
  ```csharp
  using TrackFlow.Application.Dashboard.DTOs;
  using TrackFlow.Domain.Abstractions;
  using TrackFlow.Domain.TimeTracking;
  namespace TrackFlow.Application.Dashboard;
  public interface IWeekSummaryQuery
  {
      Task<WeekSummaryDto> ExecuteAsync(
          Guid userId, string ianaTz,
          ActiveTimer? snapshotTimer, IClock clock, CancellationToken ct);
  }
  ```

### Extend UserPreferences read projection (sequential, depends on T008)

- [ ] T039 [US2] Edit `src/TrackFlow.Application/Preferences/DTOs/UserPreferencesDto.cs` (read first). Add one required property:
  ```csharp
  public required int DailyHoursGoal { get; init; }
  ```
  Then edit `src/TrackFlow.Application/Preferences/UserPreferencesService.cs` — find the `GetAsync` method's LINQ projection (`.Select(p => new UserPreferencesDto { … })`) and add `DailyHoursGoal = p.DailyHoursGoal` in the initializer.
  Then edit `src/TrackFlow.Infrastructure/Preferences/UserPreferencesRepository.cs` if it has its own projection — add the same field there too. (If the repo returns the entity directly and projection happens only in the service, you only need the service edit.)
  Spec 003's existing tests must still pass after this — verify by running `dotnet test tests/TrackFlow.Application.Tests`.

### Infrastructure — DaySummaryQuery (sequential, depends on T034 + T037 + T011)

- [ ] T040 [US2] Create `src/TrackFlow.Infrastructure/Dashboard/Queries/DaySummaryQuery.cs` implementing `IDaySummaryQuery`. Constructor: `ApplicationDbContext db`. Body per [`data-model.md`](./data-model.md) §5.2:
  - Compute `todayLocal = LocalCalendar.TodayIn(ianaTz, clock.UtcNow)` and `(startUtc, endUtc) = LocalCalendar.ToUtcRange(todayLocal, ianaTz)`.
  - Issue the grouped aggregate SQL via `_db.TimeEntries.Where(e => e.UserId == userId && !e.IsDeleted && e.Range.Start >= startUtc && e.Range.Start < endUtc).GroupBy(e => 1).Select(g => new { TotalSeconds = g.Sum(e => e.Range.DurationSeconds), BillableSeconds = g.Sum(e => e.IsBillable ? e.Range.DurationSeconds : 0L), EstimatedEarnings = g.Sum(e => e.IsBillable && e.HourlyRate != null ? (e.Range.DurationSeconds / 3600m) * e.HourlyRate.Amount : 0m) }).FirstOrDefaultAsync(ct)`.
  - If result is null (no rows), use zeros.
  - **Apply running-timer contribution** (R-004): if `snapshotTimer != null && snapshotTimer.IsActive && snapshotTimer.StartedAt < endUtc`:
    - `var timerStart = snapshotTimer.StartedAt < startUtc ? startUtc : snapshotTimer.StartedAt;`
    - `var timerEnd = clock.UtcNow < endUtc ? clock.UtcNow : endUtc;`
    - `var inProgressSeconds = (long)Math.Max(0, (timerEnd - timerStart).TotalSeconds);`
    - Add to `TotalSeconds`; if `snapshotTimer.IsBillable`, also add to `BillableSeconds` and add `(inProgressSeconds / 3600m) * snapshotTimer.HourlyRate.Amount` to `EstimatedEarnings`.
  - Compute `goalPercent` per R-017: `var goalPercent = (int)Math.Min(100, Math.Round((double)totalSeconds / (dailyHoursGoal * 3600.0) * 100.0));` — guard against `dailyHoursGoal <= 0` (shouldn't happen due to CHECK constraint, but defensive: return 0 if so).
  - Return `new DaySummaryDto(todayLocal, totalSeconds, billableSeconds, totalSeconds - billableSeconds, estimatedEarnings, goalPercent)`.

### Infrastructure — WeekSummaryQuery (sequential, depends on T036 + T038 + T011)

- [ ] T041 [US2] Create `src/TrackFlow.Infrastructure/Dashboard/Queries/WeekSummaryQuery.cs` implementing `IWeekSummaryQuery`. Body per [`data-model.md`](./data-model.md) §5.3:
  - `var weekStart = LocalCalendar.WeekStartIn(ianaTz, clock.UtcNow);`
  - `var weekEnd = weekStart.AddDays(6);`
  - `var (weekStartUtc, _) = LocalCalendar.ToUtcRange(weekStart, ianaTz);`
  - `var (_, weekEndExclusiveUtc) = LocalCalendar.ToUtcRange(weekEnd.AddDays(1), ianaTz);` (using the next-day start as exclusive end)
  - Fetch raw rows with the smallest possible projection:
    ```csharp
    var raw = await _db.TimeEntries
        .Where(e => e.UserId == userId && !e.IsDeleted
                    && e.Range.Start >= weekStartUtc && e.Range.Start < weekEndExclusiveUtc)
        .Select(e => new {
            e.Range.Start,           // UTC instant
            e.Range.DurationSeconds,
            e.IsBillable,
            HourlyRateAmount = e.HourlyRate == null ? 0m : e.HourlyRate.Amount
        })
        .ToListAsync(ct);
    ```
  - In memory, bucket into 7 days by converting each `Start` to the local zone via `LocalCalendar.TodayIn` (use `TimeZoneInfo.ConvertTime(r.Start, tz)` then `DateOnly.FromDateTime(...)`); compute `(date - weekStart).Days` as the bucket index.
  - Apply the running-timer contribution to today's bucket (R-004), using the same arithmetic as T040 but scoped to today's UTC range.
  - Build the 7-element `dailyBreakdown` (`for i in 0..6: var date = weekStart.AddDays(i)`; if no entries for that bucket, emit zeros).
  - Sum totals across all 7 buckets.
  - Return `new WeekSummaryDto(weekStart, weekEnd, totalSeconds, billableSeconds, totalSeconds - billableSeconds, estimatedEarnings, breakdown)`.

### Application — register day/week queries (sequential)

- [ ] T042 [US2] Edit `src/TrackFlow.Infrastructure/Extensions/ServiceCollectionExtensions.cs`. Inside `AddInfrastructureServices`, append (in alphabetical order with the other dashboard registrations):
  ```csharp
  services.AddScoped<IActiveTimerForDashboardProjection, ActiveTimerForDashboardProjection>();
  services.AddScoped<IDaySummaryQuery, DaySummaryQuery>();
  services.AddScoped<IWeekSummaryQuery, WeekSummaryQuery>();
  ```
  Required usings: `using TrackFlow.Application.Dashboard; using TrackFlow.Infrastructure.Dashboard.Queries;`.

### Application — tests for day/week queries (parallel; depend on T040/T041)

- [ ] T043 [P] [US2] Create `tests/TrackFlow.Application.Tests/Dashboard/DaySummaryQueryTests.cs`. Since the query requires a real DB (LINQ-to-EF), mark this task **DONE with note "covered by integration test T053"**. Do not write a unit test that mocks DbContext.

- [ ] T044 [P] [US2] Create `tests/TrackFlow.Application.Tests/Dashboard/WeekSummaryQueryTests.cs`. Same approach: mark **DONE with note "covered by integration test T053"**. The in-memory bucket math is integration-tested via the DB-backed test.

**Checkpoint US2 complete**: Backend day/week queries compiled and registered. UI changes for US2 are passive — the existing `<Dashboard />` composite already receives `daySummary` and `weekSummary` props and renders them. No new frontend tasks for US2.

---

## Phase 5: User Story 3 — See Which Projects Need My Attention (P1)

**Story goal**: Active Projects grid populated with the user's active-status projects, sorted by health severity, each card showing burn bar, hourly rate, deadline chip, team avatars. Clicking a card navigates to `/projects`.

**Independent test (per spec.md US3)**: With 4 projects in mixed states (one at 20% burn, one at 71%, one at 98%, one overdue), dashboard shows all four cards in the correct severity order with correct colors and chip text. Clicking the 98%-burn card calls `onViewProject` with that id.

### Application DTOs (parallel)

- [ ] T045 [P] [US3] Create `src/TrackFlow.Application/Dashboard/DTOs/DashboardBudgetDto.cs`:
  ```csharp
  namespace TrackFlow.Application.Dashboard.DTOs;
  public sealed record DashboardBudgetDto(string Type, decimal Amount);
  ```
  See [`research.md`](./research.md) R-002 — distinct from Spec 003's BudgetDto.

- [ ] T046 [P] [US3] Create `src/TrackFlow.Application/Dashboard/DTOs/ProjectHealthDto.cs`:
  ```csharp
  namespace TrackFlow.Application.Dashboard.DTOs;
  public sealed record ProjectHealthDto(
      decimal BurnPercent,
      bool IsOverBudget,
      int DaysUntilDeadline);
  ```

- [ ] T047 [P] [US3] Create `src/TrackFlow.Application/Dashboard/DTOs/ActiveProjectDto.cs`:
  ```csharp
  namespace TrackFlow.Application.Dashboard.DTOs;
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
  ```

### Application interface (parallel)

- [ ] T048 [P] [US3] Create `src/TrackFlow.Application/Dashboard/IActiveProjectsQuery.cs`:
  ```csharp
  using TrackFlow.Application.Dashboard.DTOs;
  using TrackFlow.Domain.Abstractions;
  namespace TrackFlow.Application.Dashboard;
  public interface IActiveProjectsQuery
  {
      Task<IReadOnlyList<ActiveProjectDto>> ExecuteAsync(
          Guid userId, string ianaTz, IClock clock, CancellationToken ct);
  }
  ```

### Infrastructure — ActiveProjectsQuery (sequential, depends on T045/T046/T047/T048)

- [ ] T049 [US3] Create `src/TrackFlow.Infrastructure/Dashboard/Queries/ActiveProjectsQuery.cs` implementing `IActiveProjectsQuery`. Read [`data-model.md`](./data-model.md) §5.5 carefully. Body:
  - Compute `todayLocal = LocalCalendar.TodayIn(ianaTz, clock.UtcNow)`.
  - **Two-step projection** (because the aggregated sums need a join + GROUP BY that EF would struggle to inline cleanly):
    - **Step 1** — fetch the active projects with their basic fields and a precomputed `LoggedHours`, `LoggedAmount`, `BillableHours` via a single LINQ projection that uses correlated subqueries:
      ```csharp
      var rows = await _db.Projects
          .Where(p => p.UserId == userId && !p.IsDeleted
                      && p.Status == ProjectStatus.Active)
          .Select(p => new {
              p.Id, p.Name,
              ClientName = _db.Clients.Where(c => c.Id == p.ClientId && !c.IsDeleted).Select(c => c.Name).FirstOrDefault() ?? "",
              BudgetType = p.Budget.Type,
              BudgetAmount = p.Budget.Amount,
              HourlyRate = p.HourlyRate == null ? 0m : p.HourlyRate.Amount,
              LoggedSeconds = _db.TimeEntries.Where(e => e.ProjectId == p.Id && !e.IsDeleted).Sum(e => (long?)e.Range.DurationSeconds) ?? 0L,
              BillableSeconds = _db.TimeEntries.Where(e => e.ProjectId == p.Id && !e.IsDeleted && e.IsBillable).Sum(e => (long?)e.Range.DurationSeconds) ?? 0L,
              LoggedAmount = _db.TimeEntries.Where(e => e.ProjectId == p.Id && !e.IsDeleted && e.IsBillable && e.HourlyRate != null).Sum(e => (decimal?)((e.Range.DurationSeconds / 3600m) * e.HourlyRate.Amount)) ?? 0m,
              p.Deadline,
              TeamMembersJson = p.TeamMembersJson, // or `p.TeamMembers` if it's exposed as a list; read Project.cs/ProjectConfiguration.cs to confirm
              p.ColorAccent
          })
          .ToListAsync(ct);
      ```
      (Read `src/TrackFlow.Domain/Projects/Project.cs` and `src/TrackFlow.Infrastructure/Persistence/Configurations/ProjectConfiguration.cs` to determine the exact way `TeamMembers` is materialized — Spec 003 stored them as a JSON column; the field on the entity is `IReadOnlyList<string> TeamMembers`. Project the deserialized list into the anonymous type via `TeamMembers = p.TeamMembers` if EF can translate, otherwise project `TeamMembersJson` and deserialize in C# at the next step.)
    - **Step 2** — in C# (after `ToListAsync`), compute `LoggedHours = LoggedSeconds / 3600m`, `BillableHours = BillableSeconds / 3600m`, then the health:
      ```csharp
      decimal burnPercent;
      if (r.BudgetType == BudgetType.Money)
          burnPercent = r.BudgetAmount == 0 ? 0m : (r.LoggedAmount / r.BudgetAmount) * 100m;
      else // Time
          burnPercent = r.BudgetAmount == 0 ? 0m : (loggedHours / r.BudgetAmount) * 100m;
      bool isOverBudget = burnPercent >= 100m;
      int daysUntil = r.Deadline.DayNumber - todayLocal.DayNumber;
      ```
    - Compose the final `ActiveProjectDto`. Status string is `"active"` (FR-044).
  - **Sort in memory** per FR-040:
    ```csharp
    return dtos
        .OrderByDescending(d => d.Health.IsOverBudget && d.Health.DaysUntilDeadline < 0)  // both
        .ThenByDescending(d => d.Health.IsOverBudget)                                      // over-budget
        .ThenByDescending(d => d.Health.DaysUntilDeadline < 0)                             // overdue
        .ThenByDescending(d => d.Health.BurnPercent)                                       // burn desc
        .ThenBy(d => d.Health.DaysUntilDeadline)                                           // days asc
        .ToList();
    ```
  - Materialization-then-projection is allowed because the second step is **arithmetic**, not entity-to-DTO mapping (Constitution IV permits computation after fetch; it forbids the mapping itself happening outside the projection).

### Application — register active-projects query

- [ ] T050 [US3] Edit `src/TrackFlow.Infrastructure/Extensions/ServiceCollectionExtensions.cs`. Add:
  ```csharp
  services.AddScoped<IActiveProjectsQuery, ActiveProjectsQuery>();
  ```

**Checkpoint US3 complete**: Backend active-projects query compiled and registered. UI changes for US3 are passive — the existing `<Dashboard />` composite already renders `activeProjects` and handles `onViewProject`.

---

## Phase 6: User Story 4 — Catch Up on Recent Activity (P2)

**Story goal**: Activity Feed showing recent events with typed icons, "View all" surfaces a deferred-to-Spec-005 toast.

**Independent test (per spec.md US4)**: With 5 manual time entries today and one project at 98% burn, dashboard shows 5 time-entry rows + 1 project-status warning row with correct icons and timestamps. Clicking "View all" fires the callback and surfaces the toast.

### Application DTO (parallel)

- [ ] T051 [P] [US4] Create `src/TrackFlow.Application/Dashboard/DTOs/ActivityEventDto.cs`:
  ```csharp
  namespace TrackFlow.Application.Dashboard.DTOs;
  public sealed record ActivityEventDto(
      string Id,
      string Type,                     // "timer-start" | "timer-stop" | "time-entry" | "project-status"
      DateTimeOffset Timestamp,
      string Title,
      string Description,
      string? ProjectName,
      string? ClientName,
      long? DurationSeconds,
      bool? Billable,
      string? Severity);               // "info" | "warning" | "success"
  ```

### Application interface (parallel)

- [ ] T052 [P] [US4] Create `src/TrackFlow.Application/Dashboard/IActivityFeedQuery.cs`:
  ```csharp
  using TrackFlow.Application.Dashboard.DTOs;
  using TrackFlow.Domain.Abstractions;
  namespace TrackFlow.Application.Dashboard;
  public interface IActivityFeedQuery
  {
      Task<IReadOnlyList<ActivityEventDto>> ExecuteAsync(
          Guid userId, string ianaTz, IClock clock, CancellationToken ct);
  }
  ```

### Infrastructure — ActivityFeedQuery (sequential, depends on T010/T018/T051/T052)

- [ ] T053 [US4] Create `src/TrackFlow.Infrastructure/Dashboard/Queries/ActivityFeedQuery.cs` implementing `IActivityFeedQuery`. Read [`data-model.md`](./data-model.md) §5.4 first. Constructor takes `ApplicationDbContext db` and `ITimerEventRepository timerEvents`. Body:
  - `var lookbackUtc = clock.UtcNow.AddDays(-30);`
  - **Source 1 — TimerEvents** (per [`research.md`](./research.md) R-007):
    ```csharp
    var timerEntities = await _timerEvents.ListRecentAsync(userId, lookbackUtc, top: 20, ct);
    var timerDtos = new List<ActivityEventDto>();
    foreach (var e in timerEntities) {
        var (projectName, clientName) = await ResolveNames(e.ProjectId, ct); // helper: tiny correlated query, or fold into the main read below
        timerDtos.Add(new ActivityEventDto(
            $"tev-{e.Id}",
            e.Kind.ToWire(),
            e.OccurredAt,
            e.Kind == TimerEventKind.Start ? "Timer started" : "Timer stopped",
            e.Description,
            projectName, clientName,
            null, // durationSeconds not applicable on start/stop events here
            e.Kind == TimerEventKind.Start ? e.IsBillable : null,
            null));
    }
    ```
    To avoid N+1, **either** add a `ResolveNames` helper that batches the project lookups, **or** fetch all distinct ProjectIds from `timerEntities` in one query and zip in memory. The latter is preferred:
    ```csharp
    var projectIds = timerEntities.Where(e => e.ProjectId != null).Select(e => e.ProjectId!.Value).Distinct().ToList();
    var nameLookup = await _db.Projects
        .Where(p => projectIds.Contains(p.Id) && !p.IsDeleted)
        .Select(p => new { p.Id, p.Name, ClientName = _db.Clients.Where(c => c.Id == p.ClientId && !c.IsDeleted).Select(c => c.Name).FirstOrDefault() })
        .ToDictionaryAsync(x => x.Id, ct);
    // ... look up in the loop
    ```
  - **Source 2 — TimeEntries**:
    ```csharp
    var entryDtos = await _db.TimeEntries
        .Where(e => e.UserId == userId && !e.IsDeleted && e.Range.End >= lookbackUtc)
        .OrderByDescending(e => e.Range.End)
        .Take(20)
        .Select(e => new ActivityEventDto(
            "te-" + e.Id.ToString(),
            "time-entry",
            e.Range.End,
            "Time logged",
            e.Description,
            e.ProjectId == null ? null : _db.Projects.Where(p => p.Id == e.ProjectId && !p.IsDeleted).Select(p => p.Name).FirstOrDefault(),
            e.ProjectId == null ? null : _db.Projects.Where(p => p.Id == e.ProjectId && !p.IsDeleted).Join(_db.Clients.Where(c => !c.IsDeleted), p => p.ClientId, c => c.Id, (p, c) => c.Name).FirstOrDefault(),
            (long?)e.Range.DurationSeconds,
            e.IsBillable,
            null))
        .ToListAsync(ct);
    ```
  - **Source 3 — Synthetic project-status events** (Q2 / Q7 / FR-052):
    - Fetch the user's `Active` and `OnHold` projects with the same aggregated columns the active-projects query needs (`LoggedAmount`, `LoggedHours`, `Deadline`, `Budget`).
    - For each project, compute `burnPercent`, `isOverBudget`, `daysUntil` (mirror the math from T049).
    - Emit 0–2 events per project per the FR-052 rules. `timestamp = clock.UtcNow` for every synthetic event (Q7). `id = $"ps-{p.Id}-budget"` / `"ps-{p.Id}-deadline"`. Severity always `"warning"` in Phase 1.
  - **Merge** all three lists, sort descending by `Timestamp`, then by `EventTypePriority(type)` (a private static int helper: `project-status = 0`, `timer-start = 1`, `timer-stop = 2`, `time-entry = 3`), then by `Id` ascending. Take 20. Return.

- [ ] T054 [US4] Edit `src/TrackFlow.Infrastructure/Extensions/ServiceCollectionExtensions.cs`. Add:
  ```csharp
  services.AddScoped<IActivityFeedQuery, ActivityFeedQuery>();
  ```

### Frontend — wire deferred-action toasts (sequential, depends on T029)

- [ ] T055 [US4] Edit `frontend/src/pages/dashboard/DashboardPage.tsx`. The toast surface for "Ships in Spec 005" — find any existing toast/notification helper in the codebase first: `grep -r "toast" frontend/src` or look in `frontend/src/shell/` for a notification provider. **If one exists**, import it and call `toast({ description: 'Full activity log ships in Spec 005' })` (adjust to the actual API) inside `onViewAllActivity`. **If no toast system exists**, use the browser-native fallback: `alert('Full activity log ships in Spec 005')` AND add a TODO comment `// TODO: replace with proper toast component when shell provides one`. Spec 005 will install a real toast. Same treatment for `onCreateInvoice` with text `'Invoicing ships in Spec 005'`.

**Checkpoint US4 complete**: Activity feed query implemented and the deferred-action toasts wired. UI for the feed itself is passive (the section renders `recentActivity[]`).

---

## Phase 7: User Story 5 — Quick Actions Bar (P2)

**Story goal**: Four quick-action buttons visible, keyboard reachable, firing the correct callbacks. "Timer running…" routes to `/time-tracker` without starting a second timer.

**Independent test (per spec.md US5)**: With no running timer, all four buttons visible. Click Start timer → routes. Click Log time → routes. Click Create invoice → toast. Click View projects → routes.

### Frontend — finalize all six callback wirings

- [ ] T056 [US5] Edit `frontend/src/pages/dashboard/DashboardPage.tsx`. Verify the six callback props are wired EXACTLY as follows (per spec FR-070 → FR-075 and Q4):
  - `onTimerStart={() => navigate('/time-tracker')}` — **always** routes (not call `startMutation`); when a timer is already running this still routes, satisfying FR-071 / Q4.
  - `onTimerStop={() => stopMutation.mutate(undefined)}` — stops in place (FR-012).
  - `onLogTime={() => navigate('/time-tracker')}` — FR-072.
  - `onCreateInvoice={() => showToast('Invoicing ships in Spec 005')}` — FR-073.
  - `onViewProject={(projectId) => navigate(\`/projects?projectId=${projectId}\`)}` — FR-074 / US3 AS#9.
  - `onViewAllActivity={() => showToast('Full activity log ships in Spec 005')}` — FR-075.
  Define a small `showToast` helper at the top of the file (based on what T055 set up).

### Frontend US5 test

- [ ] T057 [P] [US5] Create `frontend/src/__tests__/pages/dashboard/DashboardPage.quickActions.test.tsx`. Mock `useDashboard` with the idle payload. Render. For each of the four buttons in the quick-actions row (read `product-plan/sections/dashboard/components/Dashboard.tsx` to learn the exact accessible names):
  - Assert the button is in the document.
  - Click the button; assert the expected side effect (mocked `useNavigate.mock.calls` for routes; mocked `alert`/`toast` calls for the deferred actions).
  - Specifically test the "Timer running…" variant: re-render with `activeTimer != null`; assert the Start button label changed and clicking still calls `navigate('/time-tracker')` (NOT `startMutation`).

**Checkpoint US5 complete**: All six callback props wired and tested. The dashboard is feature-complete.

---

## Phase 8: API surface & cross-cutting (depends on US1–US5 backend)

This phase wires the orchestrator + controller + integration tests + final polish. It comes AFTER user-story phases because every projection helper must exist before `DashboardService` can compose them.

### Application — DashboardDto (parallel)

- [ ] T058 [P] Create `src/TrackFlow.Application/Dashboard/DTOs/DashboardDto.cs`:
  ```csharp
  namespace TrackFlow.Application.Dashboard.DTOs;
  public sealed record DashboardDto(
      DashboardActiveTimerDto? ActiveTimer,
      DaySummaryDto DaySummary,
      WeekSummaryDto WeekSummary,
      IReadOnlyList<ActiveProjectDto> ActiveProjects,
      IReadOnlyList<ActivityEventDto> RecentActivity);
  ```

### Application — IDashboardService (parallel)

- [ ] T059 [P] Create `src/TrackFlow.Application/Dashboard/IDashboardService.cs`:
  ```csharp
  using TrackFlow.Application.Dashboard.DTOs;
  namespace TrackFlow.Application.Dashboard;
  public interface IDashboardService
  {
      Task<DashboardDto> GetAsync(Guid userId, string? requestedTz, CancellationToken ct);
  }
  ```

### Application — DashboardService (sequential, depends on every helper interface)

- [ ] T060 Create `src/TrackFlow.Application/Dashboard/DashboardService.cs`. Body per [`data-model.md`](./data-model.md) §4.2. Inject via constructor (in this order): `IActiveTimerRepository activeTimers, IUserPreferencesService prefs, IActiveTimerForDashboardProjection activeTimerProj, IDaySummaryQuery daySummary, IWeekSummaryQuery weekSummary, IActiveProjectsQuery activeProjects, IActivityFeedQuery activityFeed, IClock clock`. Use `ArgumentNullException.ThrowIfNull` for each. Body:
  ```csharp
  public async Task<DashboardDto> GetAsync(Guid userId, string? requestedTz, CancellationToken ct)
  {
      var prefs = await _prefs.GetAsync(userId, ct).ConfigureAwait(false); // auto-creates if missing
      var ianaTz = ResolveTimeZone(requestedTz, prefs);
      var snapshotTimer = await _activeTimers.GetByUserIdAsync(userId, ct).ConfigureAwait(false);

      var activeTimerDto = await _activeTimerProj.ExecuteAsync(userId, _clock, ct).ConfigureAwait(false);
      var daySummary = await _daySummary.ExecuteAsync(userId, ianaTz, prefs.DailyHoursGoal, snapshotTimer, _clock, ct).ConfigureAwait(false);
      var weekSummary = await _weekSummary.ExecuteAsync(userId, ianaTz, snapshotTimer, _clock, ct).ConfigureAwait(false);
      var activeProjects = await _activeProjects.ExecuteAsync(userId, ianaTz, _clock, ct).ConfigureAwait(false);
      var activity = await _activityFeed.ExecuteAsync(userId, ianaTz, _clock, ct).ConfigureAwait(false);

      return new DashboardDto(activeTimerDto, daySummary, weekSummary, activeProjects, activity);
  }

  private static string ResolveTimeZone(string? requested, UserPreferencesDto prefs)
  {
      // R-016 chain: requested → prefs.TimeZone → "UTC"
      if (!string.IsNullOrWhiteSpace(requested) && IsValidTz(requested)) return requested!;
      if (!string.IsNullOrWhiteSpace(prefs.TimeZone) && IsValidTz(prefs.TimeZone)) return prefs.TimeZone!;
      return "UTC";
  }

  private static bool IsValidTz(string s)
  {
      try { _ = TimeZoneInfo.FindSystemTimeZoneById(s); return true; }
      catch (TimeZoneNotFoundException) { return false; }
      catch (InvalidTimeZoneException) { return false; }
  }
  ```
  - **Important**: read `UserPreferencesDto` to confirm whether it has a `TimeZone` field already (Spec 003 may have added one). If it does not, use only the `requested → "UTC"` chain and add a TODO comment. (Per spec context the field exists.)
  - Read `IActiveTimerRepository` to confirm the lookup method name; adjust the call.

- [ ] T061 Edit `src/TrackFlow.Application/Extensions/ServiceCollectionExtensions.cs`. Inside `AddApplicationServices`, register:
  ```csharp
  services.AddScoped<IDashboardService, DashboardService>();
  ```

### Application tests — DashboardService (sequential, depends on T060)

- [ ] T062 [P] Create `tests/TrackFlow.Application.Tests/Dashboard/DashboardServiceTests.cs`. Mock every constructor dependency. Cover:
  - Empty workspace: all helpers return zero/null/empty payloads; `GetAsync` returns a `DashboardDto` with `activeTimer == null`, `daySummary.totalSeconds == 0`, `weekSummary.dailyBreakdown.Count == 7`, `activeProjects.Count == 0`, `recentActivity.Count == 0`.
  - Tz resolution: `GetAsync(userId, requestedTz: "America/New_York")` calls helpers with `"America/New_York"`. `GetAsync(userId, null)` falls back to `prefs.TimeZone` when set. With both null/invalid, falls back to `"UTC"`.
  - Snapshot timer is passed identically to `DaySummary` and `WeekSummary`.
  - Helper exceptions propagate (don't swallow).
  - `prefs.DailyHoursGoal` is passed to `DaySummary`.

### API — DashboardController (sequential, depends on T060/T061)

- [ ] T063 Create `src/TrackFlow.API/Controllers/DashboardController.cs`. Mirror the existing `UserPreferencesController.cs` pattern (read it first). Body:
  ```csharp
  using System.Security.Claims;
  using Microsoft.AspNetCore.Authorization;
  using Microsoft.AspNetCore.Mvc;
  using TrackFlow.Application.Dashboard;

  namespace TrackFlow.API.Controllers;

  [ApiController]
  [Route("api/v1/dashboard")]
  [Authorize]
  public sealed class DashboardController : ControllerBase
  {
      private readonly IDashboardService _service;
      public DashboardController(IDashboardService service)
      {
          ArgumentNullException.ThrowIfNull(service);
          _service = service;
      }

      [HttpGet]
      public async Task<IActionResult> Get([FromQuery] string? tz, CancellationToken ct)
      {
          if (!TryGetUserId(out var userId)) return Unauthorized();
          var dto = await _service.GetAsync(userId, tz, ct).ConfigureAwait(false);
          return Ok(dto);
      }

      private bool TryGetUserId(out Guid userId)
      {
          var sub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("sub")?.Value;
          return Guid.TryParse(sub, out userId);
      }
  }
  ```

### API integration tests (sequential, depends on T063)

- [ ] T064 Create `tests/TrackFlow.API.Tests/Dashboard/DashboardEndpointTests.cs`. Mirror an existing API integration test fixture (e.g., `tests/TrackFlow.API.Tests/ProjectsAndClients/ClientsEndpointsTests.cs`) — same `WebApplicationFactory` + real SQL Server pattern. Test cases:
  - **Empty workspace (SC-007)**: fresh user, no clients/projects/entries. GET returns 200 with `activeTimer: null`, all zero tiles, 7 zero `dailyBreakdown`, `activeProjects: []`, `recentActivity: []`.
  - **Happy path**: seed 1 client, 1 active project ($8000 budget, $120/hr, deadline +30d), 3 time entries (2 billable, 1 not). GET returns the populated payload. Hand-verify the daySummary numbers.
  - **30-day cutoff**: seed 5 time entries (3 today, 2 from 35 days ago). Activity feed contains the 3 recent entries, NOT the 2 old ones. (The old entries still affect aggregates that span the timeframe; the lookback is feed-specific.)
  - **Running-timer contributes to today (FR-021)**: insert an `ActiveTimer` started 30 minutes ago, no `TimeEntry` yet. GET returns `daySummary.totalSeconds >= 1800` and `weekSummary.dailyBreakdown[today].totalSeconds >= 1800`.
  - **tz parameter**: same dataset, two requests with `tz=UTC` vs `tz=America/New_York` produce different `daySummary.date` values when UTC and local are on opposite sides of midnight.
  - **FR-040 sort**: seed 3 active projects with (a) 95% burn no overdue, (b) 50% burn overdue, (c) 105% burn overdue. Verify `activeProjects[0]` is (c), `[1]` is (a), `[2]` is (b) per the severity order.
  - **Synthetic project-status event (FR-052)**: seed a project at 95% burn. Verify `recentActivity` contains a `type: "project-status"`, `severity: "warning"`, `title: "Budget threshold reached"` event with `timestamp` close to `now` (within 1 second of request).
  - **Overdue project synthetic event**: seed a project with `deadline = today - 3 days`. Verify event with title `"Project overdue"`.

- [ ] T065 Create `tests/TrackFlow.API.Tests/Dashboard/DashboardAuthScopeTests.cs`. Seed two users A and B, each with their own projects/entries. Authenticated as A, GET returns A's data; assert no field references B's project ids or names. Authenticated as B, GET returns B's data. Unauthenticated GET returns 401.

- [ ] T066 Create `tests/TrackFlow.API.Tests/Dashboard/DashboardContractShapeTests.cs`. This is the Constitution V gate. **Read** `product-plan/sections/dashboard/types.ts`. The test deserializes a real GET response into an anonymous-typed `JsonDocument` and asserts every required property exists with the correct JSON type. Mirror the pattern used by `tests/TrackFlow.API.Tests/ProjectsAndClients/ContractShapeTests.cs` (read that first). At minimum, validate:
  - Top-level: `activeTimer` (object or null), `daySummary` (object), `weekSummary` (object), `activeProjects` (array), `recentActivity` (array).
  - `daySummary` keys: `date`, `totalSeconds`, `billableSeconds`, `nonBillableSeconds`, `estimatedEarnings`, `goalPercent`.
  - `weekSummary.dailyBreakdown` is an array of exactly 7 items, each with `date`, `totalSeconds`, `billableSeconds`.
  - `activeProjects[*]`: every required field including nested `budget.type`/`budget.amount`, `health.burnPercent`/`health.isOverBudget`/`health.daysUntilDeadline`.
  - `recentActivity[*]`: required fields + the optional fields present only on the relevant `type`.
  - No EXTRA top-level fields beyond the five regions.
  Failing this test means a DTO drifted from `types.ts` and Constitution V is broken.

- [ ] T067 Create `tests/TrackFlow.API.Tests/Dashboard/TimerEventsJournalTests.cs`. Seed user. Call `POST /api/v1/timer/start` with a project/task; assert exactly one `TimerEvent` row exists for the user with `Kind = Start`, same `OccurredAt` as the timer's `StartedAt`, matching `ProjectId`/`ProjectTaskId`. Call `POST /api/v1/timer/stop`; assert a second `TimerEvent` row with `Kind = Stop` exists. Both rows must be inside the same transaction as the timer / time-entry inserts (verify by querying mid-flight isn't possible — instead, verify the final row count and that an orphan Stop (no prior Start) does not append a Stop event when the underlying Stop endpoint returns 404).

- [ ] T068 Create `tests/TrackFlow.API.Tests/Dashboard/DailyHoursGoalMigrationTests.cs`. The test fixture's DB is migrated by the existing harness. Assert: (a) every newly-created `UserPreferences` row has `DailyHoursGoal == 8`; (b) attempting `UPDATE UserPreferences SET DailyHoursGoal = 25 WHERE UserId = @id` via raw SQL throws (CHECK constraint violation); (c) `DailyHoursGoal = 0` likewise fails.

### Frontend — extend TanStack invalidation map (parallel; depends on T021)

- [ ] T069 [P] Edit `frontend/src/hooks/useTimerMutations.ts` (find it — if it lives inside `useTimeTracker.ts` per the existing file, edit that). For each of `startMutation`, `stopMutation`, `updateMutation`, find the `onSuccess` handler and add one line (alphabetical with existing invalidations):
  ```ts
  queryClient.invalidateQueries({ queryKey: qk.dashboard() })
  ```
  Required import: `import { qk } from './queryKeys'` if not already present.

- [ ] T070 [P] Edit `frontend/src/hooks/useTimeTracker.ts` (the file housing `useTimeEntryMutations`) — same treatment for `createMutation`, `updateMutation`, `deleteMutation`. Reuse the same `qk.dashboard()` invalidation.

- [ ] T071 [P] Edit `frontend/src/hooks/useProjectMutations.ts` — same for `createMutation`, `patchMutation`, `setStatusMutation`, `recolorMutation` (or whatever the four mutations are actually named in the file; read it first).

- [ ] T072 [P] Edit `frontend/src/hooks/useTaskMutations.ts` — same for `createMutation`, `patchMutation`, `setStatusMutation`, `assignMutation`.

### Frontend invalidation test (depends on T069–T072)

- [ ] T073 Create `frontend/src/__tests__/hooks/dashboardInvalidation.test.ts`. Set up a real `QueryClient`. Pre-warm `qk.dashboard()` with a sentinel cached value. Trigger each mutation hook's `onSuccess` (you can call it directly: `await mutation.mutateAsync(...)` with the API call mocked to return a stubbed payload). After each, assert `queryClient.getQueryState(qk.dashboard())?.isInvalidated === true`. Repeat for all 14 mutations from [`research.md`](./research.md) R-019.

### Frontend useDashboard polling test (parallel)

- [ ] T074 [P] Create `frontend/src/__tests__/hooks/useDashboard.test.ts`. Use `vi.useFakeTimers()`. Render the hook inside a `QueryClientProvider`. Mock `fetchDashboard` to return a sentinel payload. Assertions:
  - One fetch on mount.
  - After `vi.advanceTimersByTime(60_000)`, a second fetch fires.
  - After `vi.advanceTimersByTime(60_000)` again, a third fires.
  - Simulate `document.visibilityState = 'hidden'` + `dispatch new Event('visibilitychange')`; advance another 60 s; assert NO additional fetch (FR-091a / R-018).
  - Simulate `document.visibilityState = 'visible'` + dispatch event; assert an immediate fetch fires (refetchOnWindowFocus).
  Mock `document.visibilityState` via `Object.defineProperty(document, 'visibilityState', { configurable: true, get: () => 'hidden' })`.

---

## Phase 9: Polish & Cross-Cutting Concerns

- [ ] T075 [P] Run the full a11y gate. Create `frontend/src/__tests__/a11y/dashboardScreens.axe.test.tsx`. Mirror the pattern in `frontend/src/__tests__/a11y/projectsAndClientsScreens.axe.test.tsx` (read it first). Render `<DashboardPage />` inside the test harness with a populated mock payload. Use `vitest-axe` to assert zero serious/critical violations at the 1280px viewport AND at 360px (resize via `window.innerWidth = 360; window.dispatchEvent(new Event('resize'))` or use the same viewport-mocking helper Spec 003 uses). Both viewports run as two `it` blocks per [`spec.md`](./spec.md) SC-005.

- [ ] T076 Delete `frontend/src/pages/sections/DashboardStub.tsx` — the stub is no longer referenced by `AppRouter.tsx` after T031. Confirm by `grep -r "DashboardStub" frontend/src` — expect zero matches before deleting.

- [ ] T077 Run `dotnet test TrackFlow.sln` — all green expected. Run `cd frontend && npm run test -- --run` — all green expected. Run `npm run build` — typecheck + bundle clean expected.

- [ ] T078 Walk through every step of [`quickstart.md`](./quickstart.md). Each step must produce the expected result without console errors. If any step fails, fix and re-run.

- [ ] T079 Append one line to `CHANGELOG.md` at repo root (read the file first to mirror existing format):
  ```
  - Spec 004 — Dashboard: live timer card, daily/weekly stats, weekly chart, active-projects health grid, activity feed, quick actions (post-login landing). 60 s focused polling; 30-day activity-feed lookback; synthetic project-status events at request time. Adds `UserPreferences.DailyHoursGoal` (default 8) and the append-only `TimerEvents` journal.
  ```

- [ ] T080 Update `ROADMAP.md` (read first). Find the `### Spec 004 — Dashboard` section and change `**Status:** ☐ Not Started` to `**Status:** ✅ Complete`.

---

## Dependencies & Execution Order

### Phase dependencies

- **Phase 1 (Setup)**: No deps; start immediately.
- **Phase 2 (Foundational)**: Depends on Phase 1. **BLOCKS** all user-story phases. Within Phase 2, T004–T012 can largely parallelize; T013–T015 form a sequence; T016 depends on T013/T014/T015; T017 depends on T016; T018–T020 depend on T010.
- **Phase 3 (US1)**: Depends on Phase 2.
- **Phase 4 (US2)**: Depends on Phase 2.
- **Phase 5 (US3)**: Depends on Phase 2.
- **Phase 6 (US4)**: Depends on Phase 2 + T018 (TimerEventRepository).
- **Phase 7 (US5)**: Depends on T029 (DashboardPage exists) and T055 (toast helper).
- **Phase 8 (API surface)**: Depends on US1–US4 backend complete (every projection helper must exist before `DashboardService` composes them).
- **Phase 9 (Polish)**: Depends on every prior phase.

### User-story independence

US1 / US2 / US3 / US4 / US5 each touch independent parts of the dashboard. **You can ship after any individual US phase + Phase 8** by stubbing the other regions with empty arrays / null values; the section's exported components handle empty payloads gracefully.

### Within each user story

- DTOs before interfaces.
- Interfaces before implementations.
- Implementations before DI registration.
- DI registration before tests that touch the live container.

### Parallel opportunities

- T004 ∥ T005 ∥ T011 ∥ T013 ∥ T014 (all touch different files).
- T006 ∥ T007 (different test files; both depend on T005).
- T009 ∥ T010 ∥ T011 (different files; T009 depends on T008, T010 depends on T005, T011 is standalone).
- T022 ∥ T023 ∥ T026 ∥ T027 ∥ T028 (frontend / backend pieces of US1 are file-disjoint).
- T034 ∥ T035 ∥ T036 ∥ T037 ∥ T038 (US2 DTOs and interfaces, file-disjoint).
- T045 ∥ T046 ∥ T047 ∥ T048 (US3 DTOs and interface).
- T051 ∥ T052 (US4 DTO and interface).
- T058 ∥ T059 (DashboardDto + IDashboardService).
- T069 ∥ T070 ∥ T071 ∥ T072 (four different hook files).
- T064 ∥ T065 ∥ T066 ∥ T067 ∥ T068 (different test files; each independent).

### Parallel example — Foundational phase

```bash
# Launch in parallel after T002 verification is done:
Task T004: TimerEventKind enum + extensions
Task T005: TimerEvent entity
Task T011: LocalCalendar pure helper
Task T013: TimerEventConfiguration
# After T004/T005 complete:
Task T006: TimerEventKindTests
Task T007: TimerEventTests
Task T009: UserPreferencesGoalTests (after T008)
Task T010: ITimerEventRepository (after T005)
Task T012: LocalCalendarTests (after T011)
```

---

## Implementation Strategy

### MVP First (US1 only — minimum demo)

1. Phase 1 + Phase 2 (foundational).
2. Phase 3 (US1) — live Timer Card.
3. Phase 8 with US2/US3/US4 helpers stubbed to return empty payloads.
4. **STOP and validate**: GET `/api/v1/dashboard` returns a payload, the Timer Card ticks live, Stop works.

### Incremental delivery (recommended)

1. Phase 1 + Phase 2.
2. US1 (Timer Card) + Phase 8 with the rest stubbed → demo "live timer panel".
3. US2 (day/week stats) → demo "today's stats".
4. US3 (active projects) → demo "project health grid".
5. US4 (activity feed) → demo "activity feed".
6. US5 (quick actions polish) → demo "navigation hub".
7. Phase 9 (polish + a11y gate + CHANGELOG + ROADMAP).

### Parallel team strategy

1. Devs A/B/C complete Phase 1 + 2 together (Domain primitives in parallel).
2. After Phase 2:
   - Dev A: US1 + US5 (frontend-heavy).
   - Dev B: US2 + US3 (backend projection-heavy).
   - Dev C: US4 (activity feed — the most complex projection).
3. One dev does Phase 8 last to integrate.
4. Whole team does Phase 9.

---

## Notes for the implementing model

- **Read each file you're editing before editing it.** EF Core configurations and the existing TimerService may have details (column names, owned-type column suffixes) that diverge from this task list. The task list assumes the canonical Spec 003 conventions; reality may differ in details, so always read first.
- **Run tests early and often.** After Phase 2: `dotnet test tests/TrackFlow.Domain.Tests`. After each US: `dotnet test` + `npm run test -- --run`. Don't batch failures.
- **Commit per task.** Format: `[T###] short description matching the task title`. The git hook will catch malformed messages.
- **If you hit an unexpected EF Core translation error** in T024 / T040 / T041 / T049 / T053 (the projection queries), the fallback is always: project a smaller anonymous type → `.ToListAsync()` → finish the mapping in C#. This is Constitution-compliant because the projection step still does the entity-to-anonymous mapping; the final shape transformation is arithmetic, not entity mapping.
- **If `useTimerMutations` etc. live inside `useTimeTracker.ts`** (one consolidated file), edit that file once for T069 + T070 instead of two files. Adjust task expectations to match reality — do not invent new files just to match a task description.
- **When in doubt about a DTO field's JSON casing**, check `product-plan/sections/dashboard/types.ts`. That is the source of truth, not the C# `PascalCase` of the DTO class — the default serializer downshifts.

Total: 80 tasks. Estimated 18 backend C# files + 9 frontend modules + 1 EF migration + 14 test files.
