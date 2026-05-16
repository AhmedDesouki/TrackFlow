# Feature Specification: Spec 002 — Time Tracker

**Feature Branch**: `003-time-tracker`
**Created**: 2026-05-15
**Status**: Draft
**Input**: User description: "Phase 1 — MVP Foundation Spec 002 — Time Tracker ONLY"
**Roadmap reference**: `ROADMAP.md` → Phase 1 → Spec 002 — Time Tracker
**Source instructions**: `product-plan/instructions/incremental/02-time-tracker.md`, `product-plan/sections/time-tracker/README.md`, `product-plan/sections/time-tracker/types.ts`, `product-plan/sections/time-tracker/tests.md`

## Clarifications

### Session 2026-05-15

- Q: How are `Project` and `Task` entities owned across Spec 002 and Spec 003 — does the Time Tracker create them, or does it consume what Spec 003 builds? → A: **Spec 002 introduces a minimal `Project` and `Task` entity** (`Project`: id, name, color, optional defaultHourlyRate; `Task`: id, name, isBillable) plus a lightweight "Manage projects" affordance inside the Time Tracker so users can create, rename, and soft-delete the bare minimum needed to track time. Spec 003 — Projects and Clients later **extends** the same entities with `Client`, `description`, `status`, `budget`, `deadline`, and `teamMembers`, and ships the full Projects & Clients section UI. This keeps Spec 002 independently demoable, makes Spec 003 a true extension rather than a prerequisite, and preserves the `types.ts` data-shape contract from day one.
- Q: What happens to an active timer when the user closes the browser tab, signs out on another device, loses network, or otherwise disappears for an extended period? → A: **No auto-pause and no auto-stop.** The server-recorded `startedAt` is the single source of truth; the timer keeps accumulating elapsed time until the user explicitly stops it, even across a weekend. The system MUST NOT impose a server-side auto-stop threshold in this spec. A user who unintentionally leaves a timer running recovers by stopping it and inline-editing the resulting entry's end time via FR-009. A "long-timer" UX banner is deliberately deferred to a later UX-polish spec so this spec's surface remains minimal.
- Q: When a user edits a timesheet cell whose underlying day already has one or more time-stamped entries for that project + task, how does the system reconcile? → A: **Replace-with-single-bucket-entry, with a confirmation step for multi-entry replacements.** The conflicting entries are replaced by a single new entry whose duration equals the new cell value (start time = `09:00` in the user's local time zone, end time = start + duration). Descriptions are concatenated as `"Merged from N entries: …"` when `N ≥ 2`; the original description is preserved verbatim when `N = 1`. The billable flag defaults to the task's billable setting; the captured hourly rate is a snapshot of the project's `defaultHourlyRate` at replacement time. When the operation would replace two or more entries, an explicit confirmation step disclosing the replacement count MUST be shown before the change is persisted; single-entry replacements save silently. This makes the timesheet a genuinely first-class editing surface for the agency / contractor weekly-timesheet workflow without silently destroying multi-session data.

## User Scenarios & Testing *(mandatory)*

> The "users" for this spec are signed-in TrackFlow users — freelancers, agency members, students, and remote workers — who have already completed Spec 001 — Shell and have arrived inside the authenticated shell. The Time Tracker is the destination behind the `/time-tracker` sidebar item that Spec 001 left as a placeholder. Until this spec ships, no work hours can be recorded in TrackFlow, which means every downstream Phase 1 spec (Projects & Clients, Dashboard, Reports & Invoices, Team Management) has no data to operate on.

### User Story 1 — Live timer captures today's work in one click (Priority: P1)

A signed-in user opens the Time Tracker, clicks **Start** in the timer panel, types a short description and selects a project and task while the timer runs, then clicks **Stop**. The completed entry appears at the top of today's activity timeline with the exact start time, end time, duration, project, task, billable flag, and (when billable) the hourly rate snapshot and earnings.

**Why this priority**: This is the single end-to-end slice that proves the entire spec works. It exercises the persisted active-timer state, the API write path, the timeline query path, the insights computation, and the constitutional rules (LINQ projections, soft-delete schema, GUIDs, `UpdatedAt`). With only this story implemented, every TrackFlow user can already track billable work.

**Independent Test**: From inside the authenticated shell, navigate to `/time-tracker`, click **Start**, wait an arbitrary interval, click **Stop**, and confirm a new entry appears in today's timeline reflecting the elapsed interval, that the insights sidebar increments to match, and that reloading the page preserves the entry.

**Acceptance Scenarios**:

1. **Given** a signed-in user on `/time-tracker` with no active timer, **When** they click **Start**, **Then** a new active timer is recorded, the panel shows a running elapsed-time display in `HH:MM:SS` format, and the **Start** control is replaced by **Stop**.
2. **Given** an active timer, **When** the user selects a project from the dropdown, **Then** the chosen project (and the task, if selected) becomes associated with the running timer without stopping the elapsed-time count.
3. **Given** an active timer assigned to a billable project with a non-null hourly rate, **When** the user toggles **billable** to off, **Then** the panel hides the live earnings figure and the eventual entry is recorded as non-billable with no rate snapshot.
4. **Given** an active timer that has accumulated at least one second of elapsed time, **When** the user clicks **Stop**, **Then** the active timer is cleared, a new completed time entry appears as the most recent row in today's timeline, and the insights sidebar's total/billable/earnings figures update to include it.
5. **Given** an active timer is running, **When** the user reloads the browser or navigates away and returns to `/time-tracker`, **Then** the same timer is still shown as running with an elapsed-time display continuous with the elapsed time it would have shown had the page not been reloaded.

---

### User Story 2 — Log a past block of time as a manual entry (Priority: P2)

A signed-in user who forgot to start the timer chooses **Add entry** on the activity timeline, enters a description, picks the start time and end time, optionally assigns a project and task, sets the billable flag, and saves. The new entry is inserted into the timeline at the correct chronological position with all derived values (duration, earnings if billable) computed.

**Why this priority**: Real users never have a perfect timer day; manual entry is the recovery valve that prevents users from abandoning the product after one missed timer. Once the live-timer story (P1) exists, manual entry is the next-most-used flow and is required for the Phase 1 deliverable.

**Independent Test**: From the timeline, open the **Add entry** affordance, fill in a start time, end time, and description for a past block of today, save, and confirm the entry renders in the correct chronological position in the timeline with the right duration and earnings.

**Acceptance Scenarios**:

1. **Given** the activity timeline is visible, **When** the user activates **Add entry** and submits a valid form (start time strictly before end time, both on today, optional project/task, optional description), **Then** a new completed time entry is created, the timeline re-renders with the entry placed in chronological order, and the insights sidebar reflects it.
2. **Given** the **Add entry** form, **When** the user submits with end time before or equal to start time, **Then** field-level validation prevents submission and explains the constraint.
3. **Given** the **Add entry** form, **When** the user submits an entry whose interval overlaps an existing completed entry or the currently running timer, **Then** the user sees a clear inline warning identifying the conflict and the entry is NOT saved until the user adjusts the interval.
4. **Given** the user has selected a billable project with a default rate, **When** they create a manual entry against that project with billable on, **Then** the entry's hourly rate is captured as a snapshot at the moment of creation (not as a live reference to the project's rate) so future rate changes do not retroactively rewrite the entry.

