---

description: "Tasks for Spec 002 — Time Tracker"
---

# Tasks: Spec 002 — Time Tracker

**Input**: Design documents from `specs/003-time-tracker/`
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/](./contracts/), [quickstart.md](./quickstart.md)

**Tests**: Constitution VI requires tests at every layer (Domain unit, Application unit with mocked repos, API integration with real SQL). Test tasks are included as a mandatory part of the flow, not optional.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing. **One task = one commit**, format `[T###] <description>`.

> **For the implementer (any LLM, including small/cheap models):**
>
> 1. Every task names an exact file path. Most non-trivial tasks include an `Acceptance:` block stating the concrete success criterion and/or a `Skeleton:` block stating the required exports, methods, fields, or content.
> 2. Always cite the FR / A / R / Q / SC tag the work satisfies. If a clarification is missing from the named source files, **stop and ask** rather than improvise — Constitution VII forbids inventing UI components and Constitution V forbids drifting from `types.ts`.
> 3. Read **only** the file paths a task names plus the prerequisite design documents. Do not roam.
> 4. Run the relevant tests after each task: `dotnet test` for backend tasks, `npm test` (from `frontend/`) for frontend tasks. Commit only when those tests are green.
> 5. **Never** modify anything under `product-plan/` (Constitution VII).
> 6. **Never** add an object-mapper dependency. Mapping happens ONLY inside `.Select(e => new XxxDto { ... })` projections at the EF Core query level (Constitution IV; research R-004, R-010, data-model §6).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks).
- **[Story]**: `[US1]` … `[US5]` for user-story tasks. Setup, Foundational, and Polish tasks have no story label.
- Every task lists exact file paths.

## Path Conventions

All paths are relative to the repo root (`D:\Side_PRJs\TrackFlow`).

- **Backend Domain**: `src/TrackFlow.Domain/`
- **Backend Application**: `src/TrackFlow.Application/`
- **Backend Infrastructure**: `src/TrackFlow.Infrastructure/`
- **Backend API**: `src/TrackFlow.API/`
- **Backend tests**: `tests/TrackFlow.Domain.Tests/`, `tests/TrackFlow.Application.Tests/`, `tests/TrackFlow.API.Tests/`
- **Frontend source**: `frontend/src/`
- **Frontend tests**: `frontend/src/__tests__/`
- **Locked exports — DO NOT MODIFY**: `product-plan/sections/time-tracker/`, `product-plan/shell/`, `product-plan/data-shapes/` (Constitution VII)

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Install new dependencies and create the empty directory trees that subsequent tasks fill in.

- [ ] T001 Install the new frontend runtime dependencies. From the `frontend/` directory run: `npm install @tanstack/react-query@^5 date-fns@^3`. Acceptance: `frontend/package.json` lists `@tanstack/react-query` and `date-fns` under `dependencies`; `frontend/package-lock.json` is updated; no other dependency changes.

- [ ] T002 [P] Create empty backend folder structure. Create these new directories under `src/`: `TrackFlow.Domain/ValueObjects/`, `TrackFlow.Domain/TimeTracking/`, `TrackFlow.Domain/Projects/`, `TrackFlow.Domain/Abstractions/`, `TrackFlow.Application/TimeTracking/DTOs/`, `TrackFlow.Application/TimeTracking/Overlap/`, `TrackFlow.Application/TimeTracking/Validators/`, `TrackFlow.Application/Projects/`, `TrackFlow.Infrastructure/Persistence/Configurations/`, `TrackFlow.Infrastructure/TimeTracking/Queries/`, `TrackFlow.Infrastructure/Projects/`. Add a `.gitkeep` to each. Acceptance: `git status` shows 11 new `.gitkeep` files.

- [ ] T003 [P] Create empty backend test folder structure. Create these directories: `tests/TrackFlow.Domain.Tests/ValueObjects/`, `tests/TrackFlow.Domain.Tests/TimeTracking/`, `tests/TrackFlow.Domain.Tests/Projects/`, `tests/TrackFlow.Application.Tests/TimeTracking/`, `tests/TrackFlow.Application.Tests/Projects/`, `tests/TrackFlow.API.Tests/TimeTracking/`. Add `.gitkeep` to each. Acceptance: 6 new `.gitkeep` files.

- [ ] T004 [P] Create empty frontend folder structure. Create directories under `frontend/src/`: `api/timeTracker/`, `hooks/`, `lib/`, `pages/time-tracker/`. Add a `.gitkeep` to each. Acceptance: 4 new `.gitkeep` files.

- [ ] T005 [P] Create empty frontend test folder structure. Create directories under `frontend/src/__tests__/`: `api/timeTracker/`, `hooks/`, `pages/time-tracker/`. Add `.gitkeep` to each. Acceptance: 3 new `.gitkeep` files.

- [ ] T006 Verify the baseline still builds. Run `dotnet build TrackFlow.sln` and `cd frontend && npm test --silent && cd ..`. Acceptance: both commands exit 0. No code changes; this is a safety checkpoint.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Value objects, all domain entities, EF schema + migration, repositories, the lightweight Project/Task management surface (Q1 / FR-028a), DI wiring, stub time-tracking services that return empty/zero results, the frontend infrastructure (QueryClient, api clients, hooks, lib utilities), and the `TimeTrackerPage` shell wired to all six required props sourced from the stub endpoints. **No user-story work may begin until this phase is complete.**

### 2A — Domain value objects

- [ ] T007 [P] Create `src/TrackFlow.Domain/ValueObjects/TimeRange.cs`. Reference: data-model §1.1. Skeleton: `public sealed record TimeRange(DateTimeOffset StartedAt, DateTimeOffset EndedAt) { /* primary ctor validates EndedAt > StartedAt and normalizes both to UtcDateTime; throws DomainException on violation */ public long DurationSeconds => (long)(EndedAt - StartedAt).TotalSeconds; public bool OverlapsHalfOpen(TimeRange other) => StartedAt < other.EndedAt && EndedAt > other.StartedAt; public TimeRange WithEnd(DateTimeOffset newEnd) => new(StartedAt, newEnd); }`. Acceptance: file compiles; record's static check throws `DomainException` when `EndedAt <= StartedAt`.

- [ ] T008 [P] Create `src/TrackFlow.Domain/ValueObjects/Money.cs`. Reference: data-model §1.2, R-018. Skeleton: `public sealed record Money { public decimal Amount { get; } public string Currency { get; } public Money(decimal amount, string currency) { /* throw DomainException if Amount < 0 OR Currency.Length != 3 OR not [A-Z]{3} */ Amount = amount; Currency = currency; } public static Money Zero(string currency) => new(0m, currency); public static Money operator +(Money a, Money b) { /* same-currency check; else throw */ } public static Money operator -(Money a, Money b) { /* same-currency check */ } public static Money operator *(Money m, decimal scalar) => new(m.Amount * scalar, m.Currency); }`. Acceptance: file compiles; mixed-currency `+` throws `DomainException`.

- [ ] T009 [P] Create `tests/TrackFlow.Domain.Tests/ValueObjects/TimeRangeTests.cs`. Cover: (a) constructor accepts `end > start`; (b) constructor throws `DomainException` on `end == start`; (c) constructor throws on `end < start`; (d) `DurationSeconds` matches `(end - start).TotalSeconds`; (e) `OverlapsHalfOpen` returns `true` for overlapping ranges and `false` for adjacent (touch-at-boundary) ranges; (f) `WithEnd` returns new instance with the new end. Use xUnit + FluentAssertions. Acceptance: ≥ 8 test cases, all passing.

- [ ] T010 [P] Create `tests/TrackFlow.Domain.Tests/ValueObjects/MoneyTests.cs`. Cover: (a) constructor accepts amount `>= 0` and a 3-char uppercase currency; (b) throws on negative amount; (c) throws on bad currency (length, lowercase, digits); (d) `Zero(currency)` returns amount `0`; (e) `+` and `-` on same currency; (f) mixed currency `+` throws; (g) `*` scalar. Acceptance: ≥ 8 test cases, all passing.

### 2B — Domain abstractions (repository interfaces)

- [ ] T011 [P] Create `src/TrackFlow.Domain/Abstractions/ITimeEntryRepository.cs`. Skeleton:

  ```csharp
  public interface ITimeEntryRepository
  {
      Task<TimeEntry?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct);
      Task<IReadOnlyList<TimeEntry>> ListInUtcWindowAsync(Guid userId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct);
      Task<bool> AnyOverlapAsync(Guid userId, TimeRange candidate, Guid? excludeId, CancellationToken ct);
      Task AddAsync(TimeEntry entry, CancellationToken ct);
      Task SaveChangesAsync(CancellationToken ct);
  }
  ```

  Acceptance: file compiles; uses only Domain types.

- [ ] T012 [P] Create `src/TrackFlow.Domain/Abstractions/IActiveTimerRepository.cs`. Skeleton: methods `GetByUserAsync(userId, ct)`, `AnyOverlapAsync(userId, candidate, ct)`, `AddAsync(timer, ct)`, `RemoveAsync(timer, ct)`, `SaveChangesAsync(ct)`. Returns `ActiveTimer?`.

- [ ] T013 [P] Create `src/TrackFlow.Domain/Abstractions/IProjectRepository.cs`. Skeleton: `GetByIdAsync(id, userId, ct)`, `ListByUserAsync(userId, ct)` (excludes soft-deleted), `AddAsync(project, ct)`, `SaveChangesAsync(ct)`. Returns `Project?` / `IReadOnlyList<Project>`.

- [ ] T014 [P] Create `src/TrackFlow.Domain/Abstractions/IProjectTaskRepository.cs`. Skeleton: `GetByIdAsync(taskId, userId, ct)` (verifies the parent project belongs to user), `ListByProjectAsync(projectId, userId, ct)`, `AddAsync(task, ct)`, `SaveChangesAsync(ct)`.

- [ ] T015 [P] Create `src/TrackFlow.Domain/Abstractions/IGapDismissalRepository.cs`. Skeleton: `ExistsAsync(userId, gapKey, localDate, ct)`, `AddAsync(dismissal, ct)`, `ListByUserDayAsync(userId, localDate, ct)`, `SaveChangesAsync(ct)`.

- [ ] T016 Verify `IClock` already exists from Foundation. Acceptance: `src/TrackFlow.Domain/Abstractions/IClock.cs` exists with signature `DateTimeOffset UtcNow { get; }` and `src/TrackFlow.Infrastructure/Time/SystemClock.cs` implements it. If absent, **stop and ask**; this is a Foundation responsibility.

### 2C — Domain entities

- [ ] T017 [P] Create `src/TrackFlow.Domain/Projects/Project.cs`. Reference: data-model §2.3, R-008. Skeleton:

  ```csharp
  public sealed class Project
  {
      public Guid Id { get; private set; }
      public Guid UserId { get; private set; }
      public string Name { get; private set; }
      public string Color { get; private set; }
      public Money? DefaultHourlyRate { get; private set; }
      public Timestamps Timestamps { get; private set; }
      public bool IsDeleted { get; private set; }

      private static readonly string[] AllowedColors = ["violet", "amber", "emerald", "sky", "rose", "slate"];

      private Project() { /* EF */ }

      public static Project Create(Guid userId, string name, string color, Money? defaultRate, IClock clock) { /* trim+validate name 1..200; require color in AllowedColors; require defaultRate?.Amount >= 0; set Id = Guid.NewGuid(); Timestamps = Timestamps.New(clock.UtcNow); IsDeleted = false; */ }
      public void Rename(string newName, IClock clock) { /* validate; update; bump UpdatedAt */ }
      public void SetColor(string newColor, IClock clock) { /* validate; update; bump UpdatedAt */ }
      public void SetDefaultRate(Money? newRate, IClock clock) { /* update; bump UpdatedAt */ }
      public void SoftDelete(IClock clock) { /* idempotent: if !IsDeleted, set true + bump UpdatedAt */ }
  }
  ```

  Acceptance: file compiles; `Create` throws `DomainException` on empty name, off-palette color, or negative rate.

