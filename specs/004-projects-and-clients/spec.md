# Feature Specification: Projects and Clients

**Feature Branch**: `004-projects-and-clients`
**Created**: 2026-05-18
**Status**: Draft
**Input**: User description: "Read ROADMAP.md and create a specification for Phase 1 — MVP Foundation Spec 003 — Projects and Clients ONLY."

## Overview

Projects & Clients is the organizational backbone of TrackFlow. It introduces the
hierarchy that every other Phase 1 section depends on: **Clients → Projects → Tasks**.
This spec lets a single user (the freelancer or solo team operator) maintain a roster
of clients, the projects they are doing for each client, and the tasks inside each
project — with budgets, hourly rates, deadlines, and team-member assignments.

It also closes the loop that Spec 002 (Time Tracker) left open: a time entry can be
attached to a *real* project and *real* task that the user manages here, the project's
**logged hours / logged amount / billable hours** are derived from those entries, and
the project's **budget burn** and **deadline health** become live indicators.

The exported `ProjectsAndClients` shell from `product-plan/sections/projects-and-clients/`
(two-panel layout: client list left, tabbed detail right) is the user-facing surface.
This spec is feature-scoped — no UI invention, no future-phase work (no multi-tenancy,
no invoicing, no team invitations, no roles, no reports).

## Clarifications

### Session 2026-05-18

- Q: Should `Project` carry a `defaultBillable` flag that pre-fills new tasks? → A: No. Drop the field entirely. New tasks default to `billable: true`; users toggle per-task or per-entry. This keeps the backend DTO an exact mirror of `product-plan/sections/projects-and-clients/types.ts`.
- Q: Are task status transitions free or forward-only? → A: Free. Any status may transition to any other status (including `done` → `open`) without a confirmation dialog. Backward transitions are valid use cases (a "done" task that turns out incomplete). When Spec 007 ships the audit log, a backward transition SHOULD emit an audit event; Phase 1 does not implement this.
- Q: Should the API reject new time entries against `Completed` / `Archived` projects, or only filter them out of the picker? → A: Picker-only. The API accepts entries against any non-deleted project regardless of status. The picker hides `Completed` and `Archived` by default; the user opts in via the "Show archived" toggle. This preserves legitimate flows (late corrections, retroactive logging) and keeps the API status-agnostic for writes.
- Q: Is task `assignee` independent free text, or constrained to the project's `teamMembers`? → A: Constrained. `assignee` MUST be empty or exactly one of the parent project's `teamMembers`. The create/edit task form renders it as a dropdown sourced from `Project.teamMembers`. Adding a new person to a task requires adding them to the project's team first. This prevents typo-driven fragmentation and makes the Spec 006 migration to real user accounts a straight rename.
- Q: Where does `Project.colorAccent` come from? → A: Auto-assign with override. The system auto-picks the next available color from the fixed Design OS accent palette at project-create time using a deterministic rotation (so adjacent projects under the same client do not collide). The create form does NOT expose the field. The project edit form exposes a "Recolor" affordance with the same palette so the user can override.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Manage the Client Roster (Priority: P1)

The user opens the Projects & Clients section and sees their list of clients on the
left. They can add a new client (name, industry, contact info), search the list,
select a client to view its details (Overview tab shows contact info and lifetime
stats), and inline-edit any of the contact fields. Deleting or archiving a client is
out of scope for Phase 1 — clients persist once created.

**Why this priority**: Clients are the root of the hierarchy. Until a client exists,
no project can be created and no time entry can be classified by client. This story
unlocks every other story in this spec and feeds the client name shown on every time
entry, dashboard tile, and (later) invoice.

**Independent Test**: With an empty database, a user can open Projects & Clients, see
the "No clients yet" empty state, click "New client", enter a name and industry, see
the new client appear and auto-select in the list, and edit the contact email inline.
The left panel search filters the list as they type. No projects, tasks, or time
entries are required for this slice to deliver value.

**Acceptance Scenarios**:

