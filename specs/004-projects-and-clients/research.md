# Phase 0 Research: Spec 003 — Projects and Clients

**Spec**: [spec.md](./spec.md) · **Plan**: [plan.md](./plan.md) · **Date**: 2026-05-18

Each item below is a research question raised by the Technical Context or the spec's clarifications. Items follow the `Decision / Rationale / Alternatives considered` format.

---

## R-001 — Storing `Budget` as a value object in EF Core

**Decision**: Map `Budget` as an `OwnsOne` value object on `Project` with two flat columns: `BudgetType` (`varchar(8)` enum: `time` / `money`) and `BudgetAmount` (`decimal(18,4)` NOT NULL, check constraint `> 0`). The C# `Budget` record is immutable; `Project.ChangeBudget(newBudget)` replaces it.

**Rationale**: Matches the existing `Money` / `Timestamps` / `TimeRange` `OwnsOne` pattern (Spec 002 §4 of data-model.md) — keeps the schema flat for SQL Server's optimizer while the Domain stays encapsulated. `Amount` is `decimal(18,4)` to match the same precision Spec 002 picked for `Money`, so the optimizer can re-use existing column-pair conventions. Enum-as-`varchar` keeps the column human-readable in ad-hoc SQL (R-014 same rationale).

**Alternatives considered**: A single `Budget` JSON column — rejected because the burn-bar computation does `loggedHours / Project.BudgetAmount` (or `loggedAmount / BudgetAmount`) inside the SQL projection, and `JSON_VALUE` indirections are harder to index. A separate `Budgets` table — rejected as 1:1 over-normalization with no querying benefit.

---

## R-002 — Storing `Project.TeamMembers` (List<string>)

**Decision**: Store `TeamMembers` as a single `nvarchar(max)` column `TeamMembersJson` on `Projects` using EF Core's value converter to `List<string>` (JSON-serialized via `System.Text.Json`). The Domain entity exposes `IReadOnlyList<string> TeamMembers`. Reads project the column into the wire `teamMembers: string[]` directly.

**Rationale**: `TeamMembers` is **only ever accessed in the context of its parent Project** (FR-014, FR-025). No query ever asks "which projects have Sarah Chen?" in this spec or any anticipated future spec — when Spec 006 introduces real users, the team-member list will be replaced with a `ProjectMembers` join table over `AspNetUsers` (that migration is a straight rename per the Q4 clarification rationale). A JSON column avoids a join table, a tracked `DbSet<ProjectTeamMember>`, and the extra round-trip on Project reads. The `ClearAssigneeByName` reconciliation in FR-025 operates on `ProjectTasks` rows directly (not on team-member rows) so a join table provides no benefit there either.

**Alternatives considered**: A `ProjectTeamMembers` join table — rejected (extra round-trip and migration churn for zero querying benefit at Phase 1). A comma-separated `nvarchar` — rejected because comma in a person's display name would break the round-trip.

---

## R-003 — Migration backfill for existing Spec 002 `Projects` (no `ClientId`)

**Decision**: The new migration `20260518_AddClientsAndProjectsExtensions` runs in this order inside `Up()`:

1. Create `Clients` table.
2. Add `ClientId uniqueidentifier NULL` on `Projects` (nullable initially).
3. **Data backfill** (raw SQL in `migrationBuilder.Sql(...)`):

   ```sql
   -- For every user that has at least one existing Project, create a "Personal" client.
   INSERT INTO Clients (Id, UserId, Name, Industry, Email, AvatarColor, CreatedAt, UpdatedAt, IsDeleted)
   SELECT NEWID(), P.UserId, N'Personal', N'Personal', N'', 'slate', SYSUTCDATETIME(), SYSUTCDATETIME(), 0
   FROM (SELECT DISTINCT UserId FROM Projects WHERE IsDeleted = 0) AS P;

   -- Link existing projects to that client.
   UPDATE P
   SET P.ClientId = C.Id
   FROM Projects P
   INNER JOIN Clients C ON C.UserId = P.UserId AND C.Name = N'Personal';
   ```