---

### User Story 3 — Edit and delete completed entries inline (Priority: P2)

A signed-in user spots an entry in the activity timeline that needs a correction — a wrong description, a wrong project, a wrong billable flag, or a wrong interval. They click the field directly on the row, edit it in place, and confirm. To remove an entry, they open the row's action menu, choose **Delete**, and confirm. The timeline and insights sidebar update to reflect the change.

**Why this priority**: Mistakes are inevitable. Without an in-place edit and a confirmable delete, users have to discard and re-create entries, which is hostile and produces worse data. Once entries exist (P1) and can be entered manually (P2), correction is the third required leg of the time-entry CRUD.

**Independent Test**: With at least one completed entry in the timeline, click its description, change it, press Enter, and confirm the new value is shown after the row settles. Then open the row's action menu, delete it, and confirm the entry no longer appears in the timeline and the insights sidebar decrements.

**Acceptance Scenarios**:

1. **Given** a completed entry in the timeline, **When** the user clicks the description field, **Then** the field becomes editable in place with no modal or page navigation.
2. **Given** an in-place edit on an entry, **When** the user changes the value and presses Enter or blurs to a new value, **Then** the entry is persisted with the new value and the row re-renders with the saved value; the insights sidebar updates if the change affects totals or earnings.
3. **Given** an in-place edit, **When** the user blurs without changing the value (or presses Escape), **Then** no save call is made and the row returns to its display state.
4. **Given** an entry whose interval is edited so that it overlaps another entry or the active timer, **Then** the save is rejected with the same conflict message as on creation, and the original interval is restored on the row.
5. **Given** a user activates **Delete** on a row, **When** they confirm the deletion in a confirmation step, **Then** the entry is removed from the timeline, the insights sidebar decrements accordingly, and the entry is soft-deleted server-side (the row is not returned by any subsequent query but the underlying record is retained per the architectural rule on soft-delete).

---

### User Story 4 — Act on a detected untracked-time gap (Priority: P3)

The system surfaces a card on the activity timeline whenever there is an interval of untracked time greater than 15 minutes between two completed entries on today (or between the last entry and the current moment, when no timer is running). The user clicks **Log this time** on the card to convert the gap into a new time entry pre-filled with the gap's start time and end time, or they dismiss the card to hide it.