1. **Given** the user has no clients, **When** they open Projects & Clients, **Then**
   the left panel shows a "No clients yet" empty state with a visible "New client"
   action, and the right panel shows a "Select a client" placeholder.
2. **Given** the user clicks "New client" and submits `{ name: "Apex Studios",
   industry: "Design Agency", email: "hello@apex.com" }`, **Then** the client
   appears in the list, is auto-selected, and the right panel shows its Overview tab
   with the entered contact info.
3. **Given** the user has 12 clients and types "apex" into the search field, **When**
   they pause typing, **Then** the list filters to only clients whose name or
   industry matches "apex" (case-insensitive). Clearing the field restores all 12.
4. **Given** a client is selected, **When** the user inline-edits the phone field to
   `+1 (555) 111-2222` and confirms, **Then** the change is persisted and the list
   row reflects any change to the displayed fields.
5. **Given** the user submits a client with an empty `name`, **Then** creation is
   rejected with a field-level validation message and no client is created.
6. **Given** the user submits a client whose `name` exactly matches an existing
   client (case-insensitive, trimmed), **Then** creation is rejected with a
   "client name already exists" message.

---

### User Story 2 - Create and Track Projects under a Client (Priority: P1)

With a client selected, the user opens the Projects tab and adds a project. The form
captures **name, description, budget (hours OR money), hourly rate, start date,
deadline, status, and team members**. Each project appears as a card with a budget
burn bar, a deadline countdown chip, status badge, and team-member avatars. The user
can inline-edit any project field, change status from a dropdown on the card (Active,
On Hold, Completed, Archived), and see the burn bar update as time gets logged.

**Why this priority**: Projects are how the user organizes *work* and the unit that
the dashboard and reports aggregate by. Without projects, time entries have nothing
meaningful to attach to. The burn bar and deadline countdown are the daily-driver
signals freelancers use to know when to slow down, raise scope, or sprint.

**Independent Test**: With one client created, a user can add a project with a
$8,000 money budget and a 30-day deadline, see the card render at 0% burn with the
deadline chip showing "30d", change the status to "On Hold" via the inline dropdown,
edit the hourly rate, and add a second team member. None of this requires any time
entries — the burn bar can be at 0% and the slice still demonstrates value.

**Acceptance Scenarios**:

1. **Given** a selected client has no projects, **When** the user opens the Projects
   tab, **Then** they see an empty state with an "Add project" action.
2. **Given** the user submits a project with `{ name: "Brand Refresh", budget: {
   type: "money", amount: 8000 }, hourlyRate: 120, deadline: "2026-06-15", status:
   "active", teamMembers: ["Sarah Chen"] }`, **Then** the project card appears in
   the Projects tab with a 0% burn bar, status badge "Active", deadline chip
   computed from today's date, and one team-member avatar.
3. **Given** the user clicks the status badge on an Active project and selects
   "On Hold", **Then** the badge updates immediately and the change persists across
   reload.
4. **Given** a project has `loggedAmount = 5200` against a `budget.amount = 8000`,
   **Then** the burn bar shows 65%, the burn-bar color is the normal accent (under
   80% threshold), and `health.isOverBudget` is `false`.
5. **Given** a project has logged 88% of its money budget, **Then** the burn bar
   color switches to the warning accent (amber). At 100%+ the burn bar color switches
   to the danger accent (red) and `health.isOverBudget` is `true`.
6. **Given** today is 2026-05-18 and a project's deadline is 2026-05-18, **Then**
   the deadline chip shows "Due today". If the deadline is 2026-05-15, it shows
   "3d overdue" in the danger accent. If the deadline is 2026-05-25, it shows "7d".
7. **Given** the user attempts to create a project with `budget.amount = 0`, an
   empty name, or a deadline before the start date, **Then** the form rejects the
   submission with field-level validation messages.
8. **Given** a project's status is "Archived", **Then** it is hidden from the
   default Projects tab view but remains visible behind a "Show archived" toggle,
   and time entries cannot be attached to it from new pickers.

---

### User Story 3 - Manage Tasks inside a Project (Priority: P2)