4. Add the remaining extended columns on `Projects` (`Description`, `Status` default `active`, `BudgetType` default `time`, `BudgetAmount` default `1`, `StartDate` default `SYSUTCDATETIME() at date`, `Deadline` default `DATEADD(day, 30, SYSUTCDATETIME())`, `TeamMembersJson` default `[]`, rename `Color` → `ColorAccent`).
5. `ALTER COLUMN Projects.ClientId uniqueidentifier NOT NULL` plus FK constraint.
6. Add the extended columns on `ProjectTasks` (`Type` default `category`, `Status` default `open`, `Assignee NULL`, `EstimatedHours NULL`, `DueDate NULL`).
7. Create `UserPreferences` table.

**Rationale**: No real users exist at this Phase 1 stage, but the backfill is **defensive** so any dev DB carrying Spec 002 seed data migrates cleanly without manual cleanup. The "Personal" client is a sentinel — its name + industry are unique-per-user when the user later creates a real "Personal" client (unlikely; FR-001 dedups case-folded names). If the dev cares, they can rename it after migrating. The migration's `Down()` mirrors the steps in reverse and drops the backfilled `Personal` clients; this is documented in the migration's comment block.

**Alternatives considered**: Drop & recreate `Projects` — rejected because EF Core migrations cannot losslessly recreate without losing the FK references from `TimeEntries` and `ActiveTimers`. Leave `ClientId` nullable forever — rejected (violates FR-010, weakens type safety, requires every read to handle the null case).

---

## R-004 — Renaming `Project.Color` → `Project.ColorAccent`

**Decision**: Use EF Core's `RenameColumn` in the migration to rename `Projects.Color` to `Projects.ColorAccent`. The C# property changes from `Color` to `ColorAccent`. The wire shape moves from Spec 002's `ProjectOption.color` (still required by `types.ts` of the time-tracker section) to Spec 003's `Project.colorAccent` (required by the projects-and-clients section's `types.ts`). The two surfaces project from the **same column** under different wire names.

**Rationale**: The locked `types.ts` files use different names for the same concept on different surfaces (the time-tracker surface calls it `color`, the projects-and-clients surface calls it `colorAccent`). Constitution V forbids inventing fields, so both wire names are honored by projecting from the renamed column. `RenameColumn` preserves data and is a single `sp_rename` round-trip on SQL Server.

**Alternatives considered**: Add a second `ColorAccent` column and dual-write — rejected as duplicated truth. Keep `Color` in C# and project under both wire names — rejected because the section's `types.ts` is canonical and the entity field should match the section vocabulary (we're now in the section that owns the broader concept).

---

## R-005 — Computing health indicators (`burnPercent`, `loggedHours`, `loggedAmount`, `billableHours`, `isOverBudget`, `daysUntilDeadline`)

**Decision**: Compute on every read inside the LINQ projection — no cached materialized columns, no triggers, no service-side memoization. The full per-client `Project[]` query (`ClientReadModel`) projects through:

```csharp
db.Projects
  .Where(p => p.ClientId == clientId && !p.IsDeleted)
  .Select(p => new ProjectDto {
      Id = p.Id, ClientId = p.ClientId, Name = p.Name, ...,
      LoggedHours = db.TimeEntries
          .Where(t => t.ProjectId == p.Id && !t.IsDeleted)
          .Sum(t => (decimal)EF.Functions.DateDiffSecond(t.Range.StartedAt, t.Range.EndedAt) / 3600m),
      LoggedAmount = db.TimeEntries
          .Where(t => t.ProjectId == p.Id && !t.IsDeleted && t.IsBillable)
          .Sum(t => ((decimal)EF.Functions.DateDiffSecond(t.Range.StartedAt, t.Range.EndedAt) / 3600m)
                    * (t.HourlyRate == null ? 0m : t.HourlyRate.Amount)),
      BillableHours = db.TimeEntries
          .Where(t => t.ProjectId == p.Id && !t.IsDeleted && t.IsBillable)
          .Sum(t => (decimal)EF.Functions.DateDiffSecond(t.Range.StartedAt, t.Range.EndedAt) / 3600m),
      Tasks = p.Tasks.Where(tk => !tk.IsDeleted).Select(tk => new TaskDto { ..., LoggedHours = db.TimeEntries.Where(te => te.ProjectTaskId == tk.Id && !te.IsDeleted).Sum(...) }).ToList(),
      Health = new HealthIndicatorsDto { ... } // computed from the same sums + p.Budget + p.Deadline
  });
```

EF Core translates each per-row sub-`Sum` into a correlated subquery. With the indexes from R-006, this remains a single round-trip per request. For SC-002's 200-project ceiling at ≤ ~10 projects per client, the per-client query touches ≤ ~10 correlated subqueries + ≤ ~50 task rows — well within the < 1 s budget.

