# Phase 1 Data Model: Spec 003 — Projects and Clients

**Spec**: [spec.md](./spec.md) · **Plan**: [plan.md](./plan.md) · **Research**: [research.md](./research.md) · **Date**: 2026-05-18

This spec **adds one new bounded surface (`Clients`)**, **extends two existing entities** (`Project`, `ProjectTask` from Spec 002), and **adds a tiny preferences entity** (`UserPreferences`). Every entity follows Constitution VIII — `Id` GUID, `Timestamps` (created + updated UTC, owned VO from Foundation), `IsDeleted` for soft-delete — and Constitution II — rich behavior on the entity, value objects for concepts.

```
ApplicationUser ─┬─< Client                  (0..*)
                 │     └─< Project           (1..*)  [Project moves from Spec 002 "free of client" to "always under a client" via R-003 backfill]
                 │             └─< ProjectTask  (0..*)
                 ├─< UserPreferences         (0..1; PK = UserId)
                 ├─< TimeEntry               (0..*; from Spec 002, references Project + ProjectTask by Id)
                 └─< ActiveTimer             (0..1; from Spec 002)
```

All cross-entity references are by `Id`. Renames and hourly-rate changes do not retroactively rewrite a `TimeEntry` (Spec 002 R-011 / FR-029, this spec's FR-033 / FR-034). Soft-deletes are projection-filtered, not cascaded (R-011).

---

## 1. Value objects

### 1.1 `Budget` — `TrackFlow.Domain.ValueObjects.Budget`

| Field    | Type         | Required | Notes                                                                       |
| -------- | ------------ | -------- | --------------------------------------------------------------------------- |
| `Type`   | `BudgetType` | yes      | Enum: `Time | Money`. Wire form: `"time" | "money"` (R-016).               |
| `Amount` | `decimal`    | yes      | Stored as `decimal(18,4)`. Hours when `Type=Time`; dollars when `Type=Money`. |

**Invariants** (constructor throws `DomainException` on violation):

- `Amount > 0` (strict — FR-016 / FR-010 require `amount > 0`).
- `Type` is a defined `BudgetType` value.

**Behavior**:

- `static Budget Hours(decimal amount) => new(BudgetType.Time, amount)`.
- `static Budget Money(decimal amount) => new(BudgetType.Money, amount)`.
- Immutable — `Project.ChangeBudget(newBudget)` replaces the value, never mutates it (FR-011 / spec edge case "Changing budget type or amount").

### 1.2 Re-used value objects

- **`Money`** (Spec 002): Used by `Project.HourlyRate`. Same `decimal(18,4)` + `char(3)` flattening; Phase 1 stores `USD` only.
- **`Timestamps`** (Foundation): Owned VO on every entity. `CreatedAt` and `UpdatedAt` are UTC.

---

## 2. Entities

### 2.1 `Client` — `TrackFlow.Domain.Clients.Client` *(new)*

A company or individual the user does work for. Entity, GUID PK, rich behavior.

| Field           | Type                        | Required | Notes                                                                       |
| --------------- | --------------------------- | -------- | --------------------------------------------------------------------------- |
| `Id`            | `Guid`                      | yes      | Server-generated at `Client.Create(...)`.                                   |
| `UserId`        | `Guid`                      | yes      | FK to `AspNetUsers.Id`. Indexed by `IX_Clients_User_Name` (R-006).          |
| `Name`          | `string` (nvarchar(120))    | yes      | 1–120 chars. Trimmed. Case-insensitive unique per user (R-018).             |
| `Industry`      | `string` (nvarchar(60))     | yes      | 1–60 chars. Trimmed.                                                        |
| `Email`         | `string` (nvarchar(254))    | yes      | Valid email format (FluentValidation).                                      |
| `Phone`         | `string` (nvarchar(40))     | no       | Free-form; no format validation beyond length (per Edge Cases).             |
| `Website`       | `string` (nvarchar(400))    | no       | When present, MUST be a valid absolute URL (FluentValidation).              |
| `Notes`         | `string` (nvarchar(2000))   | no       | Empty string when blank, never `null` on storage.                           |
| `AvatarColor`   | `string` (varchar(16))      | yes      | Enum constrained to the palette in R-017 (`violet, amber, emerald, sky, rose, slate`). Auto-assigned when omitted on create. |
| `Timestamps`    | `Timestamps` (owned)        | yes      | `CreatedAt`, `UpdatedAt` UTC.                                               |
| `IsDeleted`     | `bool`                      | yes      | Default `false`. Soft-delete flag.                                          |

**Invariants** (constructor enforces, behavior methods re-enforce):

- `UserId` non-empty.
- `Name` non-empty, trimmed, 1–120 chars.
- `Industry` non-empty, trimmed, 1–60 chars.
- `Email` non-empty and matches FluentValidation's email rules.
- `Website`, when non-empty, is a valid absolute URL.
- `AvatarColor` is in the allow-list.

**Behavior**:

- `static Client Create(Guid userId, string name, string industry, string email, string? phone, string? website, string? notes, string avatarColor, IClock clock)` — canonical create. Trims all strings.
- `void Rename(string newName, IClock clock)` — re-validates, bumps `UpdatedAt`.
- `void UpdateContact(string? newEmail, string? newPhone, string? newWebsite, string? newNotes, IClock clock)` — null-coalescing per-field update with re-validation; bumps `UpdatedAt`.
- `void SoftDelete(IClock clock)` — `IsDeleted = true`; bumps `UpdatedAt`. Idempotent. (Not exposed in this spec's UI; preserved for Constitution VIII and a future trash-bin spec.)

### 2.2 `Project` — `TrackFlow.Domain.Projects.Project` *(extended from Spec 002)*

A body of work delivered for a `Client`. Entity, GUID PK. Spec 002 introduced this entity with the minimal `(UserId, Name, Color, DefaultHourlyRate?)` surface; Spec 003 extends it to the full section shape and **renames `Color` → `ColorAccent`** (R-004) and **renames `DefaultHourlyRate` → `HourlyRate`** (R-014).

| Field              | Type                          | Required | Notes                                                                         |
| ------------------ | ----------------------------- | -------- | ----------------------------------------------------------------------------- |
| `Id`              | `Guid`                        | yes      | (existing)                                                                    |
| `UserId`          | `Guid`                        | yes      | (existing) FK to `AspNetUsers.Id`.                                            |
| `ClientId`        | `Guid`                        | yes      | **NEW** FK to `Clients.Id`. Backfilled from "Personal" client in R-003.       |
| `Name`            | `string` (nvarchar(120))      | yes      | (existing — column widened from 200 to 120 to match FR-010). Unique within `(UserId, ClientId, !IsDeleted)`. |
| `Description`     | `string` (nvarchar(2000))     | no       | **NEW**. Empty string when blank.                                             |
| `Status`          | `ProjectStatus` (varchar(16)) | yes      | **NEW**. Defaults to `Active`. Wire: `"active" | "on-hold" | "completed" | "archived"`. |
| `Budget`          | `Budget` (owned)              | yes      | **NEW**. Flattened columns `BudgetType varchar(8)`, `BudgetAmount decimal(18,4)`. |
| `HourlyRate`      | `Money?` (owned)              | no       | (existing renamed). Flattened `HourlyRateAmount decimal(18,4) NULL`, `HourlyRateCurrency char(3) NULL`. |
| `StartDate`       | `DateOnly`                    | yes      | **NEW**. SQL `date`.                                                          |
| `Deadline`        | `DateOnly`                    | yes      | **NEW**. SQL `date`. Must be `>= StartDate`.                                  |
| `TeamMembers`     | `IReadOnlyList<string>`       | yes      | **NEW**. Stored as JSON in `TeamMembersJson nvarchar(max)` (R-002). Default empty list. No duplicates within a project (FR-014). |
| `ColorAccent`     | `string` (varchar(16))        | yes      | (existing renamed from `Color`). Same palette.                                |
| `Timestamps`      | `Timestamps` (owned)          | yes      | (existing)                                                                    |
| `IsDeleted`       | `bool`                        | yes      | (existing) Default `false`.                                                   |

**Invariants** (constructor enforces, behavior methods re-enforce):

- `UserId`, `ClientId` non-empty.
- `Name` non-empty, 1–120 chars, trimmed.
- `Status` is a defined `ProjectStatus`.
- `Budget` is a valid `Budget` (constructed-or-fails per §1.1).
- `HourlyRate?.Amount >= 0` when present.
- `Deadline >= StartDate` (FR-010, FR-016).
- `TeamMembers` carries no `null`, no whitespace-only entries, no duplicates (case-sensitive — Q4 / FR-024).
- `ColorAccent` in palette.

**Behavior** (existing Spec 002 methods marked `[existing]`):

- `static Project Create(Guid userId, Guid clientId, string name, string description, ProjectStatus status, Budget budget, Money? hourlyRate, DateOnly startDate, DateOnly deadline, IEnumerable<string> teamMembers, string colorAccent, IClock clock)` — canonical create. Trims `name`, `description`; normalizes team members.
- `void Rename(string newName, IClock clock)` *[existing — behavior preserved]*.
- `void UpdateDescription(string newDescription, IClock clock)` — **NEW**.
- `void SetStatus(ProjectStatus newStatus, IClock clock)` — **NEW**. Accepts any of the four; bumps `UpdatedAt`. (`Archived` / `Completed` are read-only states at the UI level but the entity allows transitions in any direction.)
- `void ChangeBudget(Budget newBudget, IClock clock)` — **NEW**. Replaces the `Budget` VO. Historical entries' `Earnings` are not recomputed (spec edge case).
- `void UpdateRate(Money? newRate, IClock clock)` — **NEW** (renamed from Spec 002's `SetDefaultRate`). Historical entries' rate snapshots are not affected (FR-033).
- `void Reschedule(DateOnly newStartDate, DateOnly newDeadline, IClock clock)` — **NEW**. Re-validates `Deadline >= StartDate`. Editing `StartDate` is allowed only when no `TimeEntry` references this project (FR-011) — the Application service performs that check before calling this method.
- `IReadOnlyList<Guid> SetTeamMembers(IEnumerable<string> newMembers, IEnumerable<ProjectTask> currentTasks, IClock clock)` — **NEW**. Computes the `removed` set, calls `tk.Assign(null, newMembers)` for every task whose `Assignee ∈ removed`, returns the list of reconciled task IDs (Q4 / FR-025 / R-013). The Application service is responsible for persisting both the project update and the cascaded task updates inside one transaction.
- `void AddTeamMember(string memberName, IClock clock)` — **NEW**. Convenience over `SetTeamMembers` (no removal path).
- `void Recolor(string newColorAccent, IClock clock)` — **NEW**. Validates against palette; bumps `UpdatedAt`. (Q5 / FR-017 — only the edit form's Recolor affordance triggers this; create does not.)
- `void SoftDelete(IClock clock)` *[existing — behavior preserved]*.
- The class is `sealed`.

### 2.3 `ProjectTask` — `TrackFlow.Domain.Projects.ProjectTask` *(extended from Spec 002)*

A unit of work under a `Project`. Entity, GUID PK. Spec 002 introduced `(ProjectId, Name, IsBillable)`; Spec 003 extends.

| Field              | Type                          | Required | Notes                                                                |
| ------------------ | ----------------------------- | -------- | -------------------------------------------------------------------- |
| `Id`              | `Guid`                        | yes      | (existing)                                                           |
| `ProjectId`       | `Guid`                        | yes      | (existing) FK to `Projects.Id`.                                      |
| `Name`            | `string` (nvarchar(120))      | yes      | (existing — column widened from 200 to 120 to match FR-020). Unique within `(ProjectId, !IsDeleted)`. |
| `Type`            | `TaskType` (varchar(16))      | yes      | **NEW**. Defaults to `Category`. Wire: `"category" | "deliverable"`. |
| `Status`          | `TaskStatus` (varchar(16))    | yes      | **NEW**. Defaults to `Open`. Wire: `"open" | "in-progress" | "done"`. Free transitions (Q2 / FR-021). |
| `IsBillable`      | `bool`                        | yes      | (existing) Default `true` (Q1 / FR-020 — no project-level default).  |
| `Assignee`        | `string?` (nvarchar(120))     | no       | **NEW**. When non-null, MUST exactly match an entry in the parent project's `TeamMembers` (Q4 / FR-024 / FR-025). |
| `EstimatedHours`  | `decimal?` (decimal(9,2))     | no       | **NEW**. When present, `>= 0` (FR-024).                              |
| `DueDate`         | `DateOnly?`                   | no       | **NEW**. When present, `>= Project.StartDate` (FR-024 — validated by the service before calling the entity). |
| `Timestamps`      | `Timestamps` (owned)          | yes      | (existing)                                                           |
| `IsDeleted`       | `bool`                        | yes      | (existing) Default `false`.                                          |

**Invariants** (constructor + behavior re-apply):

- `Name` non-empty, 1–120 chars, trimmed.
- `Type` and `Status` are defined enum values.
- `EstimatedHours >= 0` when present.
- `Assignee == null` OR `Assignee ∈ parentTeam` (the parent team is passed into `Assign`).

**Behavior** (existing Spec 002 methods marked `[existing]`):

- `static ProjectTask Create(Guid projectId, string name, TaskType type, TaskStatus status, bool isBillable, string? assignee, decimal? estimatedHours, DateOnly? dueDate, IReadOnlyList<string> parentTeam, IClock clock)` — canonical create. Re-validates `assignee ∈ parentTeam` when assignee is non-null.
- `void Rename(string newName, IClock clock)` *[existing — behavior preserved]*.
- `void SetType(TaskType newType, IClock clock)` — **NEW**.
- `void SetStatus(TaskStatus newStatus, IClock clock)` — **NEW**. **Accepts any of the three values**, including backward moves (Q2 / FR-021). No precedence check.
- `void SetBillable(bool isBillable, IClock clock)` *[existing — behavior preserved]*.
- `void Assign(string? memberName, IEnumerable<string> parentTeam, IClock clock)` — **NEW**. When `memberName != null`, requires `memberName ∈ parentTeam`; throws `DomainException` otherwise (Q4). When `memberName == null`, always succeeds (reconciliation path per R-013).
- `void SetEstimate(decimal? newEstimate, IClock clock)` — **NEW**. Validates `>= 0`.
- `void SetDueDate(DateOnly? newDueDate, IClock clock)` — **NEW**. No range check on the entity; service performs the `>= Project.StartDate` check before calling.
- `void SoftDelete(IClock clock)` *[existing — behavior preserved]*.
- The class is `sealed`.

### 2.4 `UserPreferences` — `TrackFlow.Domain.Preferences.UserPreferences` *(new)*

A tiny per-user preferences record. PK is `UserId` (1:1 with `AspNetUsers`). Used by FR-005 to remember the last-selected client.

| Field                      | Type        | Required | Notes                                                          |
| -------------------------- | ----------- | -------- | -------------------------------------------------------------- |
| `UserId`                   | `Guid`      | yes      | Primary key. FK to `AspNetUsers.Id`.                           |
| `LastSelectedClientId`     | `Guid?`     | no       | FK to `Clients.Id` with `ON DELETE SET NULL` (R-007).          |
| `Timestamps`               | `Timestamps`| yes      |                                                                |
| `IsDeleted`                | `bool`      | yes      | Default `false`. Used only for an admin reset; never exposed.  |

**Invariants**:

- `UserId` non-empty.

**Behavior**:

- `static UserPreferences ForUser(Guid userId, IClock clock)` — creates an empty preference set.
- `void SetLastSelectedClient(Guid? clientId, IClock clock)` — null is allowed (deselection).

---

## 3. Enums

### 3.1 `ProjectStatus` — `TrackFlow.Domain.Projects.ProjectStatus`

```
Active | OnHold | Completed | Archived
```

Wire serialization (R-016): `"active" | "on-hold" | "completed" | "archived"`. DB column stores the wire form directly (`varchar(16)`).

### 3.2 `TaskStatus` — `TrackFlow.Domain.Projects.TaskStatus`

```
Open | InProgress | Done
```

Wire: `"open" | "in-progress" | "done"`.

### 3.3 `TaskType` — `TrackFlow.Domain.Projects.TaskType`

```
Category | Deliverable
```

Wire: `"category" | "deliverable"`.

### 3.4 `BudgetType` — `TrackFlow.Domain.ValueObjects.BudgetType`

```
Time | Money
```

Wire: `"time" | "money"`.

All four enums share a single base `JsonConverter` (`DashedLowercaseEnumConverter<T>`) registered once in `Program.cs`. Parsing is tolerant of `"InProgress"` / `"in-progress"` / `"IN_PROGRESS"` round-trips for defensive forward-compat.

---

## 4. Read-only derived views (not stored)

These shapes are computed at query time and returned by the read endpoints. **Each is materialized via a single LINQ projection** (Constitution IV).

### 4.1 `ClientListItemDto`

Compact left-panel row. Returned by `GET /api/v1/clients?search=...`.

```ts
{ id, name, industry, avatarColor, activeProjectCount, totalProjectCount }
```

Computed via:

```csharp
db.Clients.Where(c => c.UserId == u && !c.IsDeleted && (search == null || EF.Functions.Like(c.Name, $"{search}%") || EF.Functions.Like(c.Industry, $"%{search}%")))
  .OrderBy(c => c.Name)
  .Select(c => new ClientListItemDto {
      Id = c.Id, Name = c.Name, Industry = c.Industry, AvatarColor = c.AvatarColor,
      ActiveProjectCount = c.Projects.Count(p => !p.IsDeleted && p.Status == ProjectStatus.Active),
      TotalProjectCount = c.Projects.Count(p => !p.IsDeleted)
  });
```

### 4.2 `ClientWithStatsDto`

Overview-tab payload. Returned by `GET /api/v1/clients/{id}`.

```ts
{ id, name, industry, email, phone, website, notes, avatarColor, createdAt,
  stats: { projectCountByStatus: { active, onHold, completed, archived }, totalHours, totalAmount } }
```

Computed via a single projection joining `Projects` and `TimeEntries`; `totalHours` / `totalAmount` use the same per-entry sum pattern as §4.4.

### 4.3 `ProjectDto`

The full per-section project payload (matches `types.ts` `Project`). Returned by `GET /api/v1/clients/{clientId}/projects?showArchived=...`.

```ts
{ id, clientId, name, description, status, budget: { type, amount }, hourlyRate,
  loggedHours, loggedAmount, billableHours, startDate, deadline, teamMembers,
  colorAccent, tasks: TaskDto[], health: { burnPercent, isOverBudget, daysUntilDeadline } }
```

Projection — see R-005 for the full sketch. Order: status-group ascending (Active, OnHold, Completed?, Archived?), then `Deadline` ascending within group (FR-042). `showArchived = false` excludes `Completed` and `Archived`.

### 4.4 `ClientTimeSummaryDto`

Time Logged-tab payload. Returned by `GET /api/v1/clients/{id}/time-summary`.

```ts
{ totalHours, billableHours, nonBillableHours, totalAmount,
  byProject: [ { projectId, projectName, hours, amount } ] }
```

Computed via:

```csharp
var perProject = await db.TimeEntries
  .Where(t => t.Project.ClientId == clientId && !t.IsDeleted)
  .GroupBy(t => new { t.ProjectId, t.Project.Name })
  .Select(g => new ProjectTimeSummaryEntryDto {
      ProjectId = g.Key.ProjectId, ProjectName = g.Key.Name,
      Hours = g.Sum(t => (decimal)EF.Functions.DateDiffSecond(t.Range.StartedAt, t.Range.EndedAt) / 3600m),
      Amount = g.Where(t => t.IsBillable && t.HourlyRate != null)
                .Sum(t => ((decimal)EF.Functions.DateDiffSecond(t.Range.StartedAt, t.Range.EndedAt) / 3600m) * t.HourlyRate.Amount),
      BillableHours = g.Where(t => t.IsBillable).Sum(...),
      NonBillableHours = g.Where(t => !t.IsBillable).Sum(...),
  })
  .ToListAsync();

// summary row composed in-memory from perProject totals (single projection's worth of arithmetic — Constitution IV is satisfied; this is summarization of already-projected DTOs, not entity-to-DTO mapping).
```

### 4.5 `TaskDto`

Nested inside `ProjectDto.tasks[]`. Matches `types.ts` `Task`.

```ts
{ id, projectId, name, type, status, billable, assignee, estimatedHours, loggedHours, dueDate }
```

`loggedHours` is computed by the same correlated `Sum(...)` from R-005 (per-task).

### 4.6 `ProjectOptionDto` *(Spec 002 extension)*

Existing Spec 002 picker shape. **No change to the wire shape**; the `client` field, previously hard-coded `null`, is now populated from `p.Client.Name` per R-010.

```ts
{ id, name, client, color, defaultRate, tasks: [{ id, name, isBillable }] }
```

The picker query also adds an optional `?includeInactive=true` query param. Without it, the filter is `Status IN (Active, OnHold)` (FR-030).

### 4.7 `UserPreferencesDto`

```ts
{ lastSelectedClientId }
```

`lastSelectedClientId` is `null` when no preference is set OR when the preferenced client has been soft-deleted (the projection joins through `!Client.IsDeleted`).

---

## 5. Database schema and indexes

The single EF Core migration `20260518_AddClientsAndProjectsExtensions` introduces / extends:

```sql
-- NEW: Clients
CREATE TABLE Clients (
  Id              uniqueidentifier PRIMARY KEY,
  UserId          uniqueidentifier NOT NULL REFERENCES AspNetUsers(Id),
  Name            nvarchar(120) NOT NULL,
  NameLower       AS LOWER(LTRIM(RTRIM(Name))) PERSISTED,  -- computed column for unique index (R-018)
  Industry        nvarchar(60)  NOT NULL,
  Email           nvarchar(254) NOT NULL,
  Phone           nvarchar(40)  NULL,
  Website         nvarchar(400) NULL,
  Notes           nvarchar(2000) NOT NULL DEFAULT '',
  AvatarColor     varchar(16)   NOT NULL,
  CreatedAt       datetimeoffset NOT NULL,
  UpdatedAt       datetimeoffset NOT NULL,
  IsDeleted       bit            NOT NULL DEFAULT 0
);
CREATE UNIQUE INDEX UX_Clients_User_NameCi ON Clients (UserId, NameLower) WHERE IsDeleted = 0;
CREATE INDEX IX_Clients_User_Name ON Clients (UserId, Name) WHERE IsDeleted = 0;

-- EXTEND: Projects
ALTER TABLE Projects ADD ClientId uniqueidentifier NULL;             -- nullable initially for backfill
-- (R-003 backfill SQL here — INSERT "Personal" Clients, UPDATE Projects.ClientId)
ALTER TABLE Projects ADD Description nvarchar(2000) NOT NULL DEFAULT '';
ALTER TABLE Projects ADD Status varchar(16) NOT NULL DEFAULT 'active';
ALTER TABLE Projects ADD BudgetType varchar(8) NOT NULL DEFAULT 'time';
ALTER TABLE Projects ADD BudgetAmount decimal(18,4) NOT NULL DEFAULT 1;
ALTER TABLE Projects ADD StartDate date NOT NULL DEFAULT CONVERT(date, SYSUTCDATETIME());
ALTER TABLE Projects ADD Deadline date NOT NULL DEFAULT DATEADD(day, 30, CONVERT(date, SYSUTCDATETIME()));
ALTER TABLE Projects ADD TeamMembersJson nvarchar(max) NOT NULL DEFAULT '[]';
EXEC sp_rename 'Projects.Color', 'ColorAccent', 'COLUMN';
EXEC sp_rename 'Projects.DefaultHourlyRateAmount', 'HourlyRateAmount', 'COLUMN';
EXEC sp_rename 'Projects.DefaultHourlyRateCurrency', 'HourlyRateCurrency', 'COLUMN';
ALTER TABLE Projects ALTER COLUMN ClientId uniqueidentifier NOT NULL;  -- finalize
ALTER TABLE Projects ADD CONSTRAINT FK_Projects_Clients FOREIGN KEY (ClientId) REFERENCES Clients(Id);
ALTER TABLE Projects ADD CONSTRAINT CK_Projects_BudgetAmount CHECK (BudgetAmount > 0);
ALTER TABLE Projects ADD CONSTRAINT CK_Projects_Deadline CHECK (Deadline >= StartDate);
ALTER TABLE Projects ALTER COLUMN Name nvarchar(120) NOT NULL;        -- narrow from 200 to 120 (Phase 1 — no existing data exceeds)
CREATE INDEX IX_Projects_Client_Status_Deadline ON Projects (ClientId, Status, Deadline) WHERE IsDeleted = 0;
-- existing IX_Projects_User remains valid; no drop.

-- EXTEND: ProjectTasks
ALTER TABLE ProjectTasks ADD Type varchar(16) NOT NULL DEFAULT 'category';
ALTER TABLE ProjectTasks ADD Status varchar(16) NOT NULL DEFAULT 'open';
ALTER TABLE ProjectTasks ADD Assignee nvarchar(120) NULL;
ALTER TABLE ProjectTasks ADD EstimatedHours decimal(9,2) NULL;
ALTER TABLE ProjectTasks ADD DueDate date NULL;
ALTER TABLE ProjectTasks ADD CONSTRAINT CK_ProjectTasks_EstimatedHours CHECK (EstimatedHours IS NULL OR EstimatedHours >= 0);
ALTER TABLE ProjectTasks ALTER COLUMN Name nvarchar(120) NOT NULL;     -- narrow from 200 to 120

-- NEW: UserPreferences
CREATE TABLE UserPreferences (
  UserId               uniqueidentifier PRIMARY KEY REFERENCES AspNetUsers(Id),
  LastSelectedClientId uniqueidentifier NULL REFERENCES Clients(Id) ON DELETE SET NULL,
  CreatedAt            datetimeoffset NOT NULL,
  UpdatedAt            datetimeoffset NOT NULL,
  IsDeleted            bit NOT NULL DEFAULT 0
);
```

EF Core uses `OwnsOne` for `Timestamps`, `Budget`, and `Money` (the `HourlyRate` pair), and a value converter for `TeamMembers` (`List<string>` ↔ `nvarchar(max)` via `JsonSerializer`). All `Money` columns are `decimal(18,4) NULL` + `char(3) NULL`, NULL-together or NOT-NULL-together; the existing Spec 002 check constraint is preserved through the rename.

---

## 6. Lifecycle and state transitions

### 6.1 `Client`

```
(none) → [active] → [soft-deleted, schema-only]
```

No user-facing delete. Soft-delete via `ON DELETE SET NULL` only triggers FK reconciliation on `UserPreferences.LastSelectedClientId`.

### 6.2 `Project`

```
(none) → [active] ↔ [on-hold] ↔ [completed] ↔ [archived]
                        │             │             │
                        └─────────────┴─────────────┘
                              (free transitions via SetStatus)
                                       │
                                       ▼
                              [soft-deleted, schema-only]
```

`Project.SetStatus` permits any → any (FR-012). Soft-delete is the Spec 002 endpoint, kept but not exposed in this spec's UI; the user-facing "put away" is `Status = Archived`.

### 6.3 `ProjectTask`

```
(none) → [open] ↔ [in-progress] ↔ [done]
            └────────┴────────────────┘
              (free transitions per Q2 / FR-021)
                          │
                          ▼
                 [soft-deleted, schema-only]
```

Backward transitions are permitted (Q2 / FR-021). No confirmation dialog. The Phase 1 audit log is not implemented (Spec 007 will revisit).

### 6.4 Cascade summary (R-011)

| Trigger                                | Effect on dependents                                                                                  |
| -------------------------------------- | ----------------------------------------------------------------------------------------------------- |
| `Client.SoftDelete()`                  | Projects keep their `ClientId`; reads filter via `!Client.IsDeleted`. `UserPreferences.LastSelectedClientId` → `null` via FK. |
| `Project.SoftDelete()`                 | Tasks keep their `ProjectId`; reads filter via `!Project.IsDeleted`. `ActiveTimer.DetachProject()` (Spec 002 behavior, preserved). Time entries keep their reference. |
| `Project.SetStatus(Archived)`          | No dependent change. Picker filters by Status; section view honors the "Show archived" toggle.        |
| `Project.SetTeamMembers([...])`        | `tk.Assign(null, newMembers)` for every task whose `Assignee ∈ removed` (Q4 / FR-025 / R-013).         |
| `ProjectTask.SoftDelete()`             | Time entries keep their `ProjectTaskId`.                                                              |

---

## 7. LINQ projection points (Constitution IV)

These are the **only** places entity → DTO mapping happens for new endpoints. No code maps after `.ToListAsync()` / `.FirstOrDefaultAsync()` for any wire response.

| Endpoint                                                | Projection (sketch)                                                                                                                                                                                                                                                            |
| ------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `GET /api/v1/clients?search=…`                          | `db.Clients.Where(filtered).OrderBy(c => c.Name).Select(c => new ClientListItemDto { ..., ActiveProjectCount = c.Projects.Count(p => !p.IsDeleted && p.Status == Active), TotalProjectCount = c.Projects.Count(p => !p.IsDeleted) })`.                                       |
| `GET /api/v1/clients/{id}`                              | Single projection of `Client` joined to `Projects` and `TimeEntries`; emits `ClientWithStatsDto` including `projectCountByStatus` and lifetime aggregates.                                                                                                                    |
| `POST /api/v1/clients`                                  | Persists the `Client` aggregate; response re-uses the `GET /api/v1/clients/{id}` projection to return a `ClientWithStatsDto` (stats are all zero on first create).                                                                                                            |
| `PATCH /api/v1/clients/{id}`                            | Loads aggregate via `IClientRepository.GetById(...)`, invokes entity methods, persists. Response re-uses the `GET /api/v1/clients/{id}` projection.                                                                                                                          |
| `GET /api/v1/clients/{id}/time-summary`                 | The grouped projection from §4.4. Single round-trip.                                                                                                                                                                                                                          |
| `GET /api/v1/clients/{clientId}/projects?showArchived=` | The full `ProjectDto` projection from R-005 / §4.3, including nested `tasks[]` and per-row correlated `Sum(...)` for `LoggedHours`, `LoggedAmount`, `BillableHours`.                                                                                                          |
| `POST /api/v1/projects`                                 | Application service: load parent `Client`, allocate `ColorAccent` (via `IColorAccentAllocator`), construct `Project.Create(...)`, persist, return via `GET /api/v1/clients/{clientId}/projects` single-item projection.                                                       |
| `PATCH /api/v1/projects/{id}`                           | Load aggregate, invoke entity methods, persist. If `teamMembers` changed, also persist the cascaded `ProjectTask.Assign(null, ...)` calls inside the same transaction (R-013). Response re-uses the single-item projection.                                                  |
| `POST /api/v1/projects/{projectId}/tasks`               | Load parent `Project` (for `TeamMembers` + `StartDate`), validate, construct `ProjectTask.Create(...)`, persist; return the new task via the same nested projection used in the parent project's `tasks[]`.                                                                  |
| `PATCH /api/v1/tasks/{id}`                              | Load aggregate (including parent project's `TeamMembers` and `StartDate` for validation), invoke entity methods, persist. Response re-uses the task projection.                                                                                                              |
| `GET /api/v1/projects` *(Spec 002 picker — extended)*   | Existing projection: `db.Projects.Where(picker filter).Select(p => new ProjectOptionDto { ..., client = p.Client.Name, color = p.ColorAccent, defaultRate = p.HourlyRate != null ? p.HourlyRate.Amount : (decimal?)null, tasks = ... })`. Optional `?includeInactive=true` widens the status filter. |
| `GET /api/v1/user/preferences`                          | `db.UserPreferences.Where(p => p.UserId == u).Select(p => new UserPreferencesDto { LastSelectedClientId = p.LastSelectedClientId != null && !p.LastSelectedClient.IsDeleted ? p.LastSelectedClientId : (Guid?)null }).FirstOrDefaultAsync()` (returns an empty DTO when not found).                                                                                                  |
| `PUT /api/v1/user/preferences`                          | Upsert by `UserId` (load-or-create, mutate, save).                                                                                                                                                                                                                            |

---

## 8. Wire / contract alignment

Every DTO shape is a 1:1 port of an interface in `product-plan/sections/projects-and-clients/types.ts` (or, where the surface is a Spec 002 holdover, `product-plan/sections/time-tracker/types.ts`), serialized as camelCase by the default ASP.NET Core JSON serializer (Constitution V). The mapping table:

| `types.ts` interface                  | Backend DTO (C# class)              | Wire fields                                                                                              |
| ------------------------------------- | ----------------------------------- | -------------------------------------------------------------------------------------------------------- |
| `Client` (compact / left-panel form)  | `ClientListItemDto`                 | `id, name, industry, avatarColor, activeProjectCount, totalProjectCount`                                |
| `Client` (full / Overview tab)        | `ClientWithStatsDto`                | `id, name, industry, email, phone, website, notes, avatarColor, createdAt, stats`                       |
| `Project`                             | `ProjectDto`                        | `id, clientId, name, description, status, budget, hourlyRate, loggedHours, loggedAmount, billableHours, startDate, deadline, teamMembers, colorAccent, tasks, health` |
| `Task`                                | `TaskDto`                           | `id, projectId, name, type, status, billable, assignee, estimatedHours, loggedHours, dueDate`            |
| `HealthIndicators`                    | `HealthIndicatorsDto`               | `burnPercent, isOverBudget, daysUntilDeadline`                                                            |
| `Budget`                              | `BudgetDto`                         | `type, amount`                                                                                            |
| `ClientTimeSummary`                   | `ClientTimeSummaryDto`              | `totalHours, billableHours, nonBillableHours, totalAmount, byProject`                                    |
| `ProjectTimeSummaryEntry`             | `ProjectTimeSummaryEntryDto`        | `projectId, projectName, hours, amount`                                                                  |
| `ProjectOption` *(Spec 002, extended)* | `ProjectOptionDto` *(no shape change)* | `id, name, client, color, defaultRate, tasks[]` (`client` now non-null when a Client exists)            |
| *(local)* `UserPreferences`           | `UserPreferencesDto`                | `lastSelectedClientId`                                                                                    |

A `ContractShapeTests` xUnit integration test (mirroring Spec 002's SC-011 test) runs each new endpoint and asserts JSON property presence + types against the locked `types.ts` set — the test fails if a property is added, dropped, or renamed.

---

## 9. Cross-spec impact summary

| Surface                                              | Change                                                                                                                                                          |
| ---------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Spec 002 `GET /api/v1/projects` (picker)              | Projection populates `client` from joined `Client.Name`; optional `?includeInactive=true` widens status filter. Shape unchanged.                                |
| Spec 002 `DELETE /api/v1/projects/{id}` and `DELETE /api/v1/tasks/{id}` | Preserved (schema-level soft-delete). Not exposed in Spec 003 UI.                                                                                              |
| Spec 002 `POST/PATCH /api/v1/projects` (Spec 002 minimal request) | **Deprecated** — superseded by Spec 003's extended request shape. The migration backfills any in-progress dev data; Spec 002's request shape will no longer parse against the extended controller after this spec lands. |
| Spec 002 `POST /api/v1/projects/{id}/tasks` + `PATCH /api/v1/tasks/{id}` | Same — superseded by Spec 003's extended request shape.                                                                                                       |
| Spec 002 `TimeEntry` write paths                     | **No change.** Q3 clarification keeps these status-agnostic. The Spec 002 `hourlyRate` snapshot from `Project.HourlyRate` continues to work — the column is renamed, not removed. |
| Spec 001 Shell — `ProjectsAndClientsStub.tsx`        | Replaced by `ProjectsAndClientsPage.tsx` in the route table. The route path `/projects-and-clients` is unchanged.                                              |
| Spec 002 frontend mutations (`useTimerMutations.ts`, `useEntryMutations.ts`) | Add `['clientProjects', *]`, `['clientTimeSummary', *]`, `['client', *]` to the invalidation set (R-019).                                                     |

---

## 10. Test coverage matrix (per Constitution VI)

| Layer        | Test file                                                                  | Covers                                                                                                                       |
| ------------ | -------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------- |
| Domain       | `BudgetTests.cs`                                                           | §1.1 invariants; `Hours` / `Money` factories.                                                                                |
| Domain       | `ClientTests.cs`                                                           | Constructor invariants; `Rename`, `UpdateContact`, `SoftDelete` re-apply invariants; `Notes` empty-string normalization.    |
| Domain       | `ProjectExtensionTests.cs`                                                 | `Reschedule` (`Deadline >= StartDate`), `SetStatus` (any → any), `ChangeBudget` (replacement semantics), `SetTeamMembers` (reconciliation list correctness), `Recolor` (palette validation). |
| Domain       | `ProjectTaskExtensionTests.cs`                                             | `SetStatus` free transitions (all 6 directed pairs); `Assign` rejects non-member; `Assign(null, …)` always succeeds; `SetEstimate` rejects negative. |
| Domain       | `ProjectStatusTests.cs` / `TaskStatusTests.cs` / `TaskTypeTests.cs` / `BudgetTypeTests.cs` | Enum value coverage; JSON converter round-trips with the wire strings from R-016.                                            |
| Domain       | `ColorAccentRotationTests.cs`                                              | First N colors are unique within a client; round-robin after all six are taken; deterministic given a known palette order.   |
| Application  | `ClientServiceTests.cs`                                                    | Dup-name (case/trim) rejected with 409-style error; per-user uniqueness scope; auto-assigned avatar color when omitted.       |
| Application  | `ClientReadModelTests.cs`                                                  | `ShowArchived = false` filters Completed + Archived; ordering matches FR-042; deleted tasks excluded.                       |
| Application  | `ClientTimeSummaryQueryTests.cs`                                           | Per-project totals match hand-computed values; summary row equals sum of per-project rows.                                   |
| Application  | `ProjectServiceExtensionsTests.cs`                                         | `Create` invokes `IColorAccentAllocator` with the right argument; `SetTeamMembers` cascades to `ClearAssigneeByName` inside one transaction (mocked repo asserts call order). |
| Application  | `ProjectTaskServiceExtensionsTests.cs`                                     | `Assign` calls into entity with `parentTeam` argument; validator rejects assignee not in team; free status transitions OK.   |
| Application  | `ColorAccentAllocatorTests.cs`                                             | Mirrors the Domain pure-function tests but checks the registration / DI shape.                                              |
| Application  | `ProjectPickerProjectionTests.cs`                                          | Spec 002 picker now populates `client`; default filter hides Completed + Archived; `?includeInactive=true` widens.           |
| Application  | `UserPreferencesServiceTests.cs`                                           | First `Get` returns empty DTO (no row); `Set` persists; `Get` after `Client.SoftDelete` returns `null` for `LastSelectedClientId`. |
| API          | `ClientsEndpointsTests.cs`                                                 | CRUD round-trip; search filter; 401 without token; 409 on dup-name (with `ProblemDetails`).                                  |
| API          | `ClientTimeSummaryEndpointTests.cs`                                        | Per-client total against a seeded fixture.                                                                                  |
| API          | `ProjectsEndpointsExtensionsTests.cs`                                      | Extended POST; status filter on picker; `GET /clients/{id}/projects` with health.                                            |
| API          | `ProjectTasksEndpointsExtensionsTests.cs`                                  | Extended POST/PATCH; assignee-not-in-team → 400 with `errors.assignee`.                                                       |
| API          | `UserPreferencesEndpointTests.cs`                                          | GET first-time returns empty DTO with 200; PUT persists; cross-user 401/404 isolation.                                       |
| API          | `ContractShapeTests.cs`                                                    | Every new DTO matches `types.ts` shape.                                                                                     |
| API          | `AuthScopeTests.cs`                                                        | FR-051 — every new endpoint 401s without token; cross-user reads/writes 404.                                                 |
| API          | `SoftDeleteCascadeTests.cs`                                                | R-011 — Client soft-delete sets `UserPreferences.LastSelectedClientId` to `null` and excludes projects from reads.            |
| Frontend     | `ProjectsAndClientsPage.test.tsx`                                          | Tab persistence across client switch; search debounce (~300 ms); status dropdown update; "Show archived" toggle in URL.      |
| Frontend     | `NewClientDialog.test.tsx`                                                 | Field validation; dup-name 409 → inline error.                                                                              |
| Frontend     | `NewProjectDialog.test.tsx`                                                | Budget validation; `start < deadline` rejected; teamMembers chip input.                                                       |
| Frontend     | `NewTaskDialog.test.tsx`                                                   | Assignee dropdown lists `project.teamMembers`; estimated hours `>= 0` enforced inline.                                       |
| Frontend     | `projectsAndClientsScreens.axe.test.tsx`                                   | Zero serious/critical violations at 1280 px AND 360 px (FR-053 / FR-054 / SC-006).                                          |