The user expands a project card to see its tasks. They can add a task (name, type
[category | deliverable], assignee, due date, estimated hours, billable flag), update
a task's status (open → in-progress → done) inline, edit any task field, and see
"estimated vs logged" hours per task. Tasks live entirely under a project and cannot
be moved between projects.

**Why this priority**: Tasks are the fine-grained unit a time entry attaches to (the
Time Tracker spec already exposes a task picker). They make burn bars more meaningful
and they are how a freelancer answers "what's left on this project?". They are P2,
not P1, because a project alone is already useful for time classification — many
freelancers run a single "General" bucket per project.

**Independent Test**: With one project that has zero tasks, a user can expand its
card, see "No tasks" with an "Add task" CTA, create a "UI Design" deliverable task
with `estimatedHours: 20`, see it render with `0h / 20h` logged-vs-estimated,
inline-update its status to "in-progress", and inline-edit the estimate to 24h. No
time entries required.

**Acceptance Scenarios**:

1. **Given** the user expands a project card with no tasks, **Then** they see a
   "No tasks" empty state with an "Add task" action.
2. **Given** the user submits a task with `{ name: "UI Design", type: "deliverable",
   billable: true, estimatedHours: 20 }`, **Then** the task row appears under that
   project showing `0h / 20h`, status "Open", and the billable indicator.
3. **Given** a task's status is "Open", **When** the user changes it inline to
   "In Progress", **Then** the change persists and the status badge updates.
4. **Given** the user submits a task with an empty name or `estimatedHours < 0`,
   **Then** the form rejects the submission with field-level validation messages.
5. **Given** a project has 5 tasks with logged hours `[2, 3, 1, 0, 4]`, **Then** the
   project's `loggedHours` equals the sum of all linked time entries (10), and the
   per-task `loggedHours` matches the time entries linked to each individual task.

---

### User Story 4 - See Time Logged per Project on the Client (Priority: P2)

With a client selected, the user opens the **Time Logged** tab and sees a per-project
breakdown for that client: each row shows project name, total hours, billable hours,
non-billable hours, and total amount earned. A summary header shows the client's
totals across all of their projects.

**Why this priority**: This is the per-client view of "how much have I worked for and
earned from this client?" — a question Phase 1 users ask weekly. It depends on time
entries written by Spec 002 and projects written by this spec. P2 because the
dashboard (Spec 004) will offer broader aggregates; this is a focused client lens.

**Independent Test**: With one client, two projects, and a handful of time entries
already logged via the Time Tracker, opening the Time Logged tab shows correct totals
per project and a correct overall summary for the client. The numbers must match
hand-computed totals over the time entries.

**Acceptance Scenarios**:

1. **Given** a selected client has projects `P1` and `P2` with time entries totalling
   `{ P1: 12h billable @ $120 + 3h non-billable, P2: 7h billable @ $90 }`, **Then**
   the Time Logged tab shows two rows with `{ P1: 15h total, 12h billable, 3h
   non-billable, $1440 }` and `{ P2: 7h total, 7h billable, 0h non-billable, $630 }`,
   and the summary header shows `22h total, 19h billable, 3h non-billable, $2070`.
2. **Given** a selected client has zero time entries across all projects, **Then**
   the Time Logged tab shows a "No time logged yet" empty state.
3. **Given** the user logs a new time entry against `P1` after the tab was rendered,
   **When** they revisit the Time Logged tab (or it refreshes), **Then** the totals
   reflect the new entry.

---

### User Story 5 - Pick Real Projects and Tasks from the Time Tracker (Priority: P1)

The Time Tracker's project picker (start-timer and manual-entry flows) now lists the
**actual** Active and On-Hold projects from this spec, grouped by client, and the
task picker lists the actual tasks of the chosen project. Time entries written by the
tracker contribute to the chosen project's logged hours and amount.

**Why this priority**: Without this wiring, Spec 002 is using placeholder data and
the burn bars in this spec stay at 0%. This is the integration that makes both
features real and is the precondition for the end-of-spec demo.