**Rationale**: Materialized aggregates require trigger / update logic on every time-entry write, which violates the simplicity bias and forces Spec 002 to know about Spec 003 schema. Recomputing on read is correct by construction (FR-013 says "recomputed on every read"), simple to test (`SC-005`), and stays well inside SC-002's budget at Phase 1 scale. The same query is used for both the per-client section view and (with a smaller projection) the optimistic-update revalidation in TanStack Query.

**Alternatives considered**: Materialized columns on `Projects` (`LoggedHours`, `LoggedAmount`, …) — rejected (write-path coupling between specs, replication of source-of-truth). A summary table refreshed by a SQL Server scheduled job — rejected (eventual consistency violates FR-004 / SC-004's 2-second budget).

---

## R-006 — Indexing for the per-client `Project[] + tasks + health` read

**Decision**: Add two indexes in the new migration:

```sql
CREATE INDEX IX_Projects_Client_Status_Deadline
    ON Projects (ClientId, Status, Deadline)
    WHERE IsDeleted = 0;

CREATE INDEX IX_Clients_User_Name
    ON Clients (UserId, Name)
    WHERE IsDeleted = 0;
```

The existing Spec 002 indexes already cover the time-entry side:

- `IX_TimeEntries_User_Project_Started ON TimeEntries (UserId, ProjectId, StartedAt) WHERE IsDeleted = 0` covers the per-project `Sum(...)` correlated subquery from R-005.
- `IX_ProjectTasks_Project ON ProjectTasks (ProjectId) WHERE IsDeleted = 0` covers the per-project tasks fan-out.

**Rationale**: The two new composite indexes match the access patterns: (a) the `ClientDetail` Projects tab reads all of a client's non-deleted projects ordered by `Status` group then `Deadline` ascending (FR-042 / the index supports both filter and sort); (b) the left-panel client list filters by `UserId` and sorts/filters by `Name`. Both are covered by the index's leading columns. The filtered indexes ignore soft-deleted rows so the query optimizer skips them without an extra predicate.

**Alternatives considered**: A single `IX_Projects_Client` — rejected (sort would not be index-ordered, would require a sort operator). Full-text search index on `Clients.Name` — rejected (SC-003's 150 ms target at 50 clients is comfortably hit by a simple `LIKE 'foo%'` over a 50-row table; full-text adds operational cost for negligible benefit).

---

## R-007 — `UserPreferences` storage shape

**Decision**: A single-row-per-user table:

```sql
CREATE TABLE UserPreferences (
    UserId                  uniqueidentifier PRIMARY KEY REFERENCES AspNetUsers(Id),
    LastSelectedClientId    uniqueidentifier NULL REFERENCES Clients(Id) ON DELETE SET NULL,
    CreatedAt               datetimeoffset NOT NULL,
    UpdatedAt               datetimeoffset NOT NULL,
    IsDeleted               bit NOT NULL DEFAULT 0
);
```

`UserId` is the PK so reads are O(1). `ON DELETE SET NULL` ensures FR-005's "if that client no longer exists, the system selects the first client in the list or shows the empty state" stays trivially true at the DB level.

**Rationale**: Phase 1 has one preference field. A wider K/V or JSON shape would be over-engineering. Putting the preference server-side (vs. localStorage) satisfies Constitution VIII ("DTO shapes consumable by React Native without modification") so the same endpoint serves the future mobile app. `ON DELETE SET NULL` keeps the DB consistent without ServiceLevel reconciliation code (the `IsDeleted` soft-delete on `Clients` doesn't trigger the cascade, but `UserPreferencesService.Get` projects the `LastSelectedClient` only when `!Client.IsDeleted`, achieving the same outcome).

**Alternatives considered**: localStorage — rejected (web-only, violates Constitution VIII). A `JSON` blob column — rejected (no current need for K/V flexibility; trivial to migrate to JSON later if a preference proliferation happens).

---

## R-008 — "Show archived" toggle persistence

**Decision**: The toggle's value lives in the **URL query string** as `?showArchived=1` on the section route. The React page reads it from `useSearchParams()`; flipping the toggle writes back via `setSearchParams({ showArchived: '1' | '0' })`. This persists across reload, is shareable, and works on the React Native mobile target later (a route param maps to a navigation param).

**Rationale**: Spec doesn't require per-user persistence (it's a transient view filter). URL is the simplest place that survives reload, is deep-linkable, and stays out of the server-side preferences table (which we want to keep narrow per R-007). The Spec 002 `?weekStarting=…` query-param pattern is already established in the codebase.

**Alternatives considered**: A field on `UserPreferences` — rejected (over-persists a transient view toggle). `localStorage` — rejected (less robust to multi-tab use; not deep-linkable).

---

## R-009 — Client-list search debounce vs. throttle

**Decision**: Debounce **300 ms** on the search input. The fetch only fires when the user pauses typing for 300 ms; the response is then re-rendered. TanStack Query's `placeholderData: keepPreviousData` keeps the old list visible during the in-flight refetch so the UI doesn't flicker. The backend uses a `LIKE @term + '%'` ILIKE-equivalent on `Clients.Name` and `Clients.Industry` (the `IX_Clients_User_Name` from R-006 covers the prefix-match path; the industry contains-match falls back to a scan over the user's ≤ 50 clients per SC-002, well within SC-003's 150 ms budget).

**Rationale**: 300 ms is the Material Design / Apple HIG standard for a snappy-but-non-fluttery search experience. Throttle (`setInterval`) would either over-fire (energy waste) or under-fire (perceived latency); debounce is the right primitive for keystroke-driven filters. `keepPreviousData` is TanStack Query's idiomatic answer to UX flicker.

**Alternatives considered**: Client-side-only filter (fetch all clients once) — rejected because at the SC-002 ceiling of 50 clients it's borderline but at any reasonable growth (>200 clients) it becomes a bottleneck and the server-side filter is the same complexity to write. 150 ms debounce — rejected as too eager (typical 60 wpm typist hits an in-flight fetch every keystroke).

---

## R-010 — Updating Spec 002's `GET /api/v1/projects` picker projection

**Decision**: Extend the existing projection in `ProjectRepository.cs` to populate `client = p.Client.Name` (was `null` in Spec 002 per the documented forward-declaration). Add an optional query parameter `?includeInactive=true` that, when present, returns `Completed` and `Archived` projects in addition to `Active` / `On-Hold`. Default behavior (no parameter or `false`) returns only `Active` and `On-Hold` (FR-030). The grouping by client is performed **client-side** in the picker component (the API still returns a flat list ordered by `(clientName, projectName)` to keep the projection a single round-trip).

**Rationale**: The Spec 002 `projects.yaml` explicitly anticipated this evolution ("Spec 003 — Projects and Clients extends the same entities with `client` …; the surfaces introduced here MUST remain valid contracts after that extension"). The shape stays identical — `client` becomes non-null — so existing Spec 002 consumers (the timer panel) keep working. The `?includeInactive=true` opt-in preserves Q3's picker-only filtering semantics. Server-side `GroupBy` on the wire would require a different DTO shape; client-side grouping over a flat list is trivial and avoids re-shaping the contract.

**Alternatives considered**: A new endpoint (`GET /api/v1/picker/projects`) — rejected (two endpoints for one read shape). Returning a `Dictionary<string, ProjectOption[]>` grouped server-side — rejected (incompatible with the existing `ProjectOption[]` contract and harder to type in TS).

---

## R-011 — Cascade semantics for soft-deleting Client / Project / Task

**Decision**:

- **Client soft-delete**: Not exposed in this spec's UI (per the Assumptions section). The schema supports it via `IsDeleted = true`; an admin-side hard-delete or future trash-bin spec is out of scope. If a client *is* soft-deleted server-side (e.g., a future admin tool), its projects and tasks remain in their current state — they are simply filtered out of every list query that joins through `Clients.IsDeleted = 0`. `UserPreferences.LastSelectedClientId` is reconciled by the `UserPreferencesService.Get` projection (returns `null` when the joined client is soft-deleted).
- **Project soft-delete**: Already exists via Spec 002's `DELETE /api/v1/projects/{id}` endpoint. This spec keeps that endpoint (no new UI surface for it; the section uses `Archived` status instead). When a project is soft-deleted, its tasks are filtered out of all dropdowns (the existing Spec 002 behavior — `joins on !Project.IsDeleted`), and the `ClientReadModel` projection excludes it via `!p.IsDeleted`.
- **Task soft-delete**: Same — already exists via Spec 002's `DELETE /api/v1/tasks/{id}`. This spec keeps that endpoint without exposing it in the UI. Soft-deleted tasks are excluded from `ProjectDto.tasks[]` by the `tk => !tk.IsDeleted` filter inside the LINQ projection.

No cascade in the DB sense — soft-delete is a row-flip, not a delete. The reconciliation between parent and child happens at projection time.

**Rationale**: Soft-delete is a forward-compat schema concern (Constitution VIII) without a user-facing surface in Phase 1. Cascade-on-soft-delete logic would require either DB triggers (operational complexity, hidden behavior) or service-level cascades (extra writes, contention risk) for zero current benefit. Projection-time filtering is correct, cheap, and revisable.

**Alternatives considered**: Trigger-driven cascade — rejected (hidden behavior, test difficulty). Service-side cascade — rejected (extra round-trips, doesn't add safety because no UI exposes the soft-delete).

---

## R-012 — Inline-edit failure handling

**Decision**: Optimistic update with reconcile-on-error pattern, implemented in the TanStack Query mutation handlers:

1. `onMutate` snapshots the previous cached value and updates the cache optimistically.
2. On success, the response is cached (canonical state).
3. On error:
   - If `400` with field errors → roll back the cache to the snapshot AND surface the error message inline next to the offending field (the dialog or inline-edit field stays open / re-opens for re-edit with the bad value preserved per the Q5-recommendation-style UX).
   - If `5xx` → roll back the cache, surface a generic "Could not save — try again" toast.

The mutation handlers `invalidateQueries` for the affected resource on settle (always re-fetches the canonical state from the server, satisfying FR-050 "MUST reconcile with the server response").

**Rationale**: Optimistic-with-reconcile is the TanStack Query idiom and the standard SPA pattern that matches user expectations on a snappy SaaS app. Keeping the bad value in the field on a `400` lets the user fix the typo without re-typing everything; rolling back the *cache* (so the list view reflects truth) while keeping the *form* open is the standard trade-off.

**Alternatives considered**: Pessimistic (wait-for-server) — rejected (perceived latency on every keystroke-after-blur). Optimistic with no reconcile — rejected (drift risk; FR-050 forbids it).

---

## R-013 — Task `Assignee` reconciliation when a team member is removed from a project (FR-025)

**Decision**: Reconciliation happens **server-side** inside a single DbContext transaction in `ProjectService.SetTeamMembers(projectId, newMembers)`:

1. Load the project with its tasks.
2. Compute the removed set: `removed = oldTeamMembers \ newMembers` (case-sensitive, per FR-024).
3. For every task `tk` whose `Assignee ∈ removed`, call `tk.Assign(null, newMembers)` (the entity method's null branch always succeeds).
4. Update `project.TeamMembers = newMembers`.
5. `SaveChangesAsync()` — single transaction.

The Application service returns the list of reconciled task IDs in the response so the TanStack Query mutation handler can invalidate those task entries / project entries.

**Rationale**: Constitution VIII requires server-side authority; the reconciliation rule must hold even when the client misbehaves or when a future React Native client posts a malformed `setTeamMembers` request. Doing it in the same transaction guarantees no time window in which a task references a non-existent team member (FR-051 + Constitution II's invariants stay true between any two reads).

**Alternatives considered**: Client-side reconciliation followed by independent task PATCHes — rejected (race-condition window; violates "server is the source of truth"). DB trigger — rejected (hidden behavior, harder to test).

---

## R-014 — `Project.HourlyRate` field name and `Money` reuse

**Decision**: The Domain field on `Project` is named `HourlyRate` (a `Money?` value object, reusing the Spec 002 `Money` type). The migration **renames** the existing Spec 002 column `DefaultHourlyRateAmount` / `DefaultHourlyRateCurrency` to `HourlyRateAmount` / `HourlyRateCurrency`. The Spec 002 wire field `ProjectOption.defaultRate` still projects from the same column (just from a renamed C# property); the Spec 003 wire field `Project.hourlyRate` projects from the same column under the section's vocabulary.

**Rationale**: Per the spec discussion in the planning chat: the Spec 002 name `DefaultHourlyRate` and the Spec 003 name `HourlyRate` describe the same semantic value (the project's "default" rate for any time entry created against it; entries snapshot the rate at create time per FR-033 / Spec 002 FR-029). One column, two wire names per locked `types.ts`. Renaming the C# property aligns the Domain vocabulary with the broader section vocabulary now that Spec 003 owns the larger concept; the Spec 002 picker projection adapts by reading `p.HourlyRate.Amount` and outputting `defaultRate`.

**Alternatives considered**: Keep two separate columns (`DefaultHourlyRate` for Spec 002 + `HourlyRate` for Spec 003) — rejected (duplicate truth, drift risk). Keep the C# name as `DefaultHourlyRate` and project under both wire names — rejected (entity vocabulary drifts from the locked section's vocabulary; Constitution V's "source of truth" principle pulls the entity name toward the section that owns the broader concept).

---

## R-015 — Date-only fields (`StartDate`, `Deadline`, `DueDate`)

**Decision**: Stored as SQL Server `date` (no time portion). On the C# side: `DateOnly` (BCL since .NET 6, fully supported in EF Core 9). DTO serialization is the ISO-8601 date string `"2026-06-15"` (the default `System.Text.Json` serializer formats `DateOnly` as `yyyy-MM-dd` since .NET 8). The `daysUntilDeadline` computation in the LINQ projection uses `EF.Functions.DateDiffDay(<server today in user tz>, project.Deadline)`; the user's time zone is obtained from a per-request header (the same convention Spec 002 uses for week boundaries — see Spec 002 `time-zone.md`).

**Rationale**: `date` (no time, no offset) is the right SQL type for "deadline" / "start date" semantics; mixing a `datetimeoffset` would invite time-zone bugs on the date boundary. `DateOnly` is the BCL-native counterpart that EF Core 9 already understands.

**Alternatives considered**: Storing as `datetime2` at midnight UTC — rejected (re-introduces the time-zone boundary problem the Spec 002 research already addressed). Storing as ISO-8601 strings — rejected (sort-order is correct but inequality / DateDiff math is awkward).

---

## R-016 — Project status / task status / task type / budget type wire serialization

**Decision**: Enum-as-`varchar` storage + dashed-lowercase wire serialization, matching the locked `types.ts` literals:

- `ProjectStatus`: `Active | OnHold | Completed | Archived` on the C# side ⇒ `"active" | "on-hold" | "completed" | "archived"` on the wire.
- `TaskStatus`: `Open | InProgress | Done` ⇒ `"open" | "in-progress" | "done"`.
- `TaskType`: `Category | Deliverable` ⇒ `"category" | "deliverable"`.
- `BudgetType`: `Time | Money` ⇒ `"time" | "money"`.

Implemented via a `JsonConverter` per enum that emits the dashed-lowercase form (and parses both case-folded with and without dashes for robustness). The DB column stores the dashed-lowercase form to match the wire shape directly (no separate conversion at the projection boundary).

**Rationale**: Locked `types.ts` uses dashed-lowercase literals; Constitution V forbids divergence. Storing the wire form directly in the DB column means the LINQ projection is a straight column read with zero translation. The `JsonConverter` lives in a single `Domain.Enums.Conversion` namespace and is registered once in `Program.cs`.

**Alternatives considered**: Store as `tinyint` with a code lookup — rejected (less human-readable, requires an extra mapping table or a switch in the projection). Store and serialize as PascalCase — rejected (would diverge from `types.ts`).

---

## R-017 — `ColorAccent` palette and rotation policy

**Decision**: The palette is the same six-color set Spec 002 introduced: `violet, amber, emerald, sky, rose, slate`. The `IColorAccentAllocator.Allocate(IEnumerable<string> existingForClient)` strategy:

1. Build `available = palette \ existingForClient`.
2. If `available.Any()`: return the **first** in palette order (the deterministic rotation — predictable for tests).
3. Else (all six taken): return `palette[existingForClient.Count() % 6]` (round-robin fallback per FR-017).

The allocator is invoked **inside `ProjectService.Create`** with the *current* `Active` projects under that client (the spec says "another active project under the same client when an unused color is available"). On Recolor (PATCH with `colorAccent`), the chosen color is accepted verbatim with no re-rotation.

**Rationale**: Spec 002 already fixed the six-color palette as `Color` enum in the existing Project DDL (R-004); reusing the same six values means the column rename is the only DB change. Predictable rotation makes the test for FR-017 trivial. The "Active only" filter avoids forcing the rotation past completed/archived projects whose color the user no longer perceives in the section view.

**Alternatives considered**: Random pick from `available` — rejected (non-deterministic, harder to test). Hash-based pick from `(clientId, projectName)` — rejected (cute but produces user-visible collisions and hides allocation intent).

---

## R-018 — Client name uniqueness (case/whitespace-insensitive per user)

**Decision**: Application-layer check (`IClientRepository.NameExistsForUser(userId, candidate)`) using `Where(c => c.UserId == userId && !c.IsDeleted && EF.Functions.Collate(c.Name, "Latin1_General_CI_AS") == EF.Functions.Collate(candidate.Trim(), "Latin1_General_CI_AS"))`. The check is enforced in `ClientService.Create` and `ClientService.Update` (when name changes). The schema also carries a **filtered, case-insensitive unique index** for defense in depth:

```sql
CREATE UNIQUE INDEX UX_Clients_User_NameCi
    ON Clients (UserId, NameLower)
    WHERE IsDeleted = 0;
```

Where `NameLower` is a computed-and-persisted column: `LOWER(LTRIM(RTRIM(Name)))`. The index catches any race between two concurrent creates that both pass the application check; the API returns `409 Conflict` (mapped to a `ProblemDetails` with `errors.name = "Already exists"`).

**Rationale**: Application-layer check is the primary defense (fast, easy to test, easy to render the friendly error inline). The unique filtered index is the database-level guarantee that survives concurrent writes — typical "defense in depth" pattern for unique business fields. Using a computed persisted column rather than a function-based index keeps the index portable and the query optimizer happy.

**Alternatives considered**: Application check only — rejected (race window). DB constraint only — rejected (less ergonomic error UX). Case-insensitive collation on `Name` itself — rejected (changes the comparison semantics for every other operation on the column).

---

## R-019 — TanStack Query cache invalidation strategy (cross-spec)

**Decision**: This spec adds the following query keys and their invalidation graph:

```text
['clients']                       — left-panel list (FR-001..005)
['client', clientId]              — Overview tab (FR-041)
['clientProjects', clientId, showArchived]  — Projects tab (FR-042)
['clientTimeSummary', clientId]   — Time Logged tab (FR-043)
['userPreferences']               — last-selected client (FR-005)
```

Spec 002 already owns:

```text
['projectOptions']                — the timer/manual-entry picker
['timeline', localDate]           — today's entries
['timer']                         — active timer
['timesheet', weekStarting]
['insights', 'today']
['gaps', 'today']
```

The mutation invalidation graph:

- `createClient` / `updateClient` → invalidate `['clients']`, `['client', clientId]`.
- `createProject` → invalidate `['clientProjects', clientId, *]`, `['client', clientId]` (project count changes), `['clients']` (list shows project count chips), **and** `['projectOptions']` (Spec 002 picker — new active project must appear in the next picker open per FR-032).
- `updateProject` / `setStatus` / `recolor` → same as `createProject` plus `['timeline', *]` (entry rows render `project.name` / `project.color`).
- `createTask` / `updateTask` → invalidate `['clientProjects', clientId, *]`, `['projectOptions']` (task list inside `ProjectOption.tasks` changes per Spec 002), and `['timeline', *]`.
- `setUserPreferences.lastSelectedClientId` → invalidate `['userPreferences']` only.

When a time entry is created/updated/deleted in Spec 002, the existing Spec 002 invalidation graph extends to also invalidate `['clientProjects', *]`, `['clientTimeSummary', *]`, and `['client', *]` (FR-032 / FR-004) — this is the single edit needed on Spec 002's `useTimerMutations.ts` and `useEntryMutations.ts`.

**Rationale**: The cross-spec invalidation graph is the minimum needed to make FR-032's "consistent on the very next read" guarantee true at the UI layer. TanStack Query's `queryClient.invalidateQueries({ queryKey: [...] })` is the idiomatic primitive; the graph is encoded **only in the mutation hooks** (single source of truth) so future query consumers automatically benefit.

**Alternatives considered**: Refetch-everything on every mutation — rejected (wasteful, especially on the timeline / insights / timesheet queries that Spec 002 already optimized). Server-Sent-Events for push invalidation — rejected (out of Phase 1 scope; introduces a stateful connection).

---

## Summary

All NEEDS CLARIFICATION items from the Technical Context are resolved. The Q1–Q5 spec clarifications and these 19 research decisions together give the data model and contracts a single defensible answer for every field, every projection, every invalidation key, and every cross-spec extension point. Plan re-evaluation in `plan.md` Post-Design section confirms zero new Constitution violations introduced by this research pass.