- [ ] T018 [P] Create `src/TrackFlow.Domain/Projects/ProjectTask.cs`. Reference: data-model §2.4, R-017. Skeleton: `public sealed class ProjectTask { Guid Id; Guid ProjectId; string Name; bool IsBillable; Timestamps Timestamps; bool IsDeleted; private ProjectTask(); public static ProjectTask Create(Guid projectId, string name, bool isBillable, IClock clock); public void Rename(string newName, IClock clock); public void SetBillable(bool isBillable, IClock clock); public void SoftDelete(IClock clock); }`. Acceptance: file compiles; class is named `ProjectTask` (not `Task` — namespace collision with `System.Threading.Tasks.Task`).

- [ ] T019 [P] Create `src/TrackFlow.Domain/TimeTracking/TimeEntry.cs`. Reference: data-model §2.1. Skeleton:

  ```csharp
  public sealed class TimeEntry
  {
      public Guid Id { get; private set; }
      public Guid UserId { get; private set; }
      public TimeRange Range { get; private set; }
      public string Description { get; private set; } = "";
      public Guid? ProjectId { get; private set; }
      public Guid? ProjectTaskId { get; private set; }
      public bool IsBillable { get; private set; }
      public Money? HourlyRate { get; private set; }
      public Money? Earnings { get; private set; }
      public Timestamps Timestamps { get; private set; }
      public bool IsDeleted { get; private set; }

      private TimeEntry() { /* EF */ }

      public static TimeEntry CreateManual(Guid userId, TimeRange range, string description, Guid? projectId, Guid? taskId, bool isBillable, Money? snapshotRate, IClock clock) { /* validate billable-implies-rate; compute Earnings = snapshotRate * (range.DurationSeconds / 3600m); set Id = Guid.NewGuid(); set Timestamps; IsDeleted=false; */ }
      public static TimeEntry CreateFromTimer(ActiveTimer timer, IClock clock) { /* range = new TimeRange(timer.StartedAt, clock.UtcNow); call invariant logic */ }
      public void Edit(TimeRange newRange, string newDescription, Guid? newProjectId, Guid? newTaskId, bool newIsBillable, Money? newRate, IClock clock) { /* validate; recompute Earnings; bump UpdatedAt */ }
      public void SoftDelete(IClock clock) { /* idempotent */ }
  }
  ```

  Acceptance: file compiles; `CreateManual` with `IsBillable=true` and null rate throws `DomainException`; `Earnings` is null iff `IsBillable=false`.

- [ ] T020 [P] Create `src/TrackFlow.Domain/TimeTracking/ActiveTimer.cs`. Reference: data-model §2.2. Skeleton:

  ```csharp
  public sealed class ActiveTimer
  {
      public Guid Id { get; private set; }
      public Guid UserId { get; private set; }
      public DateTimeOffset StartedAt { get; private set; }
      public string Description { get; private set; } = "";
      public Guid? ProjectId { get; private set; }
      public Guid? ProjectTaskId { get; private set; }
      public bool IsBillable { get; private set; }
      public Money? HourlyRate { get; private set; }
      public bool IsActive { get; private set; } = true;
      public Timestamps Timestamps { get; private set; }

      private ActiveTimer() { }

      public static ActiveTimer Start(Guid userId, Guid? projectId, Guid? taskId, string description, bool isBillable, Money? snapshotRate, IClock clock) { /* validate billable-implies-rate */ }
      public void UpdateAssignment(string newDescription, Guid? newProjectId, Guid? newTaskId, bool newIsBillable, Money? newRate, IClock clock) { /* mutate; bump UpdatedAt; preserve StartedAt */ }
      public void DetachProject(IClock clock) { /* ProjectId = null; ProjectTaskId = null; bump UpdatedAt */ }
      public TimeEntry Stop(IClock clock)
      {
          if (clock.UtcNow <= StartedAt) throw new ZeroElapsedDomainException();
          return TimeEntry.CreateFromTimer(this, clock);
      }
  }

  public sealed class ZeroElapsedDomainException : DomainException { /* FR-007 */ }
  ```

  Acceptance: file compiles; `Stop()` throws `ZeroElapsedDomainException` when clock is at or before `StartedAt`.

- [ ] T021 [P] Create `src/TrackFlow.Domain/TimeTracking/GapDismissal.cs`. Reference: data-model §2.5, R-009. Skeleton: `public sealed class GapDismissal { Guid Id; Guid UserId; string GapKey; DateOnly LocalDate; DateTimeOffset DismissedAt; Timestamps Timestamps; bool IsDeleted; private GapDismissal(); public static GapDismissal Create(Guid userId, string gapKey, DateOnly localDate, IClock clock); /* GapKey must be exactly 64 chars (SHA-256 hex) */ }`. Acceptance: file compiles; `Create` throws when `gapKey.Length != 64`.

### 2D — Domain entity unit tests

- [ ] T022 [P] Create `tests/TrackFlow.Domain.Tests/Projects/ProjectTests.cs`. Cover: `Create` happy path; throws on empty name, off-palette color, negative rate; `Rename` bumps `UpdatedAt`; `SoftDelete` is idempotent. ≥ 6 test cases.

- [ ] T023 [P] Create `tests/TrackFlow.Domain.Tests/Projects/ProjectTaskTests.cs`. Cover: `Create` happy path; throws on empty name; `SetBillable` toggles; `SoftDelete` is idempotent. ≥ 5 test cases.

- [ ] T024 [P] Create `tests/TrackFlow.Domain.Tests/TimeTracking/TimeEntryTests.cs`. Cover: `CreateManual` happy path (billable + non-billable); `CreateManual` throws when billable without rate; `Earnings` computation matches `rate.Amount * (durationSeconds / 3600m)` (use the example 5400 sec @ $120/h → $180); `Edit` recomputes earnings; `SoftDelete` idempotent. Uses a `FakeClock`. ≥ 8 test cases.

- [ ] T025 [P] Create `tests/TrackFlow.Domain.Tests/TimeTracking/ActiveTimerTests.cs`. Cover: `Start` happy path; `Start` throws when billable without rate; `UpdateAssignment` preserves `StartedAt`; `DetachProject` sets project/task null; `Stop(clock)` with `clock.UtcNow > StartedAt` returns a valid `TimeEntry`; `Stop(clock)` with `clock.UtcNow == StartedAt` throws `ZeroElapsedDomainException`. ≥ 7 test cases.

### 2E — Application DTOs

- [ ] T026 [P] Create `src/TrackFlow.Application/TimeTracking/DTOs/ProjectRefDto.cs` and `TaskRefDto.cs`. Skeleton: `public sealed record ProjectRefDto(Guid Id, string Name, string Color);` `public sealed record TaskRefDto(Guid Id, string Name);`. Acceptance: camelCase JSON via default serializer (no `[JsonPropertyName]` attributes).

- [ ] T027 [P] Create `src/TrackFlow.Application/TimeTracking/DTOs/TimeEntryDto.cs`. Reference: data-model §7, contracts/timer.yaml `TimeEntry` schema, `product-plan/sections/time-tracker/types.ts`. Skeleton: `public sealed record TimeEntryDto(Guid Id, DateTimeOffset StartedAt, DateTimeOffset EndedAt, long DurationSeconds, string Description, ProjectRefDto? Project, TaskRefDto? Task, bool IsBillable, decimal? HourlyRate, decimal? Earnings);`. Acceptance: property names match `types.ts TimeEntry` exactly (`task` not `projectTask`).

- [ ] T028 [P] Create `src/TrackFlow.Application/TimeTracking/DTOs/ActiveTimerDto.cs`. Skeleton: `public sealed record ActiveTimerDto(Guid Id, bool IsRunning, DateTimeOffset StartedAt, long ElapsedSeconds, string Description, ProjectRefDto? Project, TaskRefDto? Task, bool IsBillable, decimal? HourlyRate);`. `IsRunning` is always `true` on the wire.

- [ ] T029 [P] Create `src/TrackFlow.Application/TimeTracking/DTOs/ProjectOptionDto.cs` and `TaskOptionDto.cs`. Skeleton: `public sealed record TaskOptionDto(Guid Id, string Name, bool IsBillable);` `public sealed record ProjectOptionDto(Guid Id, string Name, string? Client, string Color, decimal? DefaultRate, IReadOnlyList<TaskOptionDto> Tasks);`. Note: `Client` always projected as `null` in Phase 1 (FR-028).

- [ ] T030 [P] Create `src/TrackFlow.Application/TimeTracking/DTOs/InsightsSummaryDto.cs`. Skeleton: `public sealed record InsightsSummaryDto(DateOnly Date, long TotalSeconds, long BillableSeconds, long NonBillableSeconds, double BillableRatio, decimal EstimatedEarnings, bool ActiveTimerIncluded, string Currency);`. Currency is `"USD"` for Phase 1.

- [ ] T031 [P] Create `src/TrackFlow.Application/TimeTracking/DTOs/GapSuggestionDto.cs`. Skeleton: `public sealed record GapSuggestionDto(string Id, Guid? AfterEntryId, Guid? BeforeEntryId, DateTimeOffset StartedAt, DateTimeOffset EndedAt, long DurationSeconds, string Label);`. `Id` is the SHA-256 hex GapKey (R-009).

- [ ] T032 [P] Create `src/TrackFlow.Application/TimeTracking/DTOs/TimesheetWeekDto.cs` and `TimesheetRowDto.cs`. Skeleton: `public sealed record TimesheetRowDto(ProjectRefDto Project, TaskRefDto? Task, IReadOnlyList<decimal> Hours, bool IsBillable);` (Hours has exactly 7 entries Mon..Sun) `public sealed record TimesheetWeekDto(DateOnly WeekStarting, IReadOnlyList<string> Days, IReadOnlyList<TimesheetRowDto> Rows);` (Days = `["Mon","Tue","Wed","Thu","Fri","Sat","Sun"]`).

### 2F — Application stub services (return empty/zero so TimeTrackerPage can mount during Phase 2)

> These stubs satisfy the page's prop contract during foundational phase. Each user story phase replaces the stub with a real implementation.

- [ ] T033 [P] Create `src/TrackFlow.Application/TimeTracking/ITimerService.cs`. Skeleton:

  ```csharp
  public interface ITimerService
  {
      Task<ActiveTimerDto?> GetActiveAsync(Guid userId, CancellationToken ct);
      Task<(ActiveTimerDto Dto, bool Created)> StartAsync(Guid userId, StartTimerRequest request, CancellationToken ct);
      Task<TimeEntryDto> StopAsync(Guid userId, CancellationToken ct);
      Task<ActiveTimerDto> UpdateAsync(Guid userId, UpdateTimerRequest request, CancellationToken ct);
  }
  public sealed record StartTimerRequest(Guid? ProjectId, Guid? TaskId, string? Description, bool? IsBillable);
  public sealed record UpdateTimerRequest(string? Description, Guid? ProjectId, Guid? TaskId, bool? IsBillable, decimal? HourlyRate);
  ```

- [ ] T034 [P] Create `src/TrackFlow.Application/TimeTracking/TimerService.cs` as a STUB. All methods throw `NotImplementedException("Implemented in US1 / T0XX")`. This will be replaced in US1.

- [ ] T035 [P] Create `src/TrackFlow.Application/TimeTracking/ITimeEntryService.cs`. Skeleton:

  ```csharp
  public interface ITimeEntryService
  {
      Task<IReadOnlyList<TimeEntryDto>> ListByLocalDayAsync(Guid userId, DateOnly localDate, string timeZoneId, CancellationToken ct);
      Task<TimeEntryDto> CreateManualAsync(Guid userId, CreateTimeEntryRequest request, CancellationToken ct);
      Task<TimeEntryDto> EditAsync(Guid userId, Guid entryId, UpdateTimeEntryRequest request, CancellationToken ct);
      Task SoftDeleteAsync(Guid userId, Guid entryId, CancellationToken ct);
  }
  public sealed record CreateTimeEntryRequest(DateTimeOffset StartedAt, DateTimeOffset EndedAt, string? Description, Guid? ProjectId, Guid? TaskId, bool IsBillable, decimal? HourlyRate);
  public sealed record UpdateTimeEntryRequest(DateTimeOffset? StartedAt, DateTimeOffset? EndedAt, string? Description, Guid? ProjectId, Guid? TaskId, bool? IsBillable, decimal? HourlyRate);
  ```