**Independent Test**: With a client and one project that has two tasks, the user can
start a timer, see the project appear in the picker grouped under its client, pick a
task, stop the timer, and see the project card's `loggedHours` and burn bar update
to reflect the new entry.

**Acceptance Scenarios**:

1. **Given** the user has clients `C1` and `C2` with active projects `P1, P2` (under
   C1) and `P3` (under C2), **When** they open the project picker in the Time
   Tracker, **Then** they see three entries grouped under their two client headings,
   sorted by client name then project name.
2. **Given** the user picks project `P1`, **Then** the task picker becomes enabled
   and lists only the tasks belonging to `P1`, including a "(no task)" option.
3. **Given** the user completes a 90-minute billable time entry against `P1` /
   "UI Design" at the project's hourly rate of $120, **Then** `P1.loggedHours`
   increases by 1.5, `P1.loggedAmount` increases by $180, `P1.billableHours`
   increases by 1.5, and the task "UI Design" shows the new logged hours.
4. **Given** a project's status is `Archived`, **Then** it does NOT appear in the
   picker. `Completed` projects appear behind the same "Show archived" toggle as in
   the section view, so they can still receive corrections but not be picked by
   default.
5. **Given** a project is deleted or its time entries are deleted, **Then** the
   project's aggregates recompute to reflect the current set of entries.

---

### Edge Cases

- **Renaming a client mid-billing**: Renaming "Apex Studios" to "Apex Studio Ltd"
  must update every place the client name is rendered (project cards, time entry
  rows, Time Logged tab) without losing the historical time entries.
- **Currency**: Money budgets and hourly rates are single-currency for Phase 1; no
  per-client currency override.
- **Time zone for deadlines**: Deadlines are stored as date-only (no time portion).
  "Days until deadline" is computed in the user's local time zone (the same zone the
  Time Tracker spec already uses for week boundaries).
- **Burn over 100%**: `burnPercent` is uncapped (a 150% project shows 150% with the
  danger accent and `isOverBudget = true`); the burn bar's visual fill caps at
  100% but the label shows the true percentage.