**Why this priority**: Gap detection turns an after-the-fact memory exercise ("what was I doing between 1pm and 2pm?") into a one-click logging action. It is a quality-of-life feature that meaningfully improves daily totals but the product is usable for a day without it.

**Independent Test**: With at least two completed entries on today separated by more than 15 minutes of untracked time, confirm a gap card renders between them showing the gap's duration. Click **Log this time** and confirm a new entry is created spanning exactly the gap's interval. As an alternate path, dismiss a gap card and confirm it does not re-appear during the same session.

**Acceptance Scenarios**:

1. **Given** two completed entries on today separated by an interval strictly greater than 15 minutes with no other entries between them, **When** the timeline renders, **Then** a single gap card appears between those entries showing the gap's duration in a `Nh Nm` or `Nm` label and the time range.
2. **Given** a gap card is visible, **When** the user activates **Log this time** and confirms the resulting entry form (with start/end pre-filled to the gap's interval and editable description/project/task/billable), **Then** a new entry is created at the gap's interval, the gap card disappears, and the insights sidebar updates.
3. **Given** a gap card, **When** the user dismisses it without logging, **Then** the card disappears for the remainder of the session and is not re-surfaced after a page reload within the same calendar day.
4. **Given** two completed entries separated by exactly 15 minutes or less, **Then** no gap card is rendered between them.

---

### User Story 5 — Weekly timesheet bulk entry (Priority: P3)

A signed-in user clicks the **Timesheet** tab and sees a grid for the current week: Mon–Sun columns across the top, project + task rows down the side, and editable hour cells in the middle. They click a cell, type a number of hours (decimal allowed, e.g. `3.5`), press Enter or Tab, and the cell saves. Row totals, column totals, and weekly totals re-compute. The user can move between weeks with previous/next controls.

**Why this priority**: Some users — particularly agency members and contractors filing weekly timesheets — think about time in days/hours rather than start/stop intervals. The timesheet view is the second view of the same data and is part of the Phase 1 deliverable, but the timeline alone (P1+P2+P3) is enough to ship the spec's primary value proposition.

**Independent Test**: From the **Timesheet** tab on the current week, edit a single cell to a non-zero hour value, press Enter, and confirm the value saves, the row and column totals update, and the same value persists after a page reload.

**Acceptance Scenarios**:

1. **Given** the user clicks the **Timesheet** tab from the Tracker view, **When** the grid renders, **Then** it shows the current week (Monday through Sunday) with one row per distinct project + task pair the user has logged time against in this week, plus an explicit affordance to add a row for a project + task pair the user has not logged time against this week yet.
2. **Given** a timesheet cell, **When** the user enters a numeric value with up to 0.25-hour precision and confirms (Enter or Tab), **Then** the cell saves, the row total / column total / week total recompute, and the underlying time records for that project + task + day reflect the change.
3. **Given** a timesheet cell that already corresponds to one or more existing entries on that day for that project + task pair, **When** the user edits the cell to a different total, **Then** the existing entries are replaced by a single new entry whose duration equals the new cell value (start time = `09:00` in the user's local time zone, end time = start + duration); descriptions are concatenated as `"Merged from N entries: …"` when N ≥ 2 and preserved verbatim when N = 1; the billable flag defaults to the task's billable setting; the captured hourly rate is a snapshot of the project's `defaultHourlyRate` at replacement time. When the operation would replace two or more entries, an explicit confirmation step disclosing the replacement count MUST be shown before the change is persisted; single-entry replacements save silently.
4. **Given** the timesheet is on the current week, **When** the user clicks **Previous week**, **Then** the grid re-renders the immediately prior week as read-only-but-editable history (no concept of locked weeks in this spec; locking is deferred to Spec 006 — Team Management or later).
5. **Given** a row whose hours sum to zero across all seven days, **When** the user navigates away and back, **Then** the empty row is no longer surfaced unless the user explicitly added it via the row affordance.

---

### Edge Cases

- **Single active timer per user**: At most one timer may be running per user account at any time. Attempting to **Start** while a timer is already running on the same account (e.g., from another browser tab) MUST return the existing active timer rather than creating a second one, so two tabs converge on the same elapsed time.
- **Stop with zero elapsed seconds**: If the user clicks **Stop** within the same second as **Start**, the resulting entry is rejected and the user remains in the running-timer state. Zero-duration entries are not created by the live-timer path. (Manual entries with start time equal to end time are also rejected; see US2 AC2.)
- **Timer running across midnight (user's local day boundary)**: A timer started before the local-day rollover and stopped after MUST result in a single entry whose interval crosses the day boundary. The activity timeline groups by the local-day of `startedAt`; the timesheet attributes hours to each affected day proportionally. The insights sidebar continues to reflect the user's current local day only.
- **Timer running across week boundary**: Same principle as midnight: the entry spans the week boundary as a single entry; the timesheet attributes hours per day correctly.
- **Long-running timer**: If a timer's elapsed time exceeds 24 hours (e.g., user started it Friday and forgot it all weekend), the elapsed display continues to render correctly (`HH:MM:SS` may exceed `23:59:59`, e.g. `49:12:00`) and the entry is still saved on stop. No server-side auto-stop threshold is imposed in this spec; recovering a forgotten timer is the user's responsibility, supported by the inline-edit path in US3 / FR-009.
- **Editing an entry's hourly rate**: The hourly rate on a billable entry is a snapshot captured at create-time, not a live reference. Editing the project's default rate later (in Spec 003 or beyond) does NOT retroactively rewrite earnings on past entries. Users may explicitly edit an entry's stored rate via the inline editor.
- **Project or task deleted while a timer is running for it**: A signed-in user MAY soft-delete a project or task via the lightweight management affordance introduced by this spec. If the deleted project is the one referenced by the active timer, the deletion MUST detach the timer's project reference (and task reference, if any) rather than orphan the timer; the timer continues to run with no project assigned. Completed entries that reference a soft-deleted project KEEP their reference and continue to render the project's name and color — soft-deleted projects are still readable, only not selectable in dropdowns going forward.
- **Currency**: The insights sidebar shows estimated earnings in a single currency. For Phase 1, the currency is **USD** across the board; multi-currency is out of scope.
- **No information leak across users**: Every endpoint introduced by this spec MUST scope its query to the authenticated user's identity; no cross-user data may be returned, ever.
- **Soft delete**: Deleting a time entry sets `IsDeleted = true` and updates `UpdatedAt` per Constitution Principle VIII. Soft-deleted entries MUST NOT be returned by the timeline, timesheet, insights, or any future read endpoint.
- **Gap card persistence across sessions**: Dismissing a gap card hides it for the rest of the calendar day. Dismissals do NOT survive past the local-day rollover.
- **Empty states**: With no entries today and no active timer, the timeline renders an empty state with an **Add entry** affordance. With no projects available, the timer can still start; the project dropdown shows an empty-state message with a one-click affordance to create the user's first project inline via the lightweight management surface introduced in FR-028a.

## Requirements *(mandatory)*

### Functional Requirements

**Active timer**

- **FR-001**: A signed-in user MUST be able to start a live timer with a single action from the timer panel. Starting a timer creates a server-side active-timer record bound to the user, with `startedAt` set to the server's clock at the moment of start.
- **FR-002**: At most one active timer MUST exist per user account at any time. A start request while a timer is already running for the same user MUST return the existing timer (idempotent start) rather than creating a duplicate.
- **FR-003**: A signed-in user MUST be able to stop the currently running timer with a single action. Stopping the timer atomically (a) clears the active-timer record, (b) creates a new completed time entry whose interval is the active-timer's `startedAt` through the server's clock at the moment of stop, and (c) returns the newly created entry to the client so the timeline can be updated.
- **FR-004**: A signed-in user MUST be able to update the running timer's description, project, task, and billable flag without stopping it. Updates take effect immediately and are reflected in the eventual completed entry.
- **FR-005**: The timer panel MUST render the elapsed time in `HH:MM:SS` format, derived continuously from the active timer's `startedAt` and the user's clock. Reloading the page MUST resume the same elapsed-time count seamlessly.
- **FR-006**: An active timer MUST keep accumulating elapsed time based on the server-recorded `startedAt` until the user explicitly stops it. Closing the browser tab, signing out, switching devices, or losing network connectivity MUST NOT pause, stop, or otherwise alter the timer's state — the server is the single source of truth for elapsed time. The system MUST NOT impose a server-side auto-stop threshold in this spec. A user who unintentionally leaves a timer running recovers by stopping it and inline-editing the resulting entry's end time via FR-009.
- **FR-007**: Stopping a timer with strictly zero elapsed seconds MUST NOT create a time entry; the user remains in the running state and receives a clear inline message that some time has to elapse before stop.

**Time entries (CRUD)**

- **FR-008**: A signed-in user MUST be able to create a manual time entry by supplying a start time, an end time (strictly after start), an optional description, an optional project and task, and a billable flag. The server MUST compute and persist `durationSeconds` and (when billable) a snapshot of the hourly rate at create-time and the derived `earnings`.
- **FR-009**: A signed-in user MUST be able to edit a completed time entry's description, project, task, billable flag, hourly rate, and interval (start/end) in place from the timeline row. Edits MUST update `UpdatedAt` and recompute any derived fields server-side.
- **FR-010**: A signed-in user MUST be able to soft-delete a completed time entry from the timeline row's action menu, with an explicit confirmation step.
- **FR-011**: Manual entry creation and inline-edit operations MUST validate that:
  - the entry's start time is strictly before its end time,
  - the entry's interval does NOT overlap any other non-deleted time entry of the same user,
  - the entry's interval does NOT overlap the user's active timer (if one is running).
  - A request that fails any of these MUST return a clear validation error identifying the conflicting entry or timer.
- **FR-012**: All time entries MUST carry a server-generated GUID identifier, a `UserId`, an `IsDeleted` flag (default `false`), and an `UpdatedAt` timestamp, per Constitution Principle VIII.

**Activity timeline (today's view)**

- **FR-013**: The activity timeline MUST list the user's completed time entries for the user's current local day in reverse chronological order (most recent first), with rows rendering project name, project color accent, task name (if assigned), description, start–end time, duration, billable flag, and earnings (if billable). Soft-deleted entries MUST NOT be returned.
- **FR-014**: The activity timeline's notion of "today" is anchored to the user's calendar day. For Phase 1, the calendar day is computed from the **browser's local time zone** (`Intl.DateTimeFormat().resolvedOptions().timeZone`). A user-set workspace time zone is deferred to a later spec.
- **FR-015**: When a timer is currently running, the timer panel and the insights sidebar MUST reflect its elapsed-time and projected-earnings contribution live, but the running timer's entry MUST NOT appear in the timeline list until it is stopped.

**Gap detection**

- **FR-016**: The server MUST compute and return gap suggestions for the user's current local day. A gap is the contiguous interval between two adjacent completed time entries (or between the last completed entry and the current moment when no timer is running) whose duration strictly exceeds 15 minutes. Each gap suggestion carries the bounding entry IDs, the start time, the end time, the duration, and a short human label (e.g., `45 min untracked`).
- **FR-017**: Gap suggestions MUST be re-derived from the current set of non-deleted entries on every read; they are NOT a stored entity. Logging a gap MUST result in the corresponding suggestion no longer being returned on the next read.
- **FR-018**: A user MUST be able to dismiss a specific gap suggestion. Dismissals MUST be honored for the rest of the user's current calendar day and MUST NOT survive into the next day. (The mechanism — server-stored or client-stored — is an implementation detail, but the behavior is observable.)

**Insights sidebar (live stats)**

- **FR-019**: The insights sidebar MUST display, for the user's current local day: total seconds tracked, billable seconds, non-billable seconds, billable ratio (`billableSeconds / totalSeconds`), estimated earnings, the currency (USD for Phase 1), and a flag indicating whether the currently running timer's contribution is included.
- **FR-020**: When a timer is running and assigned to a billable project with a non-null hourly rate, the insights sidebar's `totalSeconds`, `billableSeconds`, `billableRatio`, and `estimatedEarnings` MUST update at least once per second on the client to reflect the still-accumulating elapsed time, even though the underlying server values change only on `Start` / `Stop` / `Update`.
- **FR-021**: With no entries and no running timer for the day, the insights sidebar MUST render zero values without an error state (`0h`, `0%`, `$0`).

**Weekly timesheet (grid view)**

- **FR-022**: A signed-in user MUST be able to switch between **Tracker** and **Timesheet** views via the tab control at the top of the Time Tracker. The view choice MUST be reflected in the URL (e.g., `/time-tracker?view=tracker` and `/time-tracker?view=timesheet`) so that a page reload preserves the chosen view.
- **FR-023**: The timesheet view MUST render a grid for the user's current local week (Monday through Sunday) with one row per distinct project + task pair the user has any non-deleted time logged against in that week, plus the affordance described in FR-024.
- **FR-024**: A signed-in user MUST be able to add a timesheet row for a project + task pair they have not yet logged time against this week. The row appears with zero hours in every day and becomes editable.
- **FR-025**: A signed-in user MUST be able to edit a single cell of the timesheet grid to a numeric hours value (zero or positive, decimal allowed with 0.25-hour precision — e.g., `0.25`, `1.5`, `3.75`). The cell saves on Enter or Tab. Row totals, column totals, and the week total MUST recompute on save.
- **FR-026**: A timesheet-cell edit that conflicts with one or more existing non-deleted time entries on that day for that project + task MUST replace those entries with a single new entry whose duration equals the new cell value. The replacement entry's start time is `09:00` in the user's local time zone; its end time is `start + duration`; its description is the verbatim original description when exactly one entry is replaced, or `"Merged from N entries: <concatenation>"` when two or more entries are replaced; its billable flag defaults to the task's billable setting; and its captured hourly rate is a snapshot of the project's `defaultHourlyRate` at replacement time. When the operation would replace **two or more** entries, the user MUST be shown an explicit confirmation step that discloses the replacement count before the change is persisted; single-entry replacements save silently. Replaced entries are soft-deleted per Constitution Principle VIII; they are excluded from every read endpoint but the underlying records are retained.
- **FR-027**: A signed-in user MUST be able to navigate to the previous and next weeks via controls on the timesheet view. There is no concept of a locked week in this spec; historical and future weeks are equally editable. (Locking will be revisited in Spec 006 — Team Management.)

**Projects & tasks (scope boundary with Spec 003)**

- **FR-028**: The Time Tracker MUST introduce minimal `Project` and `Task` entities as the owning records that time entries reference. The minimal `Project` carries a stable identifier, a display name, a color accent (chosen from the locked design palette), and an optional default hourly rate. The minimal `Task` (one-to-many under a project) carries a stable identifier, a display name, and a billable flag. The optional `clientName` field on the `ProjectOption` shape in `types.ts` MUST be populated as `null` until Spec 003 — Projects and Clients introduces clients; all other contract fields are populated by this spec.
- **FR-028a**: A signed-in user MUST be able to manage their projects and tasks through a lightweight affordance reachable from the Time Tracker. The affordance MUST allow them to (a) create a new project with a name, a color, and an optional default hourly rate; (b) rename a project; (c) soft-delete a project; (d) add a task to a project with a name and a billable flag; (e) rename a task; (f) soft-delete a task. Reordering, archiving, status, budget, deadline, client association, and team membership are explicitly out of scope and are introduced by Spec 003.
- **FR-028b**: Spec 003 — Projects and Clients MUST extend the same `Project` and `Task` entities introduced here (adding `clientId`, `description`, `status`, `budget`, `deadline`, `teamMembers`, etc.) rather than introducing parallel entities. The data-shape contract that the Time Tracker consumes is forward-compatible with that extension.
- **FR-029**: A time entry's reference to a project and task MUST be a stable identifier link, not a denormalized snapshot of the project/task name. The API response that surfaces the entry MAY include the project's and task's display name and color for the UI's convenience (per `types.ts`), but those fields MUST be projected from the project/task records at query time so that renames are reflected without rewriting old entries.

**API contract & data shapes**

- **FR-030**: The backend API MUST expose endpoints sufficient to power the operations listed above. The exact verbs, paths, and payload schemas are an implementation detail of the plan, but every response payload MUST conform exactly to the TypeScript interfaces in `product-plan/sections/time-tracker/types.ts` and the shared interfaces in `product-plan/data-shapes/overview.ts`. Property names MUST be camelCase; no extra properties and no missing properties relative to the UI contract.
- **FR-031**: All entity-to-DTO mapping MUST be performed via LINQ projections at the EF Core query level. No third-party object mapper may be used; no mapping code may run after `.ToListAsync()` / `.FirstOrDefaultAsync()`. This is non-negotiable per Constitution Principle IV.
- **FR-032**: Every endpoint MUST scope its query to the authenticated user. A request without a valid session MUST be rejected with the standard 401 response established in Spec 000 — Foundation.

**Routing, navigation, and persistence**

- **FR-033**: The `/time-tracker` route registered by Spec 001 — Shell MUST resolve to the Time Tracker feature rather than the section placeholder. The page MUST render inside the existing `AppShell` and continue to highlight the **Time Tracker** sidebar item as active.
- **FR-034**: Switching between Tracker and Timesheet views MUST NOT remount the shell. Both views share the same insights sidebar and the same active-timer state.
- **FR-035**: All time-tracker state — completed entries, active timer, insights, timesheet — MUST be persisted server-side. The client MUST NOT hold time entries only in memory; reloading the browser MUST recover the full server state.

**Design system fidelity & constitutional compliance**

- **FR-036**: Every UI component rendered by this spec — `TimeTracker`, `TimerPanel`, `ActivityTimeline`, `TimeEntryRow`, `GapCard`, `InsightsSidebar`, `TimesheetView` — MUST be sourced from `product-plan/sections/time-tracker/components/` without modification. No new section-level components may be invented (Constitution Principle VII).
- **FR-037**: Domain entities introduced by this spec — at minimum `TimeEntry` and an `ActiveTimer` (or its equivalent) — MUST be rich models that own their invariants (e.g., the rule that end is strictly after start, that an active timer cannot stop with zero elapsed seconds), per Constitution Principle II. Application services orchestrate; they do not host domain logic.
- **FR-038**: Value objects MUST be used for the semantically-rich concepts that appear in this spec: at minimum `TimeRange` (start + end, with invariant `end > start`) and `Money` (amount + currency). These are reusable in Spec 003 and beyond.
- **FR-039**: Every new service introduced by this spec MUST be registered through the per-layer extension methods (`AddApplicationServices`, `AddInfrastructureServices`) and resolved by constructor injection. No `new` operator for services. (Constitution Principle III.)
- **FR-040**: Backend tests for this spec MUST follow the layer discipline: pure unit tests on the Domain layer (entities and value objects), unit tests on Application services with mocked repository interfaces, integration tests on the API against a real SQL Server database via `WebApplicationFactory` (mocked persistence is forbidden). Frontend tests MUST cover the user flows enumerated in `product-plan/sections/time-tracker/tests.md`.

**Accessibility**

- **FR-041**: Every screen introduced by this spec — the Tracker tab, the Timesheet tab, and any modals or popovers introduced (e.g., the manual-entry form, the delete-confirmation prompt) — MUST conform to WCAG 2.1 Level AA. Conformance MUST be verified by the automated accessibility check that Spec 001 — Shell put on CI; the build MUST fail on any new Level AA violation introduced by this spec.
- **FR-042**: The timer **Start** / **Stop** control MUST have an accessible name that reflects its current state, and the elapsed-time display MUST be exposed to assistive technology (e.g., as an `aria-live="polite"` region) so screen-reader users hear meaningful progress without being spammed.
- **FR-043**: The timesheet grid MUST be keyboard navigable. Tab and arrow keys MUST move focus between cells; Enter MUST commit an edit; Escape MUST cancel an edit and restore the prior value.

### Key Entities

This spec introduces the first business-domain entities in TrackFlow. They are deliberately narrow; richer entities (Project budgets, Client contact info, etc.) are scoped to Spec 003 and later.

- **TimeEntry** — A completed unit of recorded work. Carries: server-generated GUID, the owning user's identifier, an immutable start time, an immutable-after-creation end time (editable via FR-009), a derived duration in seconds, a free-text description, an optional project reference, an optional task reference, a billable flag, an optional captured hourly rate (snapshot at create-time, in Money), the derived earnings (in Money) when billable, the `UpdatedAt` timestamp, and the `IsDeleted` flag. The interval is owned by a `TimeRange` value object enforcing `end > start`.
- **ActiveTimer** — At most one per user. Represents an in-flight timer that has not yet been stopped. Carries: server-generated GUID, the owning user's identifier, an immutable start time, an editable description, an optional project reference, an optional task reference, a billable flag, an optional captured hourly rate, and `UpdatedAt`. There is no end time; stopping the timer converts it into a `TimeEntry` and removes the `ActiveTimer`. Modeled as a separate entity (rather than a flag on `TimeEntry`) because its invariants and lifecycle differ.
- **GapSuggestion** — A derived, non-stored view computed at query time from the gaps between adjacent non-deleted time entries on the user's current local day. Carries the bounding entry IDs, the start time, the end time, the duration, and a short label. Not an entity — has no GUID-on-disk and no persistence.
- **InsightsSummary** — A derived, non-stored view aggregated at query time from the user's current local day's non-deleted entries plus the active timer's contribution. Carries the date, total seconds, billable seconds, non-billable seconds, billable ratio, estimated earnings, currency, and an "active timer included" flag.
- **TimesheetWeek** — A derived, non-stored view aggregated at query time from the user's current local week's non-deleted entries. Carries the week's starting Monday, the list of day labels, and a list of `TimesheetRow` views — each carrying a project reference, a task reference, an array of seven decimal-hour values (Mon through Sun), and a derived billable flag.
- **Project** — The minimal owning record for time entries introduced by this spec. Carries: server-generated GUID, the owning user's identifier, a display name, a color accent (drawn from the locked design palette), an optional default hourly rate (in `Money`), `UpdatedAt`, and `IsDeleted`. Spec 003 — Projects and Clients will extend this entity with `clientId`, `description`, `status`, `budget`, `deadline`, and `teamMembers`; this spec does NOT pre-emptively model those fields.
- **Task** — A unit-of-work container belonging to a `Project`. Carries: server-generated GUID, the parent project's identifier, a display name, a billable flag, `UpdatedAt`, and `IsDeleted`. Spec 003 will extend with `type`, `status`, `assignee`, `dueDate`, and estimated / logged hours; this spec does NOT pre-emptively model those fields.
- **Value objects** — `TimeRange` (start + end), `Money` (amount + ISO 4217 currency code). Both are introduced here and re-used across later specs.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A signed-in user can start a timer, see it counting up, stop it, and see the resulting entry on the timeline in under 10 seconds end-to-end on a typical broadband connection. The timer's elapsed-time display updates at least once per second.
- **SC-002**: A signed-in user can manually log a past block of work in under 30 seconds from clicking **Add entry** to seeing the entry on the timeline.
- **SC-003**: A signed-in user can correct a wrong description on a completed entry in under 5 seconds without a modal or page navigation, and the corrected value is reflected in the timeline and in the insights sidebar.
- **SC-004**: 100% of attempts to create or edit an entry whose interval overlaps another non-deleted entry or the active timer are rejected before persistence with a clear error identifying the conflict.
- **SC-005**: At most one active timer ever exists per user account at any time. With a timer running in Browser Tab A, attempting to start a timer from Tab B converges Tab B onto the same running timer rather than creating a second one.
- **SC-006**: After a browser reload, all time-tracker state — the active timer, today's timeline, today's insights, the current week's timesheet — re-hydrates from the server identical to its pre-reload state.
- **SC-007**: A gap card appears for every interval strictly greater than 15 minutes of untracked time between adjacent completed entries on the user's current local day, and never for intervals of 15 minutes or less. Logging or dismissing a gap card removes it within the same calendar day; the gap dismissal is forgotten the next local day.
- **SC-008**: The insights sidebar's totals match the sum of the visible entries plus (if a billable timer is running) the live-incrementing contribution of the active timer, with no observable drift greater than one second per minute of wall-clock time.
- **SC-009**: A signed-in user can switch between the Tracker tab and the Timesheet tab in under 1 second, and the switch is preserved across page reloads via the URL.
- **SC-010**: A signed-in user can save a single timesheet cell edit in under 2 seconds from pressing Enter to seeing the row total update.
- **SC-011**: 100% of API responses introduced by this spec match the TypeScript interfaces in `product-plan/sections/time-tracker/types.ts` exactly — same field names (camelCase), same field types, no missing or extra fields. A contract test enforces this.
- **SC-012**: 100% of entity-to-DTO mapping for endpoints introduced by this spec is performed via LINQ projections at the EF Core query level. Zero post-materialization mapping code exists in the Application or Infrastructure layers for this feature.
- **SC-013**: All screens introduced by this spec pass the automated WCAG 2.1 Level AA accessibility check that Spec 001 — Shell put on CI, with zero new Level AA violations.
- **SC-014**: All Domain entities and value objects introduced by this spec (`TimeEntry`, `ActiveTimer`, `TimeRange`, `Money`) carry pure unit-test coverage of every invariant they enforce. All Application services carry unit-test coverage with mocked repositories. All API endpoints introduced by this spec carry integration-test coverage against a real SQL Server database via `WebApplicationFactory`; zero mocked-persistence tests exist at the API layer.
- **SC-015**: At the close of `/speckit-implement`, the spec ships with a working end-to-end demo that exercises every P1, P2, and P3 user story without any manual workaround.

## Assumptions

- **A-001**: The Time Tracker is reached via the `/time-tracker` route that Spec 001 — Shell registered as a section stub. Authentication, session persistence, the protected-route guard, the user menu, and the navigation chrome all behave per Spec 001 and are not redefined here.
- **A-002**: All times on the wire are ISO-8601 timestamps in UTC; the client converts to the user's browser time zone for display. The notion of "today" and "this week (Mon–Sun)" is computed from the user's browser time zone via `Intl.DateTimeFormat().resolvedOptions().timeZone`. A user-set workspace time zone is deferred to a later spec.
- **A-003**: All earnings figures use **USD** for Phase 1. Multi-currency, currency conversion, and a user-selectable workspace currency are deferred to a later spec. The `currency` field on the wire is always `"USD"` for the Phase 1 product.
- **A-004**: The hourly rate captured on a billable time entry is a snapshot at create-time, not a live reference to the project's default rate. Editing the project's default rate later — in this spec or in Spec 003 — does NOT retroactively rewrite earnings on past entries. Users may explicitly edit an entry's stored rate via the inline editor.
- **A-005**: Time-entry deletion is a soft-delete: `IsDeleted = true`, `UpdatedAt` updated, per Constitution Principle VIII. Soft-deleted entries are excluded from every read endpoint introduced by this spec. Hard deletion is not exposed.
- **A-006**: A single user may have at most one running timer at a time across all of their devices and tabs. Multi-device synchronization of the running timer is achieved by the server holding the authoritative `ActiveTimer` record; both tabs render from the same record. This is consistent with the Phase 3 multi-device sync vision without requiring sync-engine infrastructure now.
- **A-007**: The timesheet grid uses a quarter-hour quantization (`0.25` hour minimum increment). Users entering finer-grained values (e.g., `0.1`) see them rounded to the nearest 0.25 with a visual indication.
- **A-008**: This spec introduces no new authentication endpoints, no new identity model, and no new shell components. It consumes Spec 000 — Foundation's `/api/v1/auth/*` endpoints and `whoami` as defined, and Spec 001 — Shell's `AppShell`, `MainNav`, `UserMenu` chrome unchanged. If anything in this spec requires changes to those contracts, the relevant foundation spec is amended first; this spec does not silently extend them.
- **A-009**: The Time Tracker section components (`TimeTracker`, `TimerPanel`, `ActivityTimeline`, `TimeEntryRow`, `GapCard`, `InsightsSidebar`, `TimesheetView`) are taken from `product-plan/sections/time-tracker/components/` and consumed unmodified per Constitution Principle VII. Wiring the exported components to live data, supplying their callback props, and handling loading/error/empty states is the only permitted frontend work.
- **A-010**: Frontend tests for this spec follow `product-plan/sections/time-tracker/tests.md`. Backend tests follow the per-layer discipline described in FR-040.
- **A-011**: Idle detection, GPS check-in, browser extensions, and any other Phase 3 features are explicitly out of scope. The spec MUST NOT include client-side idle detection or any local-only computation that would later need to be re-implemented on mobile.