- [ ] T036 [P] Create `src/TrackFlow.Application/TimeTracking/TimeEntryService.cs` as a STUB. `ListByLocalDayAsync` returns empty list. Other methods throw `NotImplementedException`. Replaced in US1/US2/US3.

- [ ] T037 [P] Create `src/TrackFlow.Application/TimeTracking/IInsightsQuery.cs`. Skeleton: `public interface IInsightsQuery { Task<InsightsSummaryDto> ReadTodayAsync(Guid userId, string timeZoneId, CancellationToken ct); }`.

- [ ] T038 [P] Create `src/TrackFlow.Application/TimeTracking/InsightsQuery.cs` as a STUB. Returns zeroed `InsightsSummaryDto` with `Date = today (UTC)`, all seconds = 0, ratio = 0, earnings = 0, `ActiveTimerIncluded = false`, `Currency = "USD"`. Replaced in US1.

- [ ] T039 [P] Create `src/TrackFlow.Application/TimeTracking/IGapsQuery.cs`. Skeleton: `public interface IGapsQuery { Task<IReadOnlyList<GapSuggestionDto>> ReadTodayAsync(Guid userId, string timeZoneId, CancellationToken ct); Task DismissAsync(Guid userId, string gapKey, string timeZoneId, CancellationToken ct); }`.

- [ ] T040 [P] Create `src/TrackFlow.Application/TimeTracking/GapsQuery.cs` as a STUB. `ReadTodayAsync` returns empty list. `DismissAsync` is a no-op. Replaced in US4.

- [ ] T041 [P] Create `src/TrackFlow.Application/TimeTracking/ITimesheetService.cs`. Skeleton:

  ```csharp
  public interface ITimesheetService
  {
      Task<TimesheetWeekDto> ReadWeekAsync(Guid userId, DateOnly weekStarting, string timeZoneId, CancellationToken ct);
      Task<UpdateTimesheetCellResult> UpdateCellAsync(Guid userId, UpdateTimesheetCellRequest request, CancellationToken ct);
  }
  public sealed record UpdateTimesheetCellRequest(Guid ProjectId, Guid? TaskId, DateOnly LocalDate, string TimeZone, decimal HoursValue, int? ConfirmedReplacementCount);
  public sealed record UpdateTimesheetCellResult(Guid? NewEntryId, decimal HoursValue, IReadOnlyList<Guid> ReplacedEntryIds);
  public sealed class ConfirmationRequiredException(int candidateCount) : Exception { public int CandidateCount { get; } = candidateCount; }
  ```

- [ ] T042 [P] Create `src/TrackFlow.Application/TimeTracking/TimesheetService.cs` as a STUB. `ReadWeekAsync` returns an empty week shape (`Days` populated, `Rows = []`). `UpdateCellAsync` throws `NotImplementedException`. Replaced in US5.

### 2G — Application: Project + Task services (FULL implementation — needed for Q1 management modal)

- [ ] T043 [P] Create `src/TrackFlow.Application/Projects/IProjectService.cs`. Skeleton:

  ```csharp
  public interface IProjectService
  {
      Task<IReadOnlyList<ProjectOptionDto>> ListAsync(Guid userId, CancellationToken ct);
      Task<ProjectOptionDto> CreateAsync(Guid userId, CreateProjectRequest request, CancellationToken ct);
      Task<ProjectOptionDto> UpdateAsync(Guid userId, Guid projectId, UpdateProjectRequest request, CancellationToken ct);
      Task SoftDeleteAsync(Guid userId, Guid projectId, CancellationToken ct);
  }
  public sealed record CreateProjectRequest(string Name, string Color, decimal? DefaultHourlyRate);
  public sealed record UpdateProjectRequest(string? Name, string? Color, decimal? DefaultHourlyRate);
  ```

- [ ] T044 Create `src/TrackFlow.Application/Projects/ProjectService.cs`. FULL implementation. Reference: data-model §6 projection table (the `GET /projects` row). Behavior: `CreateAsync` constructs via `Project.Create(...)`, adds to repository, saves, returns the freshly projected `ProjectOptionDto` (project + its currently empty tasks list). `UpdateAsync` loads, calls `Rename` / `SetColor` / `SetDefaultRate` as appropriate, saves, returns updated DTO. `SoftDeleteAsync` also calls `ActiveTimer.DetachProject` if the current active timer references this project (use `IActiveTimerRepository.GetByUserAsync`). `ListAsync` MUST use a LINQ projection — Skeleton:

  ```csharp
  return await db.Projects
      .AsNoTracking()
      .Where(p => p.UserId == userId && !p.IsDeleted)
      .OrderBy(p => p.Name)
      .Select(p => new ProjectOptionDto(
          p.Id,
          p.Name,
          /* client = */ null,
          p.Color,
          p.DefaultHourlyRate != null ? p.DefaultHourlyRate.Amount : (decimal?)null,
          p.Tasks.Where(t => !t.IsDeleted).Select(t => new TaskOptionDto(t.Id, t.Name, t.IsBillable)).ToList()))
      .ToListAsync(ct);
  ```

  Note: `ProjectService` should access `IProjectRepository` for writes and inject a read-side `IQueryable<Project>` (via a thin abstraction) OR access the `ApplicationDbContext` directly for the projection — pick whichever pattern Foundation already uses for `whoami`. Acceptance: all four methods exercised by T047 tests; `ListAsync` returns DTOs already projected (no entity materialization).

- [ ] T045 [P] Create `src/TrackFlow.Application/Projects/IProjectTaskService.cs`. Skeleton:

  ```csharp
  public interface IProjectTaskService
  {
      Task<TaskOptionDto> CreateAsync(Guid userId, Guid projectId, CreateTaskRequest request, CancellationToken ct);
      Task<TaskOptionDto> UpdateAsync(Guid userId, Guid taskId, UpdateTaskRequest request, CancellationToken ct);
      Task SoftDeleteAsync(Guid userId, Guid taskId, CancellationToken ct);
  }
  public sealed record CreateTaskRequest(string Name, bool IsBillable);
  public sealed record UpdateTaskRequest(string? Name, bool? IsBillable);
  ```

- [ ] T046 Create `src/TrackFlow.Application/Projects/ProjectTaskService.cs`. FULL implementation. All three methods. Verify the parent project belongs to the user; reject with `NotFoundException` otherwise.

- [ ] T047 [P] Create `tests/TrackFlow.Application.Tests/Projects/ProjectServiceTests.cs`. Mock `IProjectRepository`, `IActiveTimerRepository`, and `IClock`. Cover: `CreateAsync` happy path returns DTO with `Client = null`; `UpdateAsync` rename + color + rate; `SoftDeleteAsync` detaches active-timer project when referenced; cross-user reads return 404. ≥ 8 test cases.

- [ ] T048 [P] Create `tests/TrackFlow.Application.Tests/Projects/ProjectTaskServiceTests.cs`. Mock repositories. Cover: `CreateAsync` under a project the user owns; `CreateAsync` under a project NOT owned by user → `NotFoundException`; `UpdateAsync` rename + billable toggle; `SoftDeleteAsync`. ≥ 6 test cases.

### 2H — Application: Overlap detector and validators (interfaces / scaffolds; full bodies arrive with each story)

- [ ] T049 [P] Create `src/TrackFlow.Application/TimeTracking/Overlap/EntryOverlapDetector.cs`. Skeleton:

  ```csharp
  public sealed class EntryOverlapDetector(ITimeEntryRepository entries, IActiveTimerRepository timers)
  {
      public async Task<OverlapResult> CheckAsync(Guid userId, TimeRange candidate, Guid? excludeEntryId, CancellationToken ct)
      {
          if (await entries.AnyOverlapAsync(userId, candidate, excludeEntryId, ct))
              return OverlapResult.OverlapsEntry;
          var timer = await timers.GetByUserAsync(userId, ct);
          if (timer is not null && timer.StartedAt < candidate.EndedAt)
              return OverlapResult.OverlapsTimer;
          return OverlapResult.None;
      }
  }
  public enum OverlapResult { None, OverlapsEntry, OverlapsTimer }
  ```

  Acceptance: file compiles; uses only injected repositories.

### 2I — Infrastructure: EF Core configurations

- [ ] T050 [P] Create `src/TrackFlow.Infrastructure/Persistence/Configurations/ProjectConfiguration.cs`. Implements `IEntityTypeConfiguration<Project>`. Reference: data-model §4. Skeleton: table `Projects`; PK `Id`; FK `UserId` REFERENCES `AspNetUsers(Id)`; `Name nvarchar(200) NOT NULL`; `Color varchar(16) NOT NULL`; `OwnsOne(p => p.DefaultHourlyRate, ...)` mapping `Amount` to `DefaultHourlyRateAmount decimal(18,4) NULL` and `Currency` to `DefaultHourlyRateCurrency char(3) NULL`; `OwnsOne(p => p.Timestamps, ...)`; filtered index `IX_Projects_User` ON `(UserId)` WHERE `IsDeleted = 0`; relationship to `Tasks` collection navigation.

- [ ] T051 [P] Create `src/TrackFlow.Infrastructure/Persistence/Configurations/ProjectTaskConfiguration.cs`. Table `ProjectTasks`; PK `Id`; FK `ProjectId` REFERENCES `Projects(Id)`; `Name nvarchar(200) NOT NULL`; `IsBillable bit NOT NULL DEFAULT 0`; `OwnsOne(t => t.Timestamps)`; filtered index `IX_ProjectTasks_Project` ON `(ProjectId)` WHERE `IsDeleted = 0`.

- [ ] T052 [P] Create `src/TrackFlow.Infrastructure/Persistence/Configurations/TimeEntryConfiguration.cs`. Table `TimeEntries`; PK `Id`; FK `UserId`; `OwnsOne(t => t.Range, ...)` mapping `StartedAt` and `EndedAt` to `datetimeoffset`; `Description nvarchar(2000) NOT NULL DEFAULT ''`; nullable FKs `ProjectId`, `ProjectTaskId`; `IsBillable bit`; `OwnsOne(t => t.HourlyRate, ...)`; `OwnsOne(t => t.Earnings, ...)`; `OwnsOne(t => t.Timestamps)`; two filtered indexes: `IX_TimeEntries_User_Started` ON `(UserId, StartedAt)` WHERE `IsDeleted = 0`, and `IX_TimeEntries_User_Project_Started` ON `(UserId, ProjectId, StartedAt)` WHERE `IsDeleted = 0`. Money pair NULL/NOT NULL check constraint: `(HourlyRateAmount IS NULL AND HourlyRateCurrency IS NULL) OR (HourlyRateAmount IS NOT NULL AND HourlyRateCurrency IS NOT NULL)` — same for `Earnings`.

- [ ] T053 [P] Create `src/TrackFlow.Infrastructure/Persistence/Configurations/ActiveTimerConfiguration.cs`. Table `ActiveTimers`; PK `Id`; FK `UserId`; `StartedAt datetimeoffset NOT NULL`; `Description nvarchar(2000) NOT NULL DEFAULT ''`; nullable FKs; `IsBillable bit`; `OwnsOne(t => t.HourlyRate)`; `IsActive bit NOT NULL DEFAULT 1`; `OwnsOne(t => t.Timestamps)`; **UNIQUE filtered index** `UX_ActiveTimers_User_Active` ON `(UserId)` WHERE `IsActive = 1`. Reference: R-013, data-model §4. Use `.HasIndex(t => t.UserId).IsUnique().HasFilter("[IsActive] = 1")`.

- [ ] T054 [P] Create `src/TrackFlow.Infrastructure/Persistence/Configurations/GapDismissalConfiguration.cs`. Table `GapDismissals`; PK `Id`; FK `UserId`; `GapKey varchar(64) NOT NULL`; `LocalDate date NOT NULL`; `DismissedAt datetimeoffset NOT NULL`; `OwnsOne(d => d.Timestamps)`; UNIQUE filtered index `UX_GapDismissals_User_Day_Key` ON `(UserId, LocalDate, GapKey)` WHERE `IsDeleted = 0`.