- **Hours-budget projects**: For `budget.type = "hours"`, `burnPercent` =
  `loggedHours / budget.amount * 100`. For `money`, `burnPercent` = `loggedAmount /
  budget.amount * 100`. `loggedAmount` is computed from each time entry's own rate
  (which defaults to the project's rate at entry time), not from the project's
  current rate.
- **Changing hourly rate after entries exist**: Editing a project's `hourlyRate`
  affects *future* time entries only; historical entries keep the rate captured at
  entry time. The project's `loggedAmount` aggregate does not change.
- **Changing budget type or amount**: Allowed at any time; recomputes burn instantly
  but does not retroactively change historical entries.
- **Status change to Archived with running timer**: If a project is archived while a
  timer is running against it, the timer continues to its natural stop; the entry is
  saved against the (now archived) project. The picker just stops offering it for
  future entries.
- **Task with no project**: Impossible by construction — every task carries a
  `projectId` and cannot exist independently.
- **Concurrent edits**: Two browser tabs editing the same project — last write wins
  per field; the spec does not require optimistic-lock UI for Phase 1.
- **Long names**: Client names over 30 characters truncate in the list with an
  ellipsis but are shown in full in the detail panel and tooltip.
- **Search with diacritics / punctuation**: Search is case-insensitive and matches
  on substring of `name` or `industry`; no fuzzy match is required.
- **Soft delete**: This spec does not expose delete actions for Client, Project, or
  Task. (The constitution requires soft-delete capability in the schema for future
  sync — that is a persistence concern handled by the plan, not a user-facing
  action in this spec.)

## Requirements *(mandatory)*

### Functional Requirements

**Clients**

- **FR-001**: The system MUST allow the user to create a client with the fields:
  `name` (required, 1–120 chars, unique per user when trimmed and case-folded),
  `industry` (required, 1–60 chars), `email` (required, valid email format),
  `phone` (optional), `website` (optional, valid URL when present), `notes`
  (optional, ≤2000 chars), `avatarColor` (auto-assigned from the Design OS palette
  if omitted).
- **FR-002**: The system MUST allow the user to inline-edit `name`, `email`,
  `phone`, `website`, and `notes` on an existing client.
- **FR-003**: The system MUST surface, per client, the following derived stats: the
  number of projects in each status, the lifetime total hours logged across all of
  the client's projects, and the lifetime total amount earned. These stats MUST stay
  consistent with the underlying projects and time entries (no stale snapshots).
- **FR-004**: The system MUST support real-time, case-insensitive search/filter of
  the client list by `name` or `industry`. Empty search restores the full list.
- **FR-005**: The system MUST persist the most recently selected client per user so
  the section reopens to the same client across sessions; if that client no longer
  exists, the system selects the first client in the list or shows the empty state.

**Projects**

- **FR-010**: The system MUST allow the user to create a project against a chosen
  client with the fields: `name` (required, 1–120 chars, unique within that
  client), `description` (optional, ≤2000 chars), `status` (one of `active`,
  `on-hold`, `completed`, `archived`; defaults to `active`), `budget` (required
  object with `type` ∈ {`time`, `money`} and `amount` > 0), `hourlyRate` (required,
  ≥ 0), `startDate` (required, date-only), `deadline` (required, date-only,
  ≥ `startDate`), `teamMembers` (zero or more — see FR-014).
- **FR-011**: The system MUST allow the user to inline-edit `name`, `description`,
  `budget`, `hourlyRate`, `deadline`, and `teamMembers` on an existing project.
  Editing `startDate` is allowed only when no time entries exist against the
  project.
- **FR-012**: The system MUST allow the user to change a project's `status` to any
  of the four statuses via an inline dropdown on the project card. Status changes
  MUST be reflected immediately in the UI and persisted.
- **FR-013**: The system MUST compute and expose per project the following live
  health indicators (recomputed on every read):
  - `loggedHours` = sum of `durationSeconds / 3600` across the project's time
    entries.
  - `loggedAmount` = sum of `(durationSeconds / 3600) * hourlyRate` per *time entry*
    (using each entry's captured rate, not the project's current rate).
  - `billableHours` = sum of `loggedHours` for entries whose `billable = true`.
  - `burnPercent` = `loggedHours / budget.amount * 100` when `budget.type = "time"`;
    `loggedAmount / budget.amount * 100` when `budget.type = "money"`. Uncapped.
  - `isOverBudget` = `burnPercent >= 100`.
  - `daysUntilDeadline` = signed integer count of whole days from "today" (user's
    local date) to `deadline`. Negative ⇒ overdue.
- **FR-014**: The system MUST allow attaching zero or more "team members" to a
  project. For Phase 1, team members are **free-text labels** (no user accounts
  bound to them — Spec 006 introduces real users with roles). The team-member field
  stores a list of display names; duplicates are not allowed within a project.
- **FR-015**: The system MUST hide `archived` projects from default project lists
  and from time entry pickers. The Projects tab MUST expose a "Show archived"
  toggle to make them visible read-only. `completed` projects remain visible but
  also hide from the default time entry picker (still visible behind the toggle so
  they can receive correcting entries). **The time-entry write API itself MUST NOT
  enforce status-based gating** — it MUST accept create/update for any non-deleted
  project regardless of status. Filtering is a picker concern only.
- **FR-016**: The system MUST reject project creation/edit when: name is empty or
  longer than 120 chars; budget amount ≤ 0; hourly rate < 0; deadline < start date.
  Errors MUST be field-level and the form MUST NOT submit.
- **FR-017**: The system MUST auto-assign `Project.colorAccent` from the fixed
  Design OS accent palette at create time using a deterministic rotation that
  avoids reusing a color already used by another active project under the same
  client when an unused color is available. The project create form MUST NOT
  expose `colorAccent`. The project edit form MUST expose a "Recolor" affordance
  rendering the same palette so the user can override the assigned color.

**Tasks**

- **FR-020**: The system MUST allow the user to create a task under a project with
  the fields: `name` (required, 1–120 chars, unique within that project), `type`
  (one of `category`, `deliverable`), `status` (one of `open`, `in-progress`,
  `done`; defaults to `open`), `billable` (boolean, defaults to `true` when
  omitted), `assignee` (optional; MUST be empty or exactly one of the parent
  project's `teamMembers` — see FR-014, FR-025), `estimatedHours` (optional, ≥ 0),
  `dueDate` (optional, date-only).
- **FR-021**: The system MUST allow any task `status` transition (any of the three
  statuses → any other), including backward moves such as `done` → `in-progress` or
  `done` → `open`. No confirmation dialog is required. (Phase 1 has no audit log;
  Spec 007 will revisit emitting an audit event on backward transitions.)
- **FR-022**: The system MUST allow the user to inline-edit `name`, `status`,
  `assignee`, `billable`, `estimatedHours`, and `dueDate` on an existing task.
- **FR-023**: The system MUST compute and expose per task: `loggedHours` = sum of
  `durationSeconds / 3600` across the task's time entries.
- **FR-024**: The system MUST reject task creation/edit when: name is empty;
  estimatedHours < 0; dueDate is set but is before the project's startDate;
  `assignee` is non-empty and does not exactly match (case-sensitive) any entry in
  the parent project's current `teamMembers`.
- **FR-025**: The task create/edit form MUST render `assignee` as a dropdown whose
  options are the parent project's current `teamMembers` plus an "(unassigned)"
  option. Adding a person to a task requires first adding them to the project's
  `teamMembers` via the project edit form. Removing a person from a project's
  `teamMembers` while tasks still reference them as `assignee` MUST clear the
  `assignee` on those tasks to `unassigned` (server-side reconciliation).

**Integration with Time Tracker (Spec 002)**

- **FR-030**: The Time Tracker's project picker MUST list, grouped by client and
  sorted by client name then project name, only projects whose `status` is `active`
  or `on-hold` and whose owning client belongs to the current user.
- **FR-031**: The Time Tracker's task picker MUST list only the tasks of the
  selected project plus a "(no task)" option, sorted by `name`. When the project
  changes, the previously selected task MUST be cleared.
- **FR-032**: When a time entry is created, updated, or deleted, the affected
  project's `loggedHours`, `loggedAmount`, `billableHours`, `burnPercent`, and
  `isOverBudget` MUST be consistent with the underlying time entries on the very
  next read. The Time Logged tab and project cards MUST show the updated values
  without requiring a full page reload.
- **FR-033**: A time entry's `hourlyRate` MUST be defaulted from the project's
  current `hourlyRate` at entry creation but stored on the entry. Subsequent
  changes to the project's rate MUST NOT mutate historical entries' rates or
  amounts.
- **FR-034**: The Time Tracker MUST continue to display the chosen project's
  `clientName` and `projectName` and (if applicable) `taskName` on each entry row;
  renaming the client/project/task MUST update those rendered labels on the next
  read.

**Client Detail — Tabs**

- **FR-040**: The Client Detail panel MUST expose three tabs: **Overview**,
  **Projects**, **Time Logged**. The default tab on selecting a client is
  **Projects**. The active tab MUST be preserved while the user navigates between
  clients within the same session.
- **FR-041**: The **Overview** tab MUST show client contact info (name, industry,
  email, phone, website, notes) and the lifetime stats from FR-003.
- **FR-042**: The **Projects** tab MUST render project cards in order: first by
  status group (`active`, `on-hold`, then `completed` and `archived` only when the
  toggle is on), then by `deadline` ascending within each group.
- **FR-043**: The **Time Logged** tab MUST list, per project for the selected
  client, `projectName`, `hours` (total), `billableHours`, `nonBillableHours`, and
  `amount`. A summary row MUST show the same five totals across all of the
  client's projects.

**Cross-cutting**

- **FR-050**: All write operations (create/update for Client, Project, Task) MUST
  validate inputs server-side; the server MUST be the source of truth for all
  derived values (`loggedHours`, `loggedAmount`, `billableHours`, `burnPercent`,
  `isOverBudget`, `daysUntilDeadline`, client lifetime stats). The UI MAY render
  optimistic updates but MUST reconcile with the server response.
- **FR-051**: Every Client, Project, and Task MUST be owned by exactly one user.
  No user can read or write another user's clients, projects, or tasks. (Multi-user
  workspaces are Phase 2.)
- **FR-052**: Empty states MUST be provided for: no clients, client with no
  projects, project with no tasks, client with no time logged. Each empty state
  MUST include the relevant primary action (e.g., "New client", "Add project",
  "Add task").
- **FR-053**: The section MUST be keyboard-navigable: tab order moves through the
  client list, the detail tabs, then the action buttons and project cards. Status
  dropdowns, form fields, and action buttons MUST have accessible labels. The
  section MUST pass the same automated a11y gate (zero serious/critical violations)
  that Specs 001 and 002 already enforce.
- **FR-054**: The mobile layout (narrow viewport) MUST stack the two panels: the
  detail panel slides over the client list when a client is selected, with a "back
  to clients" affordance. The section MUST remain usable at a 360px viewport width
  (same minimum the Time Tracker spec already enforces).

### Key Entities

- **Client**: A company or individual the user does work for. Carries identity
  (`name`, `industry`, `avatarColor`), contact info (`email`, `phone`, `website`,
  `notes`), an `ownerUserId`, and `createdAt` / `updatedAt` timestamps. Has many
  Projects.
- **Project**: A body of work delivered for a Client. Carries `name`,
  `description`, `status` (active / on-hold / completed / archived), `budget`
  (type + amount), `hourlyRate`, `startDate`, `deadline`, `teamMembers`
  (free-text labels), `colorAccent`, `ownerUserId`, timestamps. Belongs to one
  Client; has many Tasks; has many Time Entries.
- **Task**: A unit of work inside a Project. Carries `name`, `type` (category /
  deliverable), `status` (open / in-progress / done), `billable`, `assignee`
  (free-text label), `estimatedHours`, `dueDate`, timestamps. Belongs to exactly
  one Project; has many Time Entries.
- **TeamMember (Phase 1 surrogate)**: A free-text display label attached to
  projects and as task assignees. **Not** a User account. Spec 006 (Team
  Management) will introduce real User membership and may migrate these labels.
- **Budget (value object)**: `{ type: "time" | "money", amount: positive number }`.
  Immutable per-instance; project edits replace the value rather than mutating it.
- **HealthIndicators (computed)**: `{ burnPercent, isOverBudget, daysUntilDeadline }`,
  derived on every read from the project's time entries and deadline.
- **ClientTimeSummary (computed)**: Per client, `{ totalHours, billableHours,
  nonBillableHours, totalAmount, byProject: ProjectTimeSummaryEntry[] }` powering
  the Time Logged tab.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A new user can go from an empty workspace to a real time entry that
  contributes to a real project's burn bar in **under 3 minutes** (create client →
  create project → start/stop a 1-minute timer against it → see burn bar move).
- **SC-002**: With 50 clients, 200 projects, and 2,000 time entries owned by the
  user, opening the section and selecting any client renders the detail panel
  (Projects tab) in **under 1 second** on a typical broadband connection.
- **SC-003**: Filtering the client list by typing in the search field returns
  matching results within **150 ms** for the dataset in SC-002.
- **SC-004**: A project's burn bar, the Time Logged tab totals, and the client's
  lifetime stats all reflect a newly written time entry within **2 seconds** of
  the entry being saved (no manual reload required).
- **SC-005**: **100%** of computed totals — `loggedHours`, `loggedAmount`,
  `billableHours`, `burnPercent`, `ClientTimeSummary` rows and summary, and
  `Client` lifetime stats — match a hand-computed result over the time entries
  for an audit dataset of at least 100 entries spread across 10 projects.
- **SC-006**: **0 serious or critical** automated accessibility violations on the
  Projects & Clients page across the 1280px and 360px viewports.
- **SC-007**: At least **90%** of new users complete the full client-then-project-
  then-task path on their first attempt (no abandonment), measured by an internal
  task-completion test with 10 first-time users.
- **SC-008**: Users report being able to answer "how much have I billed Client X
  this month?" in **under 30 seconds** without leaving the section.

## Assumptions

- **Single-user data scope.** Each Client / Project / Task is owned by one user;
  multi-tenancy and team membership are Phase 2 (Spec 008) and Phase 1's last spec
  (Spec 006) respectively. "Team members" on a project in this spec are free-text
  labels, not user accounts.