- [ ] T055 Extend `src/TrackFlow.Infrastructure/Persistence/ApplicationDbContext.cs`. Add five new `DbSet` properties: `DbSet<TimeEntry> TimeEntries`, `DbSet<ActiveTimer> ActiveTimers`, `DbSet<Project> Projects`, `DbSet<ProjectTask> ProjectTasks`, `DbSet<GapDismissal> GapDismissals`. In `OnModelCreating`, ensure `modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly)` is present so the five new `IEntityTypeConfiguration` classes are picked up. Acceptance: `dotnet build` succeeds.

- [ ] T056 Generate the EF migration. Run from repo root: `dotnet ef migrations add AddTimeTracking --project src\TrackFlow.Infrastructure --startup-project src\TrackFlow.API --output-dir Persistence\Migrations`. Inspect the generated `*_AddTimeTracking.cs` and confirm it contains: (a) five `CreateTable` calls, (b) the unique filtered index on `ActiveTimers(UserId) WHERE IsActive = 1`, (c) the unique filtered index on `GapDismissals(UserId, LocalDate, GapKey) WHERE IsDeleted = 0`, (d) the supporting filtered indexes on `TimeEntries`, `Projects`, `ProjectTasks`. Acceptance: `dotnet build` succeeds; the migration file is checked in.

- [ ] T057 Apply the migration to the dev DB. Run `dotnet ef database update --project src\TrackFlow.Infrastructure --startup-project src\TrackFlow.API`. Verify in SQL Server (SSMS or `sqlcmd`) that all five tables exist with the expected columns and indexes per data-model §4. Acceptance: `SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA='dbo' AND TABLE_NAME IN ('TimeEntries','ActiveTimers','Projects','ProjectTasks','GapDismissals')` returns 5 rows.

### 2J — Infrastructure: repositories

- [ ] T058 [P] Create `src/TrackFlow.Infrastructure/TimeTracking/TimeEntryRepository.cs`. Implements `ITimeEntryRepository`. **All read methods MUST use LINQ projections directly to DTOs OR return entities only when the caller mutates them.** `GetByIdAsync` returns the entity (caller may mutate). `ListInUtcWindowAsync` returns the entity collection (used by the gaps query which needs all fields). `AnyOverlapAsync` returns a `bool` via `AnyAsync` with the half-open predicate (R-004): `db.TimeEntries.Where(t => t.UserId == userId && !t.IsDeleted && (excludeId == null || t.Id != excludeId) && t.Range.StartedAt < candidate.EndedAt && t.Range.EndedAt > candidate.StartedAt).AnyAsync(ct)`. `AddAsync` calls `db.TimeEntries.AddAsync`. `SaveChangesAsync` delegates to the context.

- [ ] T059 [P] Create `src/TrackFlow.Infrastructure/TimeTracking/ActiveTimerRepository.cs`. Implements `IActiveTimerRepository`. `GetByUserAsync` returns `db.ActiveTimers.SingleOrDefaultAsync(t => t.UserId == userId && t.IsActive, ct)`. `AnyOverlapAsync` checks `db.ActiveTimers.Where(t => t.UserId == userId && t.IsActive && t.StartedAt < candidate.EndedAt).AnyAsync(ct)`. `AddAsync`, `RemoveAsync`, `SaveChangesAsync` — straightforward.

- [ ] T060 [P] Create `src/TrackFlow.Infrastructure/Projects/ProjectRepository.cs`. Implements `IProjectRepository`. `GetByIdAsync(id, userId, ct)` filters by `Id == id && UserId == userId && !IsDeleted`. `ListByUserAsync(userId, ct)` returns the entity collection (used by `ActiveTimer.DetachProject` lookups); the wire-shape projection lives in `ProjectService.ListAsync` per T044.

- [ ] T061 [P] Create `src/TrackFlow.Infrastructure/Projects/ProjectTaskRepository.cs`. Implements `IProjectTaskRepository`. `GetByIdAsync` joins through `Project` to enforce user ownership.

- [ ] T062 [P] Create `src/TrackFlow.Infrastructure/TimeTracking/GapDismissalRepository.cs`. Implements `IGapDismissalRepository`. `ExistsAsync(userId, gapKey, localDate, ct)` uses `AnyAsync`. `AddAsync` is idempotent — if a dismissal already exists, it returns silently without inserting (catch `DbUpdateException` from the unique index violation as the idempotency signal, OR pre-check via `ExistsAsync`).

### 2K — Infrastructure: stub query implementations (replaced per story)

- [ ] T063 [P] Create `src/TrackFlow.Infrastructure/TimeTracking/Queries/InsightsTodayQuery.cs` as a STUB. The class implements `IInsightsQuery` (move the interface registration here away from the `Application/InsightsQuery.cs` STUB? — keep ONE stub only; delete `Application/InsightsQuery.cs` if you placed it there and put the stub here in `Infrastructure`). Returns zeroed DTO. Replaced in US1.

  > **Note for the implementer**: The Onion convention has Application services that wrap repository abstractions; infrastructure-side QUERIES (`InsightsTodayQuery`, `GapsTodayQuery`, `TimesheetWeekQuery`) live in Infrastructure because they touch `DbContext` directly. The interfaces stay in Application. Either pattern works as long as **the interface stays Application-side and the implementation stays Infrastructure-side**. Pick one location for the stub (Infrastructure preferred) and keep `Application/InsightsQuery.cs` only as the interface holder if needed.

- [ ] T064 [P] Create `src/TrackFlow.Infrastructure/TimeTracking/Queries/GapsTodayQuery.cs` as a STUB returning empty list. Replaced in US4.

- [ ] T065 [P] Create `src/TrackFlow.Infrastructure/TimeTracking/Queries/TimesheetWeekQuery.cs` as a STUB returning an empty week with the `Days` array populated. Replaced in US5.

### 2L — DI registration

- [ ] T066 Update `src/TrackFlow.Application/Extensions/ServiceCollectionExtensions.cs`. In `AddApplicationServices`, register: `ITimerService → TimerService`, `ITimeEntryService → TimeEntryService`, `IInsightsQuery` (stub for now), `IGapsQuery`, `ITimesheetService`, `IProjectService → ProjectService`, `IProjectTaskService → ProjectTaskService`, plus `EntryOverlapDetector` (concrete class). All as `Scoped`. Also register all FluentValidation validators (they'll be added in later phases — for now register the placeholder `IValidator<>` instances if any are present). Acceptance: `dotnet build` succeeds; controller integration tests boot the host without DI exceptions.

- [ ] T067 Update `src/TrackFlow.Infrastructure/Extensions/ServiceCollectionExtensions.cs`. In `AddInfrastructureServices`, register all five new repositories (`ITimeEntryRepository → TimeEntryRepository`, etc.) and all three queries (`IInsightsQuery → InsightsTodayQuery`, etc., moving the registration here if T063 placed the stub here). All `Scoped`. The existing `IClock → SystemClock` registration is preserved. Acceptance: `dotnet build` succeeds; `dotnet test --filter Category!=Integration` is green or empty.

### 2M — API stub controllers + full Project/Task controllers

> **Helper for every controller**: each controller reads `userId` from `User.GetUserId()` (the extension Foundation provides). If absent → 401 automatically by `[Authorize]`.

- [ ] T068 [P] Create `src/TrackFlow.API/Controllers/TimerController.cs` as a STUB. `[ApiController] [Route("api/v1/timer")] [Authorize]`. Endpoints: `GET /` returns 204; `POST /start` returns 501 `NotImplemented`; `POST /stop` returns 501; `PATCH /` returns 501. Replaced in US1.

- [ ] T069 [P] Create `src/TrackFlow.API/Controllers/TimeEntriesController.cs` as a STUB. `[Route("api/v1/time-entries")] [Authorize]`. `GET /?localDate=...&timeZone=...` returns an empty JSON array. Other verbs return 501. Replaced incrementally in US1/US2/US3.

- [ ] T070 [P] Create `src/TrackFlow.API/Controllers/InsightsController.cs`. `[Route("api/v1/insights")] [Authorize]`. `GET /today?timeZone=...` invokes `IInsightsQuery.ReadTodayAsync(...)` and returns its result. Since the stub returns zeroed DTO, this endpoint is fully wired even in Phase 2.

- [ ] T071 [P] Create `src/TrackFlow.API/Controllers/GapsController.cs`. `[Route("api/v1")] [Authorize]`. `GET /gaps/today?timeZone=...` invokes `IGapsQuery.ReadTodayAsync(...)`. `POST /gaps/{gapKey}/dismiss?timeZone=...` invokes `IGapsQuery.DismissAsync(...)`. Both fully wired to the stubs.

- [ ] T072 [P] Create `src/TrackFlow.API/Controllers/TimesheetController.cs`. `[Route("api/v1/timesheet")] [Authorize]`. `GET /?weekStarting=...&timeZone=...` invokes `ITimesheetService.ReadWeekAsync(...)`. `PATCH /cell` returns 501. The PATCH wires up in US5.

- [ ] T073 Create `src/TrackFlow.API/Controllers/ProjectsController.cs`. FULL implementation. `[Route("api/v1/projects")] [Authorize]`. Endpoints per `contracts/projects.yaml`:
  - `GET /` → `IProjectService.ListAsync(userId, ct)` → 200 with `ProjectOptionDto[]`
  - `POST /` → `CreateAsync` → 201 with `Location: /api/v1/projects/{id}` header and the new `ProjectOptionDto`
  - `PATCH /{id}` → `UpdateAsync` → 200 with the updated `ProjectOptionDto`; 404 on `NotFoundException`; 400 on `ValidationException`
  - `DELETE /{id}` → `SoftDeleteAsync` → 204; 404 on `NotFoundException`
  Use the existing exception filter / problem-details middleware Foundation set up.

- [ ] T074 Create `src/TrackFlow.API/Controllers/ProjectTasksController.cs`. FULL implementation. `[Authorize]`. Endpoints:
  - `POST /api/v1/projects/{projectId}/tasks` → `IProjectTaskService.CreateAsync` → 201 with `Location: /api/v1/tasks/{id}` and the new `TaskOptionDto`
  - `PATCH /api/v1/tasks/{id}` → `UpdateAsync` → 200 with the updated `TaskOptionDto`
  - `DELETE /api/v1/tasks/{id}` → `SoftDeleteAsync` → 204
  Use two separate `[Route(...)]` annotations on the controller OR split into two route attributes per action. Whichever pattern the Foundation `AuthController` uses, follow it.

- [ ] T075 [P] Add FluentValidation validators for the project/task requests. Create `src/TrackFlow.Application/Projects/Validators/CreateProjectRequestValidator.cs`, `UpdateProjectRequestValidator.cs`, `CreateTaskRequestValidator.cs`, `UpdateTaskRequestValidator.cs`. Reference `contracts/projects.yaml` schemas. Name length 1–200; color in palette enum; rate >= 0. Register all four in `AddApplicationServices` (extend T066).

- [ ] T076 [P] Create `tests/TrackFlow.API.Tests/TimeTracking/ProjectsEndpointsTests.cs`. Integration tests via `WebApplicationFactory` against the real test SQL Server (mirror the Foundation `AuthControllerTests` pattern). Cover: `POST /projects` happy path + 400 on invalid color + 401 when unauthenticated; `GET /projects` returns the user's projects only (FR-032 — create projects under two test users, GET as user A returns only A's); `PATCH /projects/{id}` rename + 404 on cross-user; `DELETE /projects/{id}` returns 204 and subsequent GET excludes it. ≥ 10 test cases.

- [ ] T077 [P] Create `tests/TrackFlow.API.Tests/TimeTracking/ProjectTasksEndpointsTests.cs`. Same pattern. Cover create-task-under-foreign-project → 404; rename; soft-delete; per-user isolation. ≥ 6 test cases.

### 2N — Frontend: TanStack Query setup + library utilities + API clients + hooks + page shell

- [ ] T078 Wrap `<AppRouter />` in `<QueryClientProvider>` in `frontend/src/main.tsx`. Skeleton:

  ```tsx
  import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: { staleTime: 30_000, refetchOnWindowFocus: false, retry: 1 },
    },
  })
  // Inside the render call:
  // <QueryClientProvider client={queryClient}><AppRouter /></QueryClientProvider>
  ```

  Reference: R-014. Acceptance: `npm test` is still green; the app renders without runtime error.