- **No invoicing, no reports.** Generating invoices from time entries is Spec 005.
  Cross-client reporting and PDF/CSV export are Spec 005. The Dashboard's
  aggregate tiles are Spec 004. This spec only delivers the per-client Time Logged
  tab, not the global views.
- **Existing auth surface.** Spec 000 (Foundation) provides identity and JWT; Spec
  001 (Shell) provides routing and the protected section route. This spec consumes
  both without modifying them.
- **Time entries already exist.** Spec 002 (Time Tracker) has shipped the
  TimeEntry / ActiveTimer entities, the timer + manual entry CRUD, the weekly
  timesheet, and the project/task picker UI. This spec replaces the picker's
  data source with real Client/Project/Task records and adds the
  loggedHours/loggedAmount feedback loop on the project side; it does not modify
  the time entry shape itself beyond what Spec 002 already exposes (`projectId`,
  `taskId`, `billable`, `hourlyRate` are already fields).
- **UI is locked.** All visible UI uses the exported components in
  `product-plan/sections/projects-and-clients/`. The shape exposed to those
  components (`ProjectsAndClientsProps`, `Client`, `Project`, `Task`,
  `HealthIndicators`, `ClientTimeSummary`, `ProjectTimeSummaryEntry`) is the
  contract; backend DTOs match this shape exactly.
- **Single currency.** Money budgets and hourly rates are stored and displayed in
  a single currency (configured app-wide); per-client or per-project currency is
  out of scope for Phase 1.
- **Date-only fields.** `startDate`, `deadline`, `dueDate` are date-only (no time
  portion). `daysUntilDeadline` is computed in the user's local time zone (the
  same zone the Time Tracker already establishes for week boundaries).
- **Soft delete in schema, not in UI.** Following the constitution's
  forward-compatibility rule (GUID IDs, UpdatedAt, IsDeleted), the persistence
  layer supports soft delete for sync-ready storage, but **no delete/archive-to-
  trash actions** are exposed in this spec's UI. `archived` status is the
  user-facing "put away" mechanism.
- **No bulk operations.** No bulk client import, no bulk status change, no bulk
  task creation. One client / project / task at a time via the exported forms.
- **No project templates.** Each project is created from scratch; templating
  ("create project from template") is out of scope.
- **No file attachments.** Projects and tasks do not carry file attachments,
  links collections, or comments in this spec.

## Dependencies

- **Spec 000 — Foundation**: identity, persistence, DI, validation, logging,
  test scaffolding.
- **Spec 001 — Shell**: protected route, navigation entry, layout, a11y CI gate.
- **Spec 002 — Time Tracker**: TimeEntry / ActiveTimer entities and APIs whose
  data this spec aggregates; project/task picker UI whose data source this spec
  replaces.

## Out of Scope (Phase 1, future specs)

- Invoicing from time entries (Spec 005).
- Cross-client reports and PDF / CSV export (Spec 005).
- Dashboard aggregate tiles, activity feed, weekly charts (Spec 004).
- Real team-member user accounts, roles, attendance, time-off approvals
  (Spec 006).
- Multi-tenancy / workspaces (Spec 008).
- Project templates, bulk import, file attachments, comments, custom fields.
- Multi-currency, currency conversion, tax rules.
- Recurring projects, recurring tasks, subtasks, task dependencies, Gantt views.
- Project archival to a trash bin with restore (the `archived` status covers the
  user-facing need).