- [ ] T079 [P] Create `frontend/src/lib/localDay.ts`. Exports: `currentTimeZone(): string` (returns `Intl.DateTimeFormat().resolvedOptions().timeZone`); `localTodayIso(timeZone: string): string` (returns `yyyy-MM-dd` of "today" in that zone via `date-fns-tz`'s `formatInTimeZone(new Date(), zone, 'yyyy-MM-dd')` — OR use a manual `Intl.DateTimeFormat` formatter to avoid adding `date-fns-tz`); `currentWeekStartingIso(timeZone: string): string` (Monday of the current week as `yyyy-MM-dd`). Skeleton-internal: implement Mon-of-week by computing `daysSinceMonday = (jsDay + 6) % 7` and subtracting. Add 6 unit tests under `frontend/src/__tests__/lib/localDay.test.ts` covering Sunday and Monday edge cases plus DST transitions in `America/New_York`.

- [ ] T080 [P] Create `frontend/src/lib/duration.ts`. Exports: `formatElapsed(seconds: number): string` returning `HH:MM:SS` for any non-negative input including values exceeding 24 hours (e.g., `49:12:00`). Reference: FR-005 + Long-running edge case. Add unit tests covering `0 → "00:00:00"`, `61 → "00:01:01"`, `3661 → "01:01:01"`, `90000 → "25:00:00"`.

- [ ] T081 [P] Create `frontend/src/lib/moneyFormat.ts`. Export: `formatUsd(amount: number | null): string` — returns `'—'` for `null`, otherwise `$X,XXX.XX` via `Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' })`. Unit-test for null + a few positive amounts.

- [ ] T082 [P] Create `frontend/src/lib/overlap.ts`. Export: `overlapsHalfOpen(a: { startedAt: string; endedAt: string }, b: { startedAt: string; endedAt: string }): boolean` — pure date string compare via `Date.parse`. Used for client-side pre-check on the manual-entry form to fail fast before a server round trip. Unit-test 6 cases.

- [ ] T083 [P] Create `frontend/src/api/timeTracker/projects.ts`. Exports:

  ```ts
  export interface ProjectOption { id: string; name: string; client: string | null; color: 'violet'|'amber'|'emerald'|'sky'|'rose'|'slate'; defaultRate: number | null; tasks: TaskOption[] }
  export interface TaskOption { id: string; name: string; isBillable: boolean }
  export async function listProjects(): Promise<ApiResult<ProjectOption[]>> { /* GET /api/v1/projects via existing api client */ }
  export async function createProject(req: { name: string; color: string; defaultHourlyRate: number | null }): Promise<ApiResult<ProjectOption>>
  export async function updateProject(id: string, req: { name?: string; color?: string; defaultHourlyRate?: number | null }): Promise<ApiResult<ProjectOption>>
  export async function softDeleteProject(id: string): Promise<ApiResult<void>>
  export async function createTask(projectId: string, req: { name: string; isBillable: boolean }): Promise<ApiResult<TaskOption>>
  export async function updateTask(id: string, req: { name?: string; isBillable?: boolean }): Promise<ApiResult<TaskOption>>
  export async function softDeleteTask(id: string): Promise<ApiResult<void>>
  ```

  Use the existing `frontend/src/api/client.ts` `apiFetch` helper that Shell introduced.

- [ ] T084 [P] Create `frontend/src/api/timeTracker/entries.ts`. Exports `listToday`, `create`, `update`, `softDelete`. Use the types from `product-plan/sections/time-tracker/types.ts` (import them) so the wire types and the UI types agree.

- [ ] T085 [P] Create `frontend/src/api/timeTracker/timer.ts`. Exports `read`, `start`, `stop`, `update`. Use `types.ts ActiveTimer` and `TimeEntry`.

- [ ] T086 [P] Create `frontend/src/api/timeTracker/insights.ts`. Exports `readToday(timeZone)`.

- [ ] T087 [P] Create `frontend/src/api/timeTracker/gaps.ts`. Exports `readToday(timeZone)` and `dismiss(gapKey, timeZone)`.

- [ ] T088 [P] Create `frontend/src/api/timeTracker/timesheet.ts`. Exports `readWeek(weekStarting, timeZone)` and `updateCell({ projectId, taskId, localDate, timeZone, hoursValue, confirmedReplacementCount? })`.

- [ ] T089 [P] Create `frontend/src/hooks/useProjects.ts`. Skeleton: `export function useProjects() { return useQuery({ queryKey: ['projects'], queryFn: () => listProjects() }) }`.

- [ ] T090 [P] Create `frontend/src/hooks/useActiveTimer.ts`. Returns `{ activeTimer, elapsedSeconds, isLoading }`. Subscribes to a 1-second `setInterval` (cleared on unmount) and recomputes `elapsedSeconds = Math.floor((Date.now() - new Date(activeTimer.startedAt).getTime()) / 1000)` whenever the tick or the active timer changes. Reference: R-006.

- [ ] T091 [P] Create `frontend/src/hooks/useTimeline.ts`. `useQuery({ queryKey: ['timeline', localDate], queryFn: () => listToday(localDate, timeZone) })`.

- [ ] T092 [P] Create `frontend/src/hooks/useInsightsToday.ts`. Same pattern with `['insights', localDate]`.

- [ ] T093 [P] Create `frontend/src/hooks/useGapsToday.ts`. Same pattern with `['gaps', localDate]`.

- [ ] T094 [P] Create `frontend/src/hooks/useTimesheetWeek.ts`. Same pattern with `['timesheet', weekStarting]`.

- [ ] T095 [P] Create `frontend/src/hooks/useTimerMutations.ts`. Exports `useStartTimer`, `useStopTimer`, `useUpdateTimer` — each `useMutation` with the invalidation policy from R-014. Pattern:

  ```ts
  export function useStartTimer() {
    const qc = useQueryClient()
    return useMutation({
      mutationFn: (req: StartTimerRequest) => startTimer(req),
      onSuccess: () => {
        qc.invalidateQueries({ queryKey: ['timer'] })
        qc.invalidateQueries({ queryKey: ['insights'] })
      },
    })
  }
  ```

  Stop additionally invalidates `['timeline']`, `['gaps']`. Update invalidates `['timer']`, `['insights']`.

- [ ] T096 Create `frontend/src/pages/time-tracker/ManageProjectsModal.tsx`. The Q1 / FR-028a management surface. Locked design tokens only. Skeleton: a dialog (using a basic `<div role="dialog" aria-modal="true">` plus a backdrop — no headless-ui dep) containing: project list (each row: color swatch, name, default-rate, edit + delete actions), an "Add project" form (name input, color picker over the 6 allowed colors, optional rate input), a per-project "Tasks" sub-section (list + add-task form with billable toggle). Uses `useProjects` + the mutation hooks (you may colocate `useProjectMutations` here; add it to `frontend/src/hooks/` if you prefer the pattern from T095). Acceptance: `axe` returns no violations on render with 0, 1, and 3 projects. Uses `Space Grotesk` for headings, `Inter` for body, `JetBrains Mono` for numeric values.

- [ ] T097 Create `frontend/src/pages/time-tracker/TimeTrackerPage.tsx`. The page that replaces `TimeTrackerStub`. Imports the locked composite `TimeTracker` from `product-plan/sections/time-tracker/components/TimeTracker.tsx`. Sources all six required props from the hooks created above (in this phase the hooks return data backed by stub endpoints — empty arrays / zeroed insights / empty week). Hooks up the callback props to the mutation hooks. Adds an `"Manage projects"` button near the project dropdown that opens `<ManageProjectsModal>`. Skeleton (≈ 100 lines):

  ```tsx
  export function TimeTrackerPage() {
    const timeZone = currentTimeZone()
    const localDate = localTodayIso(timeZone)
    const weekStarting = currentWeekStartingIso(timeZone)
    const { data: activeTimer } = useActiveTimer()
    const { data: entries = [] } = useTimeline(localDate, timeZone)
    const { data: gaps = [] } = useGapsToday(localDate, timeZone)
    const { data: projects = [] } = useProjects()
    const { data: insights = ZERO_INSIGHTS } = useInsightsToday(timeZone)
    const { data: timesheet = EMPTY_WEEK } = useTimesheetWeek(weekStarting, timeZone)
    const startTimer = useStartTimer()
    const stopTimer = useStopTimer()
    const updateTimer = useUpdateTimer()
    // ...
    return (
      <TimeTracker
        activeTimer={activeTimer ?? null}
        timeEntries={entries}
        gapSuggestions={gaps}
        projects={projects}
        insightsSummary={insights}
        timesheetWeek={timesheet}
        onTimerStart={(projectId, taskId) => startTimer.mutate({ projectId, taskId })}
        onTimerStop={() => stopTimer.mutate()}
        onTimerUpdate={(patch) => updateTimer.mutate(patch)}
        // remaining callbacks left as no-ops until US2..US5 fill them in
      />
    )
  }
  ```

  Acceptance: page renders without runtime error on `/time-tracker` after sign-in; `axe` passes; no horizontal scroll at 360 px.

- [ ] T098 Update `frontend/src/routes/AppRouter.tsx` (or wherever the routes table lives — refer to `specs/002-shell/contracts/routes.md`). Replace the `TimeTrackerStub` import and route element with `TimeTrackerPage` from `frontend/src/pages/time-tracker/TimeTrackerPage.tsx`. Delete `frontend/src/pages/sections/TimeTrackerStub.tsx`. Acceptance: visiting `/time-tracker` renders the new page; the Shell's `__tests__/routes/ShellLayout.test.tsx` (if it asserts the route's element) is updated and still green.

- [ ] T099 [P] Create `frontend/src/__tests__/pages/time-tracker/TimeTrackerPage.test.tsx`. Render with a mocked QueryClient providing empty data; assert the page mounts, the Tracker tab is active, the project dropdown shows the "create your first project" empty state. ≥ 4 test cases.

- [ ] T100 [P] Create `frontend/src/__tests__/pages/time-tracker/ManageProjectsModal.test.tsx`. Mock the project mutation hooks. Cover open, create-project happy path, color picker, add-task, soft-delete with confirmation. ≥ 6 test cases.

- [ ] T101 [P] Create `frontend/src/__tests__/a11y/timeTrackerScreens.axe.test.tsx`. Renders `TimeTrackerPage` (Tracker view + Timesheet view) and `ManageProjectsModal` open state. Uses `vitest-axe` per Shell pattern. Asserts zero violations.

**Checkpoint**: After T101 the foundation is complete — `TimeTrackerPage` renders inside the shell, all six required props flow from real but empty/zero endpoints, and the Manage modal can create / rename / delete projects and tasks end-to-end. No user-story behavior works yet.

---

## Phase 3: User Story 1 — Live timer captures today's work in one click (Priority: P1) 🎯 MVP

**Goal**: Real timer start/stop/update + real timeline read + real insights aggregation. Replaces the stubs from T034, T036, T038, T063.

**Independent Test**: Click **Start**, wait, click **Stop**, see the new entry on the timeline and the insights sidebar update. Reload — same active timer + same timeline.

### 3A — Backend: TimerService + endpoints

- [ ] T102 [US1] Replace `src/TrackFlow.Application/TimeTracking/TimerService.cs` with the full implementation. Inject `IActiveTimerRepository`, `ITimeEntryRepository`, `IProjectRepository`, `IClock`, and `ApplicationDbContext` (for the projection in `GetActiveAsync`). Behavior:
  - `GetActiveAsync(userId, ct)` — projects the active timer to `ActiveTimerDto` at the query level (R-010 sketch). Joins `Project` + `ProjectTask` for the refs. Returns `null` if no active timer.
  - `StartAsync(userId, req, ct)` — uses a `using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)`. Read existing via repository; if exists, return `(existingDto, Created=false)`. Else snapshot project's default rate (if `IsBillable` and `ProjectId` given), call `ActiveTimer.Start(...)`, add, save, commit, return `(newDto, Created=true)`.
  - `StopAsync(userId, ct)` — read active timer (throw `NotFoundException` if none); call `timer.Stop(clock)` → `TimeEntry`; add the entry; remove the timer; save (single transaction via SaveChangesAsync); project the new entry to `TimeEntryDto` and return.
  - `UpdateAsync(userId, req, ct)` — read; call `timer.UpdateAssignment(...)`; save; return projected dto.
  Acceptance: each method maps via a `Select(...)` LINQ projection; no `.ToListAsync()` followed by a `new XxxDto(...)` materialization.

- [ ] T103 [US1] Replace `src/TrackFlow.API/Controllers/TimerController.cs` with the full implementation per `contracts/timer.yaml`. `GET /` returns 200+dto or 204; `POST /start` returns 201 with `Location: /api/v1/timer` if `Created=true`, else 200; `POST /stop` returns 201+TimeEntryDto, 404 if none, 422 on `ZeroElapsedDomainException`; `PATCH /` returns 200+dto, 404 if none.

- [ ] T104 [P] [US1] Create `tests/TrackFlow.Application.Tests/TimeTracking/TimerServiceTests.cs`. Mock all repositories + `IClock`. Cover: `StartAsync` with no existing timer creates one and snapshots project rate; `StartAsync` with an existing timer returns it unchanged (`Created=false`); `StopAsync` builds a `TimeEntry` whose `Range.EndedAt == clock.UtcNow`; `StopAsync` with zero elapsed propagates `ZeroElapsedDomainException`; `UpdateAsync` preserves `StartedAt`. ≥ 10 test cases.

- [ ] T105 [P] [US1] Create `tests/TrackFlow.API.Tests/TimeTracking/TimerEndpointsTests.cs`. Integration tests. Cover: full start → stop round-trip; idempotent start (second start returns existing timer with 200 not 201); concurrent-start convergence (two parallel `POST /start` calls leave exactly one row in `ActiveTimers` — use `Parallel.ForEachAsync` or two `Task.Run` calls awaited together); 401 unauthenticated; 422 on stop-with-zero-elapsed (use a FakeClock for the second clock tick). ≥ 10 test cases.

### 3B — Backend: TimeEntryService.ListByLocalDay + endpoint

- [ ] T106 [US1] In `src/TrackFlow.Application/TimeTracking/TimeEntryService.cs`, replace the `ListByLocalDayAsync` stub with the real implementation. Uses the time-zone conversion described in `contracts/time-zone.md`: derive `fromUtc`/`toUtc` via `TimeZoneInfo.FindSystemTimeZoneById(timeZoneId)`, then issue the LINQ projection from data-model §6 (`db.TimeEntries.Where(...).OrderByDescending(...).Select(t => new TimeEntryDto(...))`). On unknown `timeZoneId`, throw `ValidationException`. Other methods remain `NotImplementedException`.

- [ ] T107 [US1] In `src/TrackFlow.API/Controllers/TimeEntriesController.cs`, replace the `GET /` stub with a real action: parse `localDate` (`DateOnly.Parse`) and `timeZone` (string); call `ITimeEntryService.ListByLocalDayAsync`; return 200 + the list. Reject malformed `localDate` with 400 `ProblemDetails`. Other verbs stay 501.

- [ ] T108 [P] [US1] Create `tests/TrackFlow.Application.Tests/TimeTracking/TimeEntryServiceTests.cs` with the `ListByLocalDayAsync` cases only (Edit/Delete coverage comes in US3). Cover: returns entries inside the day-window; excludes soft-deleted; orders by `StartedAt` desc; unknown timeZone throws `ValidationException`. ≥ 5 test cases. Other US1 cases for Create are in US2.

- [ ] T109 [P] [US1] Create `tests/TrackFlow.API.Tests/TimeTracking/TimeEntryEndpointsTests.cs` with the `GET /time-entries` cases (the POST/PATCH/DELETE tests are added in US2/US3). Cover: returns user's entries for today only; cross-user isolation; rejects bad timeZone with 400; rejects malformed `localDate` with 400. ≥ 5 test cases.

### 3C — Backend: InsightsTodayQuery

- [ ] T110 [US1] Replace `src/TrackFlow.Infrastructure/TimeTracking/Queries/InsightsTodayQuery.cs` with the full implementation. Reference: R-010, data-model §6 (insights row). The query computes `totalSeconds`, `billableSeconds`, `nonBillableSeconds` from the day's `TimeEntries`, adds the running active timer's contribution via `EF.Functions.DateDiffSecond(activeTimer.StartedAt, clock.UtcNow)` (when present and billable for the billable bucket; always for `totalSeconds`), and `estimatedEarnings = sum(entry.Earnings) + activeTimerEstimate`. Sets `ActiveTimerIncluded` accordingly. `Currency = "USD"`. Uses ONE round-trip — either via a `GroupBy(_ => 1).Select(g => new InsightsSummaryDto { ... })` plus an inner `db.ActiveTimers.Where(...).Select(...).FirstOrDefault()` sub-query inside the projection, OR via two parallel `IQueryable` reads merged in C# (only if EF Core's translator complains). Acceptance: zero post-materialization mapping; the response payload matches `contracts/insights.yaml` exactly.

- [ ] T111 [P] [US1] Create `tests/TrackFlow.Application.Tests/TimeTracking/InsightsQueryTests.cs`. Use a fake `IClock` and a stub repository OR mount the query against an in-memory test DB seeded with known entries. Cover: zero entries → zero values; mixed billable / non-billable; active timer contribution included when billable; ratio computation. ≥ 6 test cases.

- [ ] T112 [P] [US1] Add insights-specific cases to `tests/TrackFlow.API.Tests/TimeTracking/InsightsEndpointTests.cs` (new file). 401 unauthenticated; cross-user isolation; ratio == 0 when total == 0; correct currency. ≥ 4 test cases.

### 3D — Frontend wiring: live data flow

- [ ] T113 [US1] In `frontend/src/pages/time-tracker/TimeTrackerPage.tsx`, wire the `onTimerStart`, `onTimerStop`, `onTimerUpdate` callbacks to the mutation hooks (already partially wired in T097). Ensure the `useActiveTimer` hook's 1-second tick is mounted while a timer is active and that `elapsedSeconds` flows into the `<TimerPanel>` props. Confirm reload preserves the timer (server is the source of truth).

- [ ] T114 [P] [US1] Add `__tests__/pages/time-tracker/TimeTrackerPage.us1.test.tsx`. Cover: clicking Start invokes `startTimer.mutate(...)`; the panel toggles to a running display; clicking Stop invokes `stopTimer.mutate()`; after a stop, the new entry appears in the timeline (via mocked refetch). Use a mocked QueryClient with `mockResolvedValueOnce` sequences for the relevant queries.

- [ ] T115 [P] [US1] End-to-end smoke: in `quickstart.md §4` steps 3–4, exercise the full Start → Stop flow against the real backend. Document the result of the manual run in the implementer's commit message; this is not a code task but a verification gate before closing the US1 phase.

**Checkpoint**: US1 is complete. The live timer flow works end-to-end. The product is already demoable as an MVP at this point — every other story is additive.

---

## Phase 4: User Story 2 — Log a past block of time as a manual entry (Priority: P2)

**Goal**: Add `POST /time-entries` with overlap detection (FR-011) and snapshot rate (R-011).

**Independent Test**: Open "Add entry" on the timeline, fill a valid interval for today, save, see the new entry. Submit an overlapping interval → 409 with conflict message; entry not saved.

### 4A — Backend

- [ ] T116 [US2] Create `src/TrackFlow.Application/TimeTracking/Validators/CreateTimeEntryValidator.cs`. FluentValidation for `CreateTimeEntryRequest`. Rules: `EndedAt > StartedAt`; description length `<= 2000`; if `IsBillable` then `(HourlyRate ?? snapshot from project)` must be `>= 0`. Register in `AddApplicationServices`.

- [ ] T117 [US2] In `src/TrackFlow.Application/TimeTracking/TimeEntryService.cs`, replace the `CreateManualAsync` stub with the real implementation. Behavior:
  1. Resolve the snapshot rate: if `req.HourlyRate` provided, use it; else if `req.IsBillable && req.ProjectId != null`, load the project and use its `DefaultHourlyRate`; else `null` (and reject if `IsBillable` is true).
  2. Build `TimeRange` (throws on `EndedAt <= StartedAt`).
  3. Call `EntryOverlapDetector.CheckAsync(userId, range, excludeId: null, ct)`. On `OverlapsEntry` or `OverlapsTimer`, throw a typed `OverlapException` carrying the kind.
  4. Call `TimeEntry.CreateManual(...)`. Add, save, project to DTO, return.
  Acceptance: behavior matches FR-008 + FR-011; rate snapshot follows R-011.

- [ ] T118 [US2] In `src/TrackFlow.API/Controllers/TimeEntriesController.cs`, add the `POST /` action. Reads `CreateTimeEntryRequest` body; calls `ITimeEntryService.CreateManualAsync`; returns 201 with `Location: /api/v1/time-entries/{id}` and the DTO; maps `OverlapException` to 409 + `ProblemDetails` (`errors.interval = ["overlaps entry {id}" | "overlaps the running timer"]`); maps `ValidationException` to 400.

- [ ] T119 [P] [US2] Add cases to `tests/TrackFlow.Application.Tests/TimeTracking/TimeEntryServiceTests.cs`: `CreateManualAsync` happy path billable + rate snapshot from project; billable without rate and without project → 400; overlapping entry → `OverlapException`; overlapping with active timer → `OverlapException`; `EndedAt <= StartedAt` → `DomainException` (wrapped in 400). ≥ 5 new test cases.

- [ ] T120 [P] [US2] Create `tests/TrackFlow.Application.Tests/TimeTracking/EntryOverlapDetectorTests.cs`. Pure unit tests against mocked repositories. Cover: no overlap; entry overlap; timer overlap; `excludeEntryId` skips the self entry when editing. ≥ 6 test cases.

- [ ] T121 [P] [US2] Add cases to `tests/TrackFlow.API.Tests/TimeTracking/TimeEntryEndpointsTests.cs` for `POST /time-entries`: 201 happy path; 409 on overlap; 400 on validation failures; cross-user isolation; rate snapshot persistence (read back the entry, confirm `hourlyRate` matches the project's rate at create time). ≥ 6 new test cases.

### 4B — Frontend

- [ ] T122 [US2] Create `frontend/src/hooks/useTimeEntryMutations.ts`. Exports `useCreateEntry`, `useUpdateEntry`, `useDeleteEntry`. Each `useMutation` with the invalidation set from R-014. Pattern (for `useCreateEntry`):

  ```ts
  onSuccess: () => {
    qc.invalidateQueries({ queryKey: ['timeline'] })
    qc.invalidateQueries({ queryKey: ['insights'] })
    qc.invalidateQueries({ queryKey: ['gaps'] })
    qc.invalidateQueries({ queryKey: ['timesheet'] })
  }
  ```

- [ ] T123 [US2] Wire the `onAddEntry` / `onEntryCreate` callback prop on `<TimeTracker>` in `TimeTrackerPage.tsx` to `useCreateEntry().mutate`. Render the manual-entry form via the locked `ActivityTimeline`'s built-in "Add entry" affordance (if it exposes one) or inline the form inside `TimeTrackerPage` if the locked composite expects the parent to host it (consult `product-plan/sections/time-tracker/components/ActivityTimeline.tsx`). Use the form library-free pattern from R-008 (Shell). On 409, surface the server's `errors.interval` message inline below the form.

- [ ] T124 [P] [US2] Add tests in `frontend/src/__tests__/pages/time-tracker/TimeTrackerPage.us2.test.tsx`: form opens, submit happy path mutates and refetches the timeline, submit overlapping interval shows the 409 inline error and does not invalidate the timeline cache. ≥ 4 test cases.

**Checkpoint**: US2 complete. Users can manual-log past work; overlap protection enforced.

---

## Phase 5: User Story 3 — Edit and delete completed entries inline (Priority: P2)

**Goal**: Add `PATCH /time-entries/{id}` and `DELETE /time-entries/{id}`. Edit re-runs the overlap detector with `excludeEntryId = id`. Delete is soft-delete.

**Independent Test**: Click the description on a timeline row → edits in place → saves; the new value is shown. Delete via row menu → confirmation → entry disappears.

### 5A — Backend

- [ ] T125 [US3] Create `src/TrackFlow.Application/TimeTracking/Validators/UpdateTimeEntryValidator.cs`. Optional fields; if both `StartedAt` and `EndedAt` present, validate `EndedAt > StartedAt`. Register.

- [ ] T126 [US3] In `src/TrackFlow.Application/TimeTracking/TimeEntryService.cs`, implement `EditAsync` and `SoftDeleteAsync`. `EditAsync` loads the entity, applies a merged `TimeRange` (if both bounds supplied) or keeps the existing one (if only description / project / etc. changed), runs `EntryOverlapDetector` with `excludeEntryId = entry.Id`, calls `entry.Edit(...)`, saves, returns the freshly projected DTO. `SoftDeleteAsync` loads and calls `entry.SoftDelete(clock)`, saves; 404 if the entry is already soft-deleted or doesn't belong to the user.

- [ ] T127 [US3] In `src/TrackFlow.API/Controllers/TimeEntriesController.cs`, add the `PATCH /{id}` and `DELETE /{id}` actions per `contracts/time-entries.yaml`. PATCH returns 200 + DTO; 409 on overlap; 404 if not found. DELETE returns 204; 404 if not found.

- [ ] T128 [P] [US3] Add cases to `TimeEntryServiceTests.cs`: `EditAsync` description change preserves interval; `EditAsync` interval change runs overlap detector with self-exclude; `EditAsync` rate change recomputes earnings; `SoftDeleteAsync` is idempotent and 404s cross-user. ≥ 5 new test cases.

- [ ] T129 [P] [US3] Add cases to `TimeEntryEndpointsTests.cs` for PATCH + DELETE. ≥ 6 new test cases.

### 5B — Frontend

- [ ] T130 [US3] Wire the `onEntryUpdate` and `onEntryDelete` callback props on `<TimeTracker>` in `TimeTrackerPage.tsx` to `useUpdateEntry` and `useDeleteEntry`. The locked `TimeEntryRow` component ships with the inline-edit and action-menu UI — just supply the callback. Implement the delete confirmation as a small inline `<dialog>` element OR colocated `<div role="alertdialog">` (consult what the locked component expects — if it has its own confirmation built in, just supply `onConfirm`).

- [ ] T131 [P] [US3] Add tests in `TimeTrackerPage.us3.test.tsx`: inline edit description triggers update + refetch; blur-without-change does NOT trigger update (FR-009 AC3); delete with confirmation triggers delete + refetch; overlap on edit shows server error. ≥ 5 test cases.

**Checkpoint**: US3 complete. The full entry CRUD is live.

---

## Phase 6: User Story 4 — Act on a detected untracked-time gap (Priority: P3)

**Goal**: Replace the `GapsTodayQuery` stub with the real derivation; add the dismiss endpoint; wire the frontend gap card.

**Independent Test**: Generate two entries on today separated by > 15 min — a gap card appears. Click "Log this time" — new entry created at the gap's bounds. Generate another gap — dismiss → reload → still dismissed.

### 6A — Backend

- [ ] T132 [US4] Replace `src/TrackFlow.Infrastructure/TimeTracking/Queries/GapsTodayQuery.cs` with the real implementation. Reference: R-009, data-model §6 (gaps row). Steps:
  1. Compute `fromUtc`/`toUtc` from `timeZoneId` and `clock.UtcNow`.
  2. `var entries = await db.TimeEntries.Where(today-window, !IsDeleted).OrderBy(StartedAt).Select(t => new { t.Id, t.Range.StartedAt, t.Range.EndedAt }).ToListAsync(ct)`. (This is allowed under Constitution IV because the next step still produces a DTO via projection.)
  3. `var activeTimer = await db.ActiveTimers.Where(IsActive).Select(t => new { t.StartedAt }).FirstOrDefaultAsync(ct)`.
  4. In C#, walk the ordered list and emit `GapCandidate`s where the gap between adjacent entries exceeds 15 minutes (or between the last entry and `clock.UtcNow` when no active timer).
  5. For each candidate, compute `GapKey = SHA256.HashData(...).ToHex()` over the bytes of `afterEntryId|beforeEntryId|startedAtUtcSecond|endedAtUtcSecond`.
  6. Load `existingDismissals = await db.GapDismissals.Where(UserId == u && LocalDate == today).Select(d => d.GapKey).ToListAsync(ct)`.
  7. Filter out candidates whose `GapKey` is in `existingDismissals`.
  8. Return `IReadOnlyList<GapSuggestionDto>`.
  
  Add an extension method `BytesToHex(this byte[] bytes)` if Foundation doesn't already provide one.

- [ ] T133 [US4] Implement `GapsQuery.DismissAsync` in `src/TrackFlow.Application/TimeTracking/GapsQuery.cs` (or wherever the interface implementation lives — keep it consistent with T040/T063 placement). Validate `gapKey.Length == 64`. Compute `localDate` from `timeZoneId`. Call `IGapDismissalRepository.AddAsync(GapDismissal.Create(userId, gapKey, localDate, clock), ct)` — note T062's idempotency: re-dismiss is a no-op.

- [ ] T134 [US4] Update `src/TrackFlow.API/Controllers/GapsController.cs` if needed — the wiring from T071 already calls the interface, so this is just verification. The dismiss endpoint should also accept the `timeZone` query parameter (already in the contract). Acceptance: 204 on successful dismiss; idempotent (second dismiss also 204); 400 on malformed gapKey or unknown timeZone.

- [ ] T135 [P] [US4] Create `tests/TrackFlow.Application.Tests/TimeTracking/GapsQueryTests.cs`. Mock repositories. Cover: > 15 min gap surfaces; exactly 15 min does NOT surface; dismissed gap is filtered; dismissal does not survive to next local day (seed dismissal with yesterday's LocalDate → gap re-surfaces). ≥ 6 test cases.

- [ ] T136 [P] [US4] Create `tests/TrackFlow.API.Tests/TimeTracking/GapsEndpointTests.cs`. Cover: GET returns suggestions ordered by `startedAt`; dismiss → next GET excludes it; 400 on malformed gapKey. ≥ 5 test cases.

### 6B — Frontend

- [ ] T137 [US4] Add `useDismissGap` to `frontend/src/hooks/useTimeEntryMutations.ts` (or create a new `useGapMutations.ts` if the file is getting long). Invalidates `['gaps']`.

- [ ] T138 [US4] Wire the `onGapLog` callback in `TimeTrackerPage.tsx` to a small helper that converts the `GapSuggestion` into the manual-entry form's pre-filled state, then opens the form (or calls `useCreateEntry` directly with the gap's bounds + the user-confirmed description). Wire `onGapDismiss` to `useDismissGap`.

- [ ] T139 [P] [US4] Add tests in `TimeTrackerPage.us4.test.tsx`: gap card renders; log creates an entry at the gap's bounds; dismiss removes the card and persists across reload. ≥ 4 test cases.

**Checkpoint**: US4 complete.

---

## Phase 7: User Story 5 — Weekly timesheet bulk entry (Priority: P3)

**Goal**: Replace the `TimesheetWeekQuery` stub with the real derivation; add the `PATCH /timesheet/cell` transactional endpoint (Q3); wire the Timesheet tab and the confirmation dialog.

**Independent Test**: Open Timesheet tab → edit a cell from 1.5 to 2.0 → silently saves. Edit a cell whose underlying day has 3 entries → confirmation dialog → confirm → cell saves and timeline reflects one merged entry.

### 7A — Backend

- [ ] T140 [US5] Replace `src/TrackFlow.Infrastructure/TimeTracking/Queries/TimesheetWeekQuery.cs` with the real implementation. Reference: data-model §6 (timesheet row), `contracts/time-zone.md` per-day attribution. Steps:
  1. Compute the week's UTC bounds.
  2. Project entries via `db.TimeEntries.Where(week-window, !IsDeleted).GroupBy(t => new { t.ProjectId, t.ProjectTaskId }).Select(g => new TimesheetRowDto(...))`. Inside the projection compute `Hours` as a 7-element array via 7 sub-aggregations of `EF.Functions.DateDiffSecond(...)` clamped to each day's UTC bounds (per `time-zone.md`).
  3. Return `TimesheetWeekDto(WeekStarting = weekStartingLocalDate, Days = ["Mon",...,"Sun"], Rows = rows)`.

  If the EF Core translator complains about the clamped 7-sub-aggregation projection, fall back to: project the raw entries to `{StartedAt, EndedAt, IsBillable, ProjectId, ProjectTaskId, ProjectName, ProjectColor, TaskName}` with `Select(...)` (still a projection — does NOT materialize entity objects), then build the 7-element hours array in C# inside the same `.Select(...)`'s closure — but this is a fallback. The preferred form is fully inside the LINQ projection. Acceptance: zero post-materialization mapping of `TimeEntry` entity objects.

- [ ] T141 [US5] Create `src/TrackFlow.Application/TimeTracking/Validators/UpdateTimesheetCellValidator.cs`. Validate `HoursValue >= 0`, `multipleOf 0.25` (round in the service, but reject patently bad values like negative), `LocalDate` parses, `TimeZone` resolves. Register.

- [ ] T142 [US5] Implement `TimesheetService.UpdateCellAsync` in `src/TrackFlow.Application/TimeTracking/TimesheetService.cs`. Reference: R-007, R-012, `contracts/timesheet.yaml`. Steps:
  1. Normalize `hoursValue` to nearest 0.25: `hoursValue = Math.Round(req.HoursValue * 4m, MidpointRounding.AwayFromZero) / 4m`.
  2. Compute UTC `[from, to)` window for the cell's local day in the requested `timeZone`.
  3. Begin `READ COMMITTED` transaction (or just rely on EF Core's default).
  4. Load candidate entries: `db.TimeEntries.Where(UserId == u && ProjectId == req.ProjectId && (ProjectTaskId == req.TaskId) && !IsDeleted && Range.StartedAt >= fromUtc && Range.StartedAt < toUtc).ToListAsync(ct)`.
  5. If `candidates.Count >= 2 && req.ConfirmedReplacementCount != candidates.Count`, throw `ConfirmationRequiredException(candidates.Count)`.
  6. Soft-delete each candidate (`entry.SoftDelete(clock)`).
  7. If `hoursValue > 0`: build `startedAtLocal = localDate + 09:00`, `endedAtLocal = startedAtLocal + hoursValue h`; convert both to UTC; load the project for the rate snapshot; build description per FR-026 (concatenation when `N >= 2`, verbatim original when `N == 1`); build `TimeEntry.CreateManual(...)`; add.
  8. Save, commit, return `UpdateTimesheetCellResult(newEntryId, hoursValue, replacedEntryIds)`.

- [ ] T143 [US5] Implement `TimesheetService.ReadWeekAsync` in `src/TrackFlow.Application/TimeTracking/TimesheetService.cs`. Delegates to `ITimesheetWeekQuery` (a new query interface in Application; the implementation T140 lives in Infrastructure). Verify that `weekStarting` is a Monday in the requested zone (reject 400 otherwise).

- [ ] T144 [US5] In `src/TrackFlow.API/Controllers/TimesheetController.cs`, replace the PATCH stub with the real action. Map `ConfirmationRequiredException` to 409 + `ProblemDetails { errors = { ["confirmationRequired"] = [count.ToString()] } }`. Map `ValidationException` to 400. Map `NotFoundException` (unknown project/task) to 404.

- [ ] T145 [P] [US5] Create `tests/TrackFlow.Application.Tests/TimeTracking/TimesheetServiceTests.cs`. Cover: `ReadWeekAsync` returns the Days array; `UpdateCellAsync` single-entry replacement saves silently; multi-entry replacement without `ConfirmedReplacementCount` throws `ConfirmationRequiredException`; multi-entry replacement WITH correct count saves; `hoursValue=0` clears the cell (no new entry); quarter-hour rounding (`0.1 → 0.0`, `0.13 → 0.25`). ≥ 8 test cases.

- [ ] T146 [P] [US5] Create `tests/TrackFlow.API.Tests/TimeTracking/TimesheetEndpointTests.cs`. Integration tests against real DB. Cover: GET returns the week shape; PATCH single-entry happy path; PATCH multi-entry without confirmation → 409 with `errors.confirmationRequired = [3]`; re-PATCH with `confirmedReplacementCount: 3` succeeds and soft-deletes the 3 originals (verify by SELECTing `WHERE IsDeleted = 1`); PATCH with `hoursValue: 0` clears the cell. ≥ 7 test cases.

### 7B — Frontend

- [ ] T147 [US5] Create `frontend/src/pages/time-tracker/ConfirmCellReplaceDialog.tsx`. A small dialog using locked tokens. Props: `{ isOpen: boolean; candidateCount: number; onConfirm: () => void; onCancel: () => void }`. Renders `"This will replace {candidateCount} existing entries. Continue?"` with two buttons. Accessibility: `role="alertdialog"`, focus trap on open, Escape closes. Add `__tests__/pages/time-tracker/ConfirmCellReplaceDialog.test.tsx` covering open, confirm, cancel, escape.

- [ ] T148 [US5] Create `useTimesheetMutations` (in `frontend/src/hooks/useTimesheetMutations.ts`). Exports `useUpdateCell`. Two-stage call: first attempt without `confirmedReplacementCount`; on 409 with `errors.confirmationRequired`, open the dialog (lift the count and resolve via a callback), then re-call the mutation with the confirmed count. Invalidation set per R-014.

- [ ] T149 [US5] Wire the `onTimesheetCellUpdate` callback prop on `<TimeTracker>` in `TimeTrackerPage.tsx` to `useUpdateCell`. The locked `TimesheetView` component invokes this callback with `(rowIndex, dayIndex, hours)` — translate to `{ projectId, taskId, localDate, timeZone, hoursValue }` using the data already in the rendered `timesheetWeek`. Render the `ConfirmCellReplaceDialog` controlled by `useUpdateCell`'s internal state.

- [ ] T150 [US5] Update the tab-view URL preservation per FR-022. In `TimeTrackerPage.tsx`, read/write `?view=tracker|timesheet` via `useSearchParams` from `react-router-dom`. Reflect the tab control's state through that query parameter; reloading the page restores the chosen view.

- [ ] T151 [P] [US5] Add tests in `TimeTrackerPage.us5.test.tsx`: tab switch updates the URL; cell edit single-entry saves silently; cell edit multi-entry shows the confirmation dialog; confirm re-fires the mutation with the count; cancel does NOT fire. ≥ 5 test cases.

**Checkpoint**: US5 complete. All five user stories are live.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Contract enforcement, security checks, a11y CI extension, demo verification, docs.

- [ ] T152 [P] Create `tests/TrackFlow.API.Tests/TimeTracking/ContractShapeTests.cs`. Reference: SC-011. For every endpoint introduced in this spec, hit it with seeded data, deserialize the response into a `JsonElement`, and assert that the property names + types match `product-plan/sections/time-tracker/types.ts`. Strategy: maintain a small `Dictionary<string, JsonValueKind>` per `types.ts` shape (e.g., `TimeEntry → {"id":String,"startedAt":String,...}`), iterate the response object's properties, assert presence and value kind. Cover at minimum: `GET /timer`, `GET /time-entries`, `POST /time-entries`, `POST /timer/start`, `POST /timer/stop`, `GET /projects`, `GET /insights/today`, `GET /gaps/today`, `GET /timesheet`, `PATCH /timesheet/cell`.

- [ ] T153 [P] Create `tests/TrackFlow.API.Tests/TimeTracking/AuthScopeTests.cs`. Reference: FR-032. For every endpoint, assert: 401 without `Authorization` header; 401 with malformed token; 401 with expired token; cross-user reads return 404 (NOT 403); writes against another user's resource return 404. ≥ one assertion per endpoint × ≥ 4 conditions ≈ 40 assertions across the file, organized as `[Theory]` with `MemberData`.

- [ ] T154 [P] Extend `frontend/src/__tests__/a11y/timeTrackerScreens.axe.test.tsx`. Render every dialog/modal in its open state: `ManageProjectsModal` (empty + with 3 projects + add-task open), `ConfirmCellReplaceDialog` (with N=3), the manual-entry form (open), the delete-confirmation dialog. Assert `toHaveNoViolations` on each. Reference: SC-013.

- [ ] T155 [P] Add a 360px viewport snapshot test in `frontend/src/__tests__/a11y/responsive360.test.tsx`. Use `window.matchMedia` polyfill or directly set `window.innerWidth = 360` in jsdom; render `TimeTrackerPage` and `ManageProjectsModal`; assert that `document.body.scrollWidth <= 360`. Reference: spec.md Edge case "viewport width".

- [ ] T156 Run the full `quickstart.md §4` 11-step demo against a fresh dev DB and a fresh signed-in account. Document the result in the commit message. Capture screenshots only if a step surfaces unexpected UI; otherwise a textual pass/fail per step is sufficient.

- [ ] T157 Append a `## 2026-05-15 — Spec 002 — Time Tracker` entry to `CHANGELOG.md` summarizing: 7 new endpoints, 5 new entities, the lightweight project management surface, the Q3 timesheet replace-with-single-bucket transaction, contract / a11y / auth-scope test suites. Reference Constitution Workflow "Maintain a CHANGELOG.md".

- [ ] T158 Update `ROADMAP.md`: change Spec 002 — Time Tracker status from "☐ Not Started" to "✅ Complete".

- [ ] T159 [P] Run `dotnet test` and `cd frontend && npm test` one final time from a clean state. Acceptance: both report 0 failures, 0 skips, and the a11y suite reports zero violations.

- [ ] T160 Commit-log audit. Run `git log --oneline 003-time-tracker` and confirm every commit follows the `[T###] description` format and that the count matches the number of completed tasks. Cherry-pick a fix or amend only if a commit deviates from the format.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1 (Setup)**: No dependencies. Start immediately. T001–T006 can mostly run in parallel.
- **Phase 2 (Foundational)**: Depends on Setup. Within Foundational, the dependency order is:
  1. Value objects (T007–T010) and Domain abstractions (T011–T016) — no cross-deps, all parallel.
  2. Domain entities (T017–T021) — depend on value objects and abstractions.
  3. Domain entity tests (T022–T025) — depend on the matching entity.
  4. Application DTOs (T026–T032) — depend on Domain types.
  5. Application stubs + Project services (T033–T048) — depend on DTOs.
  6. Overlap detector (T049) — depends on repositories' interfaces.
  7. EF configurations + migration + apply (T050–T057) — sequential within the migration; configurations can be parallel.
  8. Repositories (T058–T062) — depend on configurations and the entity types.
  9. Query stubs (T063–T065) — depend on DTOs and DbContext.
  10. DI wiring (T066–T067) — depends on services + repositories existing.
  11. API stub controllers (T068–T072) — depend on Application interfaces.
  12. Projects/ProjectTasks controllers + integration tests (T073–T077) — depend on the migration applied.
  13. Frontend QueryClient + lib + clients + hooks + page (T078–T101) — backend stubs must be reachable so the page mounts without errors.
- **Phase 3+ (User Stories)**: All depend on Phase 2 completion. Within each story, backend first → frontend wiring → integration tests.
- **Phase 8 (Polish)**: Depends on whichever user stories you've shipped. Some polish tasks can run earlier (e.g., T152 contract shape tests can grow incrementally per story).

### User Story Dependencies

- **US1 (P1)**: Can start the moment Phase 2 is complete. Independent.
- **US2 (P2)**: Can start after Phase 2. Independent of US1 (the manual-entry endpoint does not depend on the timer endpoint), but in practice you've usually demoed US1 by the time you start US2.
- **US3 (P2)**: Depends on US2's request shape (uses the same `UpdateTimeEntryRequest`). Practically: do US2 first.
- **US4 (P3)**: Depends on US2 + US3 only for the demo (gaps need real entries to derive between). The backend gap query is independent.
- **US5 (P3)**: Independent of US4. Depends on the projects/tasks foundation from Phase 2.

### Within Each User Story

- Backend service tests run alongside service implementation (Constitution VI mandates them).
- Backend API integration tests run after the controller is wired.
- Frontend hooks and page wiring follow once the endpoint returns real data.

### Parallel Opportunities

- All `[P]` tasks in Phase 2 sub-sections marked "all parallel" can be done concurrently.
- Within US1: T102 + T106 + T110 touch different files and can be parallel; their unit tests (T104, T108, T111) can be parallel too.
- Across US2/US3/US5: a team of 2–3 LLMs can take one story each after Phase 2.
- Polish tasks (T152–T155, T157, T159) all touch different files and parallelize.

---

## Parallel Example: Phase 2 — Domain Layer

```bash
# Launch all Domain value objects + tests together (T007–T010):
Task: "Create src/TrackFlow.Domain/ValueObjects/TimeRange.cs"
Task: "Create src/TrackFlow.Domain/ValueObjects/Money.cs"
Task: "Create tests/TrackFlow.Domain.Tests/ValueObjects/TimeRangeTests.cs"
Task: "Create tests/TrackFlow.Domain.Tests/ValueObjects/MoneyTests.cs"

# Launch all repository interface tasks together (T011–T015):
Task: "Create src/TrackFlow.Domain/Abstractions/ITimeEntryRepository.cs"
Task: "Create src/TrackFlow.Domain/Abstractions/IActiveTimerRepository.cs"
Task: "Create src/TrackFlow.Domain/Abstractions/IProjectRepository.cs"
Task: "Create src/TrackFlow.Domain/Abstractions/IProjectTaskRepository.cs"
Task: "Create src/TrackFlow.Domain/Abstractions/IGapDismissalRepository.cs"
```

## Parallel Example: User Story 1 backend

```bash
# After T102 (TimerService) is committed, these can go in parallel:
Task: "Replace InsightsTodayQuery stub with real implementation (T110)"
Task: "Replace TimeEntryService.ListByLocalDayAsync stub (T106)"
# And their tests:
Task: "Add TimerServiceTests cases (T104)"
Task: "Add InsightsQueryTests cases (T111)"
```

---

## Implementation Strategy

### MVP First (User Story 1 only)

1. Complete Phase 1: Setup (T001–T006) — 1 commit per task, ≈ 6 commits.
2. Complete Phase 2: Foundational (T007–T101) — ≈ 95 commits. Slow but unblocks everything.
3. Complete Phase 3: User Story 1 (T102–T115) — ≈ 14 commits. **STOP and VALIDATE** via the quickstart §4 steps 1–4.
4. The product is demoable as an MVP at this point: a user can sign in, create a project, run a live timer, and see the entry on the timeline with live insights.

### Incremental Delivery

After MVP:
- Add US2 (T116–T124) — entries get the manual-create path. Demo: quickstart §4 step 5.
- Add US3 (T125–T131) — entries get edit + delete. Demo: quickstart §4 step 6.
- Add US4 (T132–T139) — gap cards. Demo: quickstart §4 steps 7–8.
- Add US5 (T140–T151) — timesheet view. Demo: quickstart §4 step 9.
- Run polish (T152–T160) — close out the spec.

### Cheap-LLM Strategy

Every task in this file has:
- An **exact file path**.
- A **`Skeleton:` block** (when the file's structure is non-obvious) or an explicit reference to the section of `data-model.md` / `contracts/*` that defines its shape.
- An **`Acceptance:` block** (when the success criterion is non-obvious) with a concrete check the implementer can perform after writing the file.
- A **cross-reference to the FR / SC / R / Q tag** that justifies the work.

This means a small LLM can:
1. Read this tasks file and the named design documents.
2. Pick the next unchecked task.
3. Open the named file path and implement exactly what the Skeleton describes.
4. Run the named tests (or `dotnet build` for non-test tasks) to verify.
5. Commit and check the box.

It should **never** need to invent shapes, reach out to other parts of the codebase, or make architectural decisions — every decision is locked in `plan.md`, `research.md`, `data-model.md`, or `contracts/`.

---

## Notes

- `[P]` tasks = different files, no dependencies on incomplete tasks.
- `[Story]` label maps a task to a user story for traceability and demo gating.
- Each user story is independently completable and testable.
- Verify tests fail before implementing the under-test code (TDD discipline per Constitution VI).
- **One task = one commit**. Format: `[T###] short description` (Constitution Workflow).
- Stop at any `Checkpoint` to validate the story independently before moving on.
- Avoid: vague tasks, two tasks editing the same file in parallel, cross-story dependencies that break independence.
