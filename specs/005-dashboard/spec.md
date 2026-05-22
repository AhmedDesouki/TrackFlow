# Feature Specification: Dashboard

**Feature Branch**: `005-dashboard`
**Created**: 2026-05-21
**Status**: Draft
**Input**: User description: "Read ROADMAP.md and create a specification for Phase 1 — MVP Foundation Spec 004 — Dashboard ONLY."

## Overview

The Dashboard is the at-a-glance command center of TrackFlow. It is the route the
user lands on after sign-in and answers three questions in a single bento-grid
view: **"What am I working on right now? How am I doing today and this week? What
needs my attention?"** It composes data from the three Phase 1 specs already
shipped — the running timer and time entries from Spec 002 (Time Tracker) and the
projects, tasks, and budgets from Spec 003 (Projects & Clients) — and renders it
through the exported `Dashboard` shell at `product-plan/sections/dashboard/`.

This spec is **pure aggregation**: it introduces **no new domain entities** and
**no new write surfaces** beyond two small affordances (daily goal preference and
the dashboard route itself). Every tile, chart, project card, and activity-feed
row is a read-only projection of data that already exists in the database. The
dashboard's job is to make those projections fast, correct, accessible, and
visually faithful to the Design OS export.

It also closes a navigation loop: the dashboard becomes the route the shell's
"Dashboard" nav item already points to (Spec 001 wired it as a stub) and the
landing destination for the post-login redirect.

## Clarifications

### Session 2026-05-21

- Q: Where does `DaySummary.goalPercent` come from — is the daily hours goal a
  user preference, a hardcoded constant, or computed from project deadlines? →
  A: **User preference.** A new `dailyHoursGoal` field (positive number,
  default `8`) is added to the `UserPreferences` row Spec 003 introduced.
  `goalPercent` = `min(100, round(daySummary.totalSeconds / (dailyHoursGoal *
  3600) * 100))`. The dashboard surfaces the value read-only; editing the goal
  happens on the user's profile page (out of scope for this spec — only the
  field and the default of 8 are added).
- Q: How are `project-status` activity events sourced — derived at query time
  from current project state, or persisted as event rows? →
  A: **Derived at query time.** Project-status events ("Budget threshold
  reached", "Deadline approaching", "Project over budget") are computed by the
  activity-feed query each time it is requested, using the project's current
  `burnPercent`, `isOverBudget`, and `daysUntilDeadline`. No new event table is
  introduced. Spec 007 (Auth Hardening / Audit) is the right home for a
  persisted event stream; doing it here would invent a Phase 2 surface.
- Q: What happens when the user clicks **Create invoice** or **View all
  activity** in this spec — both target features that ship in Spec 005? →
  A: **Visible-but-deferred.** Both controls remain visible (the exported UI
  shows them) and are keyboard-focusable. Clicking them produces an inline
  toast/notification reading "Invoicing ships in Spec 005" or "Full activity
  log ships in Spec 005" and does not navigate. The callback (`onCreateInvoice`
  / `onViewAllActivity`) fires so analytics/testing can observe the intent. No
  placeholder route, no disabled state, no badge.
- Q: What time window does the activity-feed query consider when sourcing
  real events (time-entries, timer-starts, timer-stops)? →
  A: **Last 30 days.** The time-entry / timer-history projection is
  bounded by `endedAt ≥ now − 30 days` (or `startedAt` for events without
  an `endedAt`). `project-status` synthetic events are computed from
  current project state and are NOT subject to the 30-day bound — they
  always appear when the conditions in FR-052 are met. Rationale: gives
  a stable, indexed query that always returns at least *something*
  useful while keeping the table scan small enough to stay within the
  600 ms p95 budget in SC-002.
- Q: Which timestamp source should `project-status` budget events
  (threshold-reached and over-budget) carry? →
  A: **`now` for all synthetic events.** Every `project-status` event
  (budget-threshold-reached, over-budget, deadline-approaching, overdue)
  carries `timestamp = now` (the dashboard request instant). This drops
  the per-project running-sum projection that would otherwise be
  required to find the entry that crossed the threshold. Synthetic
  events therefore always sort to the top of the feed; the precise
  moment a threshold was crossed lives in the underlying `time-entry`
  rows already in the feed. Tie-breaks among same-timestamp synthetic
  events use the event-type priority defined in FR-052 then by project
  id.
- Q: How often does the dashboard re-fetch from the server when the
  user is idle (no writes, no navigation, no manual refresh)? →
  A: **Poll every 60 seconds while the tab is focused.** The
  dashboard payload is refetched on a 60-second interval whenever the
  tab has focus; polling is paused when the tab is hidden
  (`document.hidden === true`) and resumes (with an immediate refetch)
  on focus return. The 60 s cadence also keeps synthetic-event
  `timestamp = now` (per the previous clarification) fresh enough for
  "Just now" / "Xm ago" labels to remain accurate. Writes from inside
  the dashboard (timer stop, etc.) still trigger immediate invalidation
  per the TanStack Query graph from Spec 003 R-019 — the 60 s poll is
  a backstop, not the primary refresh mechanism. The Timer Card's
  elapsed-time tick is always client-side at 1 Hz (independent of the
  poll).
- Q: What should clicking the **Timer running…** quick-action button
  do when a timer is already running? →
  A: **Route to the Time Tracker** (no second Stop surface on the
  dashboard). The Timer Card's Stop button remains the dedicated
  affordance for stopping the running timer; the quick-action row
  stays a pure navigation row. This matches the Design OS export
  and avoids two competing Stop affordances on the same screen.
  Confirms FR-071 as written.
- Q: If the dashboard endpoint fails (5xx, timeout), what should the
  UI render — full-page error, per-region errors, or stale fallback? →
  A: **Full-page error + retry.** On endpoint failure the whole
  dashboard renders a single error state with an explicit retry
  button (no auto-retry, no last-known-good fallback). Per-region
  skeletons still apply during the initial loading state. Rationale:
  preserves FR-001's single-endpoint contract, avoids splitting the
  LINQ projection into five independent queries (which would multiply
  request count and read cost), and matches the all-or-nothing nature
  of the underlying fetch. Manual retry is preferred over silent
  auto-retry so the user always knows the data they see is fresh.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See What I'm Working On Right Now (Priority: P1)

The user signs in and lands on the dashboard. If a timer is running, the **Timer
Card** at the top-left immediately shows the live elapsed time, project name,
client name, description, billable badge, and accumulating session earnings.
A pulsing "Live" indicator confirms the session is active. If no timer is
running, the same card shows an idle state with a primary "Start timer" call to
action. The user can stop the running timer directly from the card without
leaving the dashboard.

**Why this priority**: The Timer Card is the single most-glanced element of the
product — freelancers open the app many times a day to confirm a session is
still running or to stop it. Until this works end-to-end, the dashboard does
not deliver its core "at-a-glance" promise.

**Independent Test**: With a running timer started from Spec 002, opening the
dashboard shows the live elapsed time incrementing every second, the project /
client labels matching the timer record, and clicking **Stop** ends the session
and instantly flips the card to its idle state. With no running timer, the card
shows the idle state and the **Start timer** button routes to the Time Tracker.

**Acceptance Scenarios**:

1. **Given** the user has no running timer, **When** they open the dashboard,
   **Then** the Timer Card shows "No active timer", elapsed time `00:00:00`,
   the session-earnings strip is hidden, and the **Start timer** quick action
   is rendered in the primary (violet) style.
2. **Given** the user has a running timer with `billable: true`,
   `hourlyRate: 95`, `elapsedSeconds: 5400` (90 minutes), and
   `description: "Refining brand guidelines"`, **When** they open the
   dashboard, **Then** the Timer Card shows `01:30:00`, the project and client
   names, the description, a `$95/hr` badge, "Live" with a pulsing red dot,
   and session earnings of `$142.50` updated every second as the timer ticks.
3. **Given** the Timer Card is showing a running timer, **When** the user
   clicks **Stop**, **Then** the server stops the timer (Spec 002 endpoint),
   the Timer Card flips to the idle state within 1 second, and the new time
   entry appears at the top of the activity feed within 2 seconds.
4. **Given** a timer is running and the user lets the dashboard sit for 10
   minutes without interacting, **Then** the elapsed time and session earnings
   keep ticking forward without diverging from the server's `startedAt`
   (recomputed from `startedAt`, not from a setInterval counter).
5. **Given** the user has no timer running, **When** they click **Start
   timer**, **Then** the `onTimerStart` callback fires and the app routes to
   the Time Tracker page so the user can choose project/task before starting.

---

### User Story 2 - See How I'm Doing Today and This Week (Priority: P1)

The dashboard shows a 2×2 stats grid for today (total hours, billable hours,
billable percentage, estimated earnings) and a 7-day **Weekly Chart** with a
billable / non-billable split per day. Today's column is highlighted. A
billable-split bar and a daily-goal indicator show where the user stands against
their daily hours goal.

**Why this priority**: Hours and earnings are the two numbers a freelancer most
wants to see. Without them, the dashboard is a chrome with no substance. The
weekly chart turns "am I keeping pace this week?" into a one-glance answer.

**Independent Test**: With a user who has 10 logged time entries spread across
the current week — some billable, some not — the dashboard shows today's totals
that match a hand-computed sum, weekly totals that match the sum across the 7
days, and the weekly chart renders 7 bars in the right order with the right
billable / non-billable split per day. Today's bar is highlighted distinctly.

**Acceptance Scenarios**:

1. **Given** the user has logged today `[ 3h billable, 1h non-billable ]`,
   **Then** the **Today's Hours** tile shows `4.0h`, the **Billable Hours**
   tile shows `3.0h`, the **Billable %** tile shows `75%`, and the
   **Estimated Earnings** tile shows the sum of `(durationSeconds / 3600) *
   hourlyRate` over the day's entries (rounded to two decimals).
2. **Given** the user has zero time entries today, **Then** all four tiles
   render with value `0` (formatted as `0.0h`, `0%`, `$0.00`) and the
   **Daily Goal** indicator shows `0%` of the goal reached.
3. **Given** the user has a `dailyHoursGoal` of 8h and has logged 6h today,
   **Then** the goal indicator shows `75%`.
4. **Given** the user has a `dailyHoursGoal` of 8h and has logged 10h today,
   **Then** the goal indicator caps display at `100%` (the underlying tile
   may still surface the true total of `10.0h`).
5. **Given** today is Wednesday and the user has logged entries on Mon, Tue,
   Wed (with values like `[5h, 6h, 4h]`), **Then** the Weekly Chart renders
   7 bars Mon–Sun, the Wed bar is rendered with the "today" highlight,
   Thu–Sun bars render as flat placeholders (`totalSeconds: 0`), and each
   filled bar shows the correct billable / non-billable split.
6. **Given** the user's locale week starts Monday, **Then** the chart's
   `weekStart` and the `dailyBreakdown[0].date` both correspond to the most
   recent Monday in the user's local time zone (the same boundary the Time
   Tracker spec already uses).
7. **Given** a time entry is created, edited, or deleted via the Time
   Tracker, **Then** the dashboard's day and week tiles, and the bar of the
   chart corresponding to that entry's date, all reflect the change within
   2 seconds without a full page reload.

---

### User Story 3 - See Which Projects Need My Attention (Priority: P1)

The dashboard shows an **Active Projects** grid populated with the user's
`active`-status projects. Each card shows the project name, client name,
budget burn bar (colored by threshold — accent under 80%, amber at 80–99%, red
at 100%+), the project's hourly rate, the deadline chip ("12d", "3d overdue",
"Due today"), and a stack of team-member avatars. Clicking a card navigates to
the Projects & Clients section for that project.

**Why this priority**: This is the **"what needs attention?"** answer. A burn
bar at 95% on a project due in 3 days is exactly the signal a freelancer wants
surfaced. Without these cards, the user has to open the Projects section to
check budget health on every project, which defeats the dashboard's purpose.

**Independent Test**: With a user who has 4 projects in mixed states (one at
20% burn, one at 71%, one at 98%, one over deadline), opening the dashboard
shows all four cards in the grid sorted by health (most at-risk first), each
with the correct burn bar color, deadline chip text and color, and team
avatars. Clicking the 98%-burn card calls `onViewProject` with that project's
id.

**Acceptance Scenarios**:

1. **Given** the user has 4 projects with statuses `active`, `active`,
   `on-hold`, `archived`, **Then** the Active Projects section shows only the
   two `active` projects (status `on-hold`, `completed`, and `archived` are
   excluded), and the header reads "Active Projects · 2".
2. **Given** an active project has `loggedAmount = 6400`, `budget = { type:
   "money", amount: 8000 }`, **Then** the card's burn bar shows 80%, the bar
   color uses the warning (amber) accent, the percentage label reads `80%`,
   and `health.isOverBudget` is `false`.
3. **Given** an active project has `loggedAmount = 8200`, `budget = { type:
   "money", amount: 8000 }`, **Then** the burn percentage label reads `103%`
   in the danger (red) color and `health.isOverBudget` is `true`. The bar's
   visual fill caps at 100% width but the label tells the truth.
4. **Given** an active project with `budget = { type: "time", amount: 40 }`
   and `loggedHours = 8`, **Then** the burn percentage is 20% (uses
   `loggedHours / amount`, not `loggedAmount`), the bar uses the project's
   normal accent color, and the budget label reads `8h / 40h`.
5. **Given** today is 2026-05-21 and a project's `deadline` is `2026-05-25`,
   **Then** the deadline chip reads `4d`. For `2026-05-21` it reads
   `Due today`. For `2026-05-18` it reads `3d overdue` in the danger accent.
6. **Given** an active project has `teamMembers: ["Alice", "Bob", "Carol",
   "Dave"]`, **Then** the card renders three avatars (initials `A`, `B`,
   `C`) and an overflow chip `+1`. Hovering or focusing the overflow chip
   surfaces the full list.
7. **Given** an active project's deadline has passed AND `isOverBudget` is
   true, **Then** the card appears first in the Active Projects grid (cards
   sort by health severity: overdue+over-budget, then over-budget, then
   overdue, then by `burnPercent` descending, then by `daysUntilDeadline`
   ascending).
8. **Given** the user has zero `active` projects, **Then** the Active
   Projects section shows "Active Projects · 0" and an empty-state message
   ("No active projects — start one from Projects & Clients") with a button
   that navigates to the Projects section.
9. **Given** the user clicks an active project card, **Then**
   `onViewProject(projectId)` fires and the app navigates to the Projects &
   Clients section with that client selected and that project focused.

---

### User Story 4 - Catch Up on Recent Activity (Priority: P2)

The **Activity Feed** on the dashboard shows the user's most recent events as
a chronological list. Each row carries a typed icon (timer-start → emerald
play, timer-stop → slate square, time-entry → violet clock, project-status
→ amber triangle for warnings or emerald check for successes), a title, a
human-friendly relative timestamp ("Just now", "12m ago", "Yesterday at
14:30"), an optional duration, an optional billable badge, and the
project / client context.

**Why this priority**: The activity feed gives the user a quick "what did I
just do?" sanity check and surfaces project-health alerts they would
otherwise miss until next time they open the Projects section. It is P2
rather than P1 because the rest of the dashboard already answers the
"current state" questions; the feed is the "what just changed?" complement.

**Independent Test**: With a user who has logged 5 manual time entries today
and has one project at 98% burn, opening the dashboard shows an activity
feed with the 5 time-entry rows at the top, a `project-status` warning row
about the 98%-burn project, each row carrying the correct icon, title, and
timestamp. Clicking "View all" fires `onViewAllActivity`.

**Acceptance Scenarios**:

1. **Given** the user has 30 events in the last 7 days, **Then** the feed
   shows the **20 most recent** events in descending chronological order
   (configurable by the read endpoint; not user-settable in this spec).
2. **Given** the user has a `timer-start` event from 30 seconds ago, **Then**
   the row renders an emerald play icon, the title "Timer started", the
   description ("Refining brand guidelines"), the project and client names,
   the billable badge if `billable === true`, and the relative timestamp
   "Just now". For events under 60 seconds old the label is **always** "Just
   now"; for 1–59 minutes "Xm ago"; for 1–23 hours "Xh ago"; for 1–6 days
   "Yesterday at HH:mm" / "Mon at HH:mm" etc.; older than 7 days "May 4".
3. **Given** the user has an active project at 95% burn, **Then** the feed
   includes a `project-status` event with severity `warning`, title "Budget
   threshold reached", description containing the percentage and remaining
   budget, the project / client names, and the amber triangle icon. The
   event's `timestamp` is `now` (the dashboard request instant), so the
   event sorts to the top of the feed alongside other synthetic events.
   If the project is below 90%, the event is **absent** from the feed.
4. **Given** the user has a project that is `isOverBudget = true`, **Then**
   the feed includes a `project-status` event with severity `warning`,
   title "Project over budget", description containing the overrun amount,
   the project / client names, and the amber triangle icon. Note: this is
   independent of the budget-threshold (90%) event — both may appear for
   the same project at the same time.
5. **Given** the user has an active project whose deadline is ≤ 7 days
   away (including overdue), **Then** the feed includes a `project-status`
   event of severity `warning` titled "Deadline approaching" (or "Project
   overdue" when `daysUntilDeadline < 0`), with the project / client
   names. The event's `timestamp` is `now` for the synthetic event (the
   feed sorts it relative to real events accordingly).
6. **Given** the user has zero events, **Then** the feed renders an empty
   state ("No recent activity — start a timer to see your work here") and
   does not error.
7. **Given** the user clicks **View all** in the feed header, **Then**
   `onViewAllActivity` fires. The dashboard does NOT navigate to a full
   activity log in this spec (per the Phase 1 clarification, see "Out of
   Scope"); a brief toast confirms the intent.
8. **Given** the user clicks an event row whose context is a real project
   (e.g., a `time-entry` row), **Then** the card is not itself a navigation
   surface (Phase 1) — only the icon, title, and metadata are rendered.
   Project navigation lives on the project cards.

---

### User Story 5 - Quick Actions Bar (Priority: P2)

A row of four quick-action buttons sits below the timer hero on the dashboard:
**Start timer / Timer running…**, **Log time**, **Create invoice**, and **View
projects**. Each is keyboard reachable, has an accessible label, and fires the
corresponding callback.

**Why this priority**: The quick actions are the entry points the user uses to
**leave** the dashboard for the right destination. They are not the dashboard's
core read surface (P1) but they are how the dashboard becomes a useful hub
rather than a dead-end summary.

**Independent Test**: With a user who has no running timer, all four buttons
are visible. Clicking **Start timer** fires `onTimerStart`. Clicking **Log
time** fires `onLogTime`. Clicking **Create invoice** fires `onCreateInvoice`
and shows the deferred-toast confirming Phase 1 scope. Clicking **View
projects** navigates to Projects & Clients.

**Acceptance Scenarios**:

1. **Given** no timer is running, **Then** the **Start timer** button uses
   the primary (violet) style and the label "Start timer".
2. **Given** a timer is running, **Then** the **Start timer** button changes
   its label to "Timer running…", removes the primary styling, and remains
   keyboard focusable (so screen-readers announce the running state).
   Clicking it does NOT start a second timer; instead it routes to the Time
   Tracker so the user can see the running timer.
3. **Given** the user clicks **Log time**, **Then** `onLogTime` fires and
   the app routes to the Time Tracker's manual-entry form (or opens it
   inline, depending on Spec 002's existing behavior — this spec does not
   modify it).
4. **Given** the user clicks **Create invoice**, **Then** `onCreateInvoice`
   fires and a toast appears reading "Invoicing ships in Spec 005". The
   dashboard does not navigate.
5. **Given** the user clicks **View projects**, **Then** the app routes to
   the Projects & Clients section with no preselected client (defaults to
   the user's most recently selected client per Spec 003 FR-005).

---

### Edge Cases

- **No data at all (fresh sign-up)**: The dashboard renders all four tile
  values as zero, the weekly chart as 7 empty bars (today highlighted),
  the active projects grid as the empty state, and the activity feed as
  the empty state. The Timer Card shows the idle state with the primary
  Start-timer CTA. No errors are thrown.
- **Time zones and DST**: Day and week boundaries are computed in the user's
  local time zone (the zone the Time Tracker already uses). The "today"
  highlight on the weekly chart, the day breakdown order, and the
  `weekStart`/`weekEnd` dates all reference the local zone. A time entry
  whose `startedAt` is 23:45 in the user's local zone counts toward
  *that* day, even if UTC tips it past midnight.
- **Week spans a DST transition**: The 7-day breakdown still contains 7
  rows; daily totals are summed by the local calendar date, not by
  fixed 24h windows from week-start.
- **Estimated earnings precision**: Earnings are computed as the sum over
  the day/week of `(durationSeconds / 3600) * hourlyRate` per entry,
  using each entry's captured `hourlyRate` (matching Spec 003 FR-033).
  Displayed to two decimals (`$1,234.56`). The underlying value is not
  rounded for storage (no value is stored — it is computed on read).
- **Running timer contributes to today's totals**: The Timer Card's
  `elapsedSeconds` MUST also accrue into `daySummary.totalSeconds`,
  `billableSeconds`, and `estimatedEarnings` (and likewise into
  `weekSummary` for today's `dailyBreakdown` row). Otherwise the user
  would see their billable% drop mid-session.
- **Burn at exactly 80% or 100%**: 80–99.99% → warning (amber). 100%+
  → danger (red) AND `isOverBudget = true`. Crossing 90% emits a
  `project-status` budget-threshold event in the feed; crossing 100%
  emits the project-over-budget event. Both may coexist at 100%+.
- **Project whose budget type is hours but `loggedAmount` is also tracked**:
  Budget burn uses `loggedHours / budget.amount` (per Spec 003 FR-013).
  The card displays `loggedHours / amount h` in the budget label.
- **Project hourly rate is 0 (pro bono)**: Earnings tiles still render
  `$0.00` correctly; the timer card hides the session-earnings strip;
  the activity feed hides the `$X/hr` badge.
- **Project with no team members**: Card renders without avatars (no
  empty placeholder squares).
- **Activity-feed event timestamp ties**: Two events with the same
  `timestamp` sort by event-type priority: project-status → timer-start
  → timer-stop → time-entry, then by event id.
- **Feed shows a project whose data has been edited**: The displayed
  project / client names are the **current** names at read time
  (renaming the client renames every feed row instantly on next read,
  per Spec 003 FR-034).
- **User has many clients but no current-week activity**: The Activity
  Feed and Weekly Chart both render gracefully; tiles show zero;
  active project cards still render based on project state, not on
  this week's activity.
- **Stale dashboard tab left open across midnight**: The "today" /
  "this week" boundaries are computed server-side per request. A tab
  left open across midnight does not silently mis-attribute time;
  the next data fetch (Spec 002's invalidation graph already covers
  the day's queries) returns the new day's empty totals.
- **Section status changes (active → on-hold)**: A project just
  moved to `on-hold` immediately disappears from the Active Projects
  grid on next read (no animation requirement, no toast); count
  updates accordingly.
- **Mobile (≤ 360px)**: The bento grid collapses to a single column.
  The Timer Card stays at the top, then stats grid (2 columns, smaller
  text), then quick actions (stacks into 2×2), then weekly chart,
  then active projects (one card per row), then activity feed. No
  horizontal scrolling.

## Requirements *(mandatory)*

### Functional Requirements

**Read Surface — Dashboard Aggregate**

- **FR-001**: The system MUST expose a single read endpoint that returns the
  full dashboard payload (`activeTimer`, `daySummary`, `weekSummary`,
  `activeProjects`, `recentActivity`) in one request. The response shape
  MUST exactly match `DashboardProps` minus the callback props as defined
  in `product-plan/sections/dashboard/types.ts`.
- **FR-002**: The dashboard endpoint MUST scope every aggregate to the
  authenticated user. No data from any other user MUST be readable
  through this endpoint (multi-tenancy is Phase 2).
- **FR-003**: The dashboard endpoint MUST compute all aggregates server-side
  using LINQ projections over the existing `TimeEntry`, `Project`,
  `ProjectTask`, `Client`, and `Timer` tables. No new aggregate tables,
  no read-model caches, and no background materialized views are
  introduced.
- **FR-004**: The endpoint MUST accept the user's IANA time zone (or fall
  back to the user-preference time zone established by the Time Tracker)
  so day and week boundaries are computed in the user's local zone, not
  in UTC.

**Active Timer**

- **FR-010**: The dashboard MUST surface the user's currently running
  `Timer` (zero or one) as `activeTimer`. When none is running,
  `activeTimer` MUST be `null` and the Timer Card MUST render its idle
  state.
- **FR-011**: When a Timer is running, the system MUST populate every
  `ActiveTimer` field exactly: `id` (Timer GUID), `projectId` (Project
  GUID), `projectName` (current project name at read time), `clientName`
  (current client name at read time), `description` (the timer's
  description, possibly empty), `startedAt` (ISO 8601 UTC),
  `elapsedSeconds` (server-computed at request time), `billable`,
  `hourlyRate` (captured by the timer per Spec 003 FR-033).
- **FR-012**: The Start-timer and Stop-timer actions on the dashboard
  MUST reuse the Time Tracker endpoints from Spec 002. The dashboard
  introduces NO new write endpoints for the timer. After a stop, the
  dashboard's next read MUST reflect the new time entry.

**Day Summary**

- **FR-020**: The system MUST compute `daySummary` as: `date` (today in
  the user's local zone), `totalSeconds` = sum of all of the user's time
  entries that fall on `date` (by local calendar date), `billableSeconds`
  = same sum restricted to entries with `billable = true`,
  `nonBillableSeconds` = `totalSeconds - billableSeconds`,
  `estimatedEarnings` = Σ over those entries of `(durationSeconds / 3600)
  * hourlyRate`, `goalPercent` = `min(100, round(totalSeconds /
  (dailyHoursGoal * 3600) * 100))`.
- **FR-021**: If a Timer is currently running and its `startedAt` falls
  on today's local date, `totalSeconds`, `billableSeconds` (if billable),
  and `estimatedEarnings` MUST include the in-progress elapsed time
  computed up to the request instant. Stopping a Timer mid-day MUST NOT
  cause day totals to flicker — the same `(durationSeconds / 3600) *
  hourlyRate` formula applies to the resulting `TimeEntry`.

**Week Summary**

- **FR-030**: The system MUST compute `weekSummary` for the **current
  local week** — the week containing today, with `weekStart` aligned to
  the same start-of-week the Time Tracker already uses (locale-driven;
  default Monday). `weekEnd` = `weekStart + 6 days`.
- **FR-031**: `dailyBreakdown` MUST contain exactly 7 entries in order
  `weekStart → weekEnd`, each `{ date, totalSeconds, billableSeconds }`.
  Days with no entries MUST appear with all zeros (NOT be omitted).
- **FR-032**: Future days within the current week (today + 1 → weekEnd)
  MUST still appear in `dailyBreakdown` with zeros; the chart component
  renders them as flat placeholder bars.
- **FR-033**: `weekSummary.estimatedEarnings` MUST equal the sum of
  per-entry earnings across `dailyBreakdown[*].date`, using the same
  formula as `daySummary.estimatedEarnings`.
- **FR-034**: As with the day summary, a running Timer whose `startedAt`
  falls inside the current week MUST contribute its in-progress elapsed
  time to the corresponding day of `dailyBreakdown` and to the weekly
  totals.

**Active Projects**

- **FR-040**: The system MUST return the user's projects whose `status`
  is `active`, sorted by **health severity** as follows:
  1. Both overdue AND over-budget
  2. Over-budget (≥ 100%) only
  3. Overdue only
  4. By `burnPercent` descending
  5. By `daysUntilDeadline` ascending
  6. By `createdAt` descending (stable tiebreaker)
- **FR-041**: For each active project the endpoint MUST populate the
  fields defined in `ActiveProject` (id, name, clientName, status,
  budget, hourlyRate, loggedHours, loggedAmount, billableHours,
  deadline, teamMembers, health, colorAccent). All values MUST be
  consistent with the Spec 003 single source of truth — this spec
  reuses, not reinvents, Spec 003's projections.
- **FR-042**: `health.burnPercent` MUST be uncapped (a 150% project
  reports 150). The card component caps the visual width at 100% but
  the label and the data MUST reflect the true value.
- **FR-043**: `health.isOverBudget = burnPercent >= 100`.
  `health.daysUntilDeadline` = signed integer count of whole local-zone
  days from today to `deadline`; negative means overdue.
- **FR-044**: Projects with status `on-hold`, `completed`, or `archived`
  MUST NOT appear in `activeProjects`, regardless of recency or
  remaining budget.

**Activity Feed**

- **FR-050**: The system MUST return the user's `recentActivity` as the
  most recent N events (default N = 20) in descending `timestamp` order,
  ties broken by event-type priority then by event id. N is a fixed
  constant in this spec; user-configurable feeds are out of scope. The
  real-event sources below MUST be bounded to a **30-day lookback
  window** (events with `timestamp ≥ now − 30 days`). The
  `project-status` synthetic events are NOT subject to the 30-day bound
  — they appear whenever the conditions in FR-052 are met regardless of
  the project's most recent activity date.
- **FR-051**: The feed MUST union three sources:
  1. **`time-entry`** events derived from every `TimeEntry` belonging
     to the user whose `endedAt` (or `startedAt` if no end) falls in
     the 30-day lookback window — the event's `timestamp` is the
     entry's `endedAt` (or `startedAt` if the entry has no end),
     `title` = "Time logged", `description` = the entry's description,
     `durationSeconds` = `endedAt - startedAt`, `billable` = entry's
     billable, with project and client names attached.
  2. **`timer-start`** and **`timer-stop`** events derived from the
     user's `Timer` history within the 30-day lookback window.
     `timer-start` events for the **currently running** timer are
     always included regardless of `startedAt` (a long-running timer
     still surfaces). Stopped timers also surface as the adjacent
     `time-entry` (these are sibling events, both visible).
  3. **`project-status`** synthetic events, computed at query time
     from each of the user's projects' current state (see FR-052).
     Not bounded by the lookback window.
- **FR-052**: `project-status` events MUST be emitted by the
  query-time computation for each of the user's projects whose
  `status ∈ {active, on-hold}` according to these rules. **Every
  synthetic event carries `timestamp = now` (the dashboard request
  instant)** — no historical-crossing computation is performed.
  - When `burnPercent >= 90` and `burnPercent < 100`: emit ONE event,
    severity `warning`, title "Budget threshold reached", description
    "X% of $Y budget used — only $Z remaining before overrun."
  - When `burnPercent >= 100`: emit ONE event, severity `warning`,
    title "Project over budget", description "X% of $Y budget used —
    $Z over the agreed amount."
  - When `daysUntilDeadline >= 0` and `daysUntilDeadline <= 7`: emit
    ONE event, severity `warning`, title "Deadline approaching",
    description "X is due in Y day(s)."
  - When `daysUntilDeadline < 0`: emit ONE event, severity
    `warning`, title "Project overdue", description "X was due Y
    day(s) ago."
  - Tie-break among same-timestamp synthetic events: event-type
    priority `over-budget` → `overdue` → `deadline-approaching` →
    `budget-threshold-reached`, then by project id.
  - Within a single project, the budget event and the deadline event
    are independent — both may appear in the feed for the same
    project at the same time.
  - On success (project completed under budget, on time): no event
    is emitted in Phase 1. (Spec 005 / Spec 007 may add success
    events later.)
- **FR-053**: The feed MUST NOT persist any new event rows.
  `project-status` events are recomputed every read. `time-entry`
  and `timer-start`/`timer-stop` events are derived projections
  over existing tables.
- **FR-054**: The feed MUST gracefully handle the empty case
  (return `[]`, no error).

**User Preferences — Daily Hours Goal**

- **FR-060**: The `UserPreferences` row (introduced by Spec 003) MUST
  gain a new field `dailyHoursGoal` (positive integer, range 1–24,
  default 8). The field MUST default to 8 for existing user
  preference rows that lack it (migration must not require backfill
  beyond a default value).
- **FR-061**: The dashboard endpoint MUST read `dailyHoursGoal` from
  the authenticated user's preferences and use it to compute
  `daySummary.goalPercent` per FR-020. No editing affordance is
  exposed in this spec; the field exists so the value can be set in
  a later spec (or directly in the database for Phase 1).

**Quick Actions / Navigation**

- **FR-070**: The dashboard MUST render the four quick-action
  buttons defined in the export: **Start timer / Timer running…**,
  **Log time**, **Create invoice**, **View projects**. All four MUST
  be keyboard reachable in this order: Start-timer, Log time, Create
  invoice, View projects.
- **FR-071**: **Start timer**: when no timer is running, the button
  uses the primary style and label "Start timer"; on click,
  `onTimerStart` fires and the app routes to the Time Tracker for
  project/task selection. When a timer is running, the button shows
  "Timer running…" in a non-primary style, remains focusable, and on
  click routes to the Time Tracker without starting a new timer.
- **FR-072**: **Log time**: fires `onLogTime` and routes to the Time
  Tracker's manual-entry form (Spec 002's existing surface; this
  spec does not modify it).
- **FR-073**: **Create invoice**: fires `onCreateInvoice` and
  displays an inline notification "Invoicing ships in Spec 005"
  (toast / inline banner — Design OS choice; either is acceptable).
  No navigation.
- **FR-074**: **View projects**: routes to the Projects & Clients
  section (no callback gymnastics — just a route change).
- **FR-075**: The activity-feed **View all** control MUST fire
  `onViewAllActivity` and display an inline notification "Full
  activity log ships in Spec 005". No navigation.

**Route Surface**

- **FR-080**: The dashboard MUST live at the route the shell
  already exposes for the Dashboard nav item (per Spec 001). This
  spec MUST NOT change the route name or the nav-item label.
- **FR-081**: Successful sign-in MUST land the user on the
  dashboard route (the post-login redirect from Spec 001 already
  points there; this spec confirms it remains the default).

**Cross-cutting**

- **FR-090**: All values surfaced on the dashboard MUST reflect
  the server-side source of truth. Optimistic UI updates (e.g.,
  stopping the timer flips the card immediately) are allowed and
  MUST reconcile with the next server read.
- **FR-091**: The dashboard endpoint MUST refresh — and the UI
  MUST re-render — within **2 seconds** of any underlying write
  (new time entry, stopped timer, project edit, etc.). The UI
  layer MAY rely on TanStack Query's invalidation graph as
  established by Spec 003 R-019.
- **FR-091a**: When the dashboard tab is **focused** and the user
  is idle (no writes, no navigation), the UI MUST re-fetch the
  dashboard payload on a **60-second** interval. Polling MUST pause
  when the tab is hidden (per the Page Visibility API) and resume
  with an immediate refetch when the tab regains focus. The Timer
  Card's elapsed-time display MUST continue to tick client-side at
  1 Hz independent of the poll.
- **FR-092**: The dashboard MUST be keyboard-navigable end to
  end. Focus order: Timer Card stop/start → quick actions in
  the order of FR-070 → weekly chart (skipped or labeled as a
  non-interactive landmark) → each active project card in grid
  order → activity feed "View all" → individual feed rows
  (non-interactive, but readable). It MUST pass the same
  automated a11y gate (zero serious/critical violations on
  axe-core) that Specs 001, 002, and 003 already enforce, at
  1280px and 360px viewports.
- **FR-093**: The dashboard MUST render its full bento layout
  responsively from 360px to 2560px without horizontal scroll.
  Mobile collapses to a single column per the export.
- **FR-094**: The dashboard MUST provide per-region loading-skeleton
  states for the timer card, each stats tile, the weekly chart, the
  active-projects grid, and the activity feed during initial fetch.
  On endpoint failure (5xx, network timeout, etc.) the dashboard
  MUST render a **single full-page error state** with an explicit
  manual retry button (no automatic retry, no last-known-good
  fallback). The retry button MUST re-issue the same dashboard read
  request and, on success, restore the normal layout. The endpoint
  MUST remain a single aggregate read per FR-001 — the read MUST
  NOT be split into five independent region queries to satisfy this
  requirement.

### Key Entities

This spec introduces **no new domain entities**. The dashboard is a
read-only projection over entities already shipped by Specs 002 and
003. The only persisted change is the new `dailyHoursGoal` field on
the existing `UserPreferences` row.

- **Timer (reused)**: One-per-user running session, owned by Spec 002.
  Read here for `activeTimer` and for `timer-start` / `timer-stop`
  events.
- **TimeEntry (reused)**: Owned by Spec 002. Source for `daySummary`,
  `weekSummary`, the time-entry rows of the activity feed, and the
  `loggedHours` / `loggedAmount` aggregates already exposed by Spec
  003.
- **Client (reused)**: Owned by Spec 003. Provides `clientName` on
  the timer card, project cards, and activity-feed rows.
- **Project (reused)**: Owned by Spec 003. Source for the Active
  Projects grid and the `project-status` activity events.
- **ProjectTask (reused)**: Owned by Spec 003. Read here only to
  surface task names on `time-entry` rows where applicable.
- **UserPreferences (extended)**: One-per-user row owned by Spec
  003. Gains `dailyHoursGoal` (int, default 8).
- **DashboardPayload (response shape)**: A read-only DTO matching
  `DashboardProps` minus the callback props.
- **ActivityEvent (response shape)**: Per the existing `dashboard/
  types.ts`. The wire format. Not persisted.
- **DaySummary / WeekSummary / DayBreakdown (response shapes)**: Per
  `dashboard/types.ts`. Computed projections, not stored.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A user who has just stopped a timer can see the resulting
  time entry reflected in **today's tiles, the weekly chart's correct
  day bar, and the activity feed** within **2 seconds** of stopping,
  without a manual page reload.
- **SC-002**: With 50 clients, 200 projects, and 2,000 time entries
  owned by the user, the dashboard endpoint returns the full payload
  in **under 600 ms** at the 95th percentile on a typical broadband
  connection (single round trip; no client-side composition).
- **SC-003**: With the same dataset, the initial dashboard render
  (first meaningful paint of the four tiles + the timer card)
  completes in **under 1.5 seconds** end-to-end.
- **SC-004**: **100%** of computed totals — `daySummary.totalSeconds`,
  `daySummary.billableSeconds`, `daySummary.estimatedEarnings`,
  `weekSummary.totalSeconds`, every `dailyBreakdown[i]`, every
  `ActiveProject.loggedHours / loggedAmount / billableHours`, and
  every `health.burnPercent` — match a hand-computed result over the
  underlying time entries for an audit dataset of 100 entries across
  10 projects.
- **SC-005**: The dashboard renders with **0 serious or critical**
  automated accessibility violations at both 1280px and 360px
  viewports, matching the gate Specs 001–003 already enforce.
- **SC-006**: A user lands on the dashboard after sign-in and can
  identify (a) whether a timer is running, (b) the day's billable
  percentage, and (c) the most at-risk active project, in **under
  10 seconds** of total gaze time, measured in a 5-user task test.
- **SC-007**: With **zero data** in a fresh account, the dashboard
  renders all five regions in their empty states without throwing
  an error and without surfacing any "NaN", "Infinity", "—", or
  blank-but-broken cells.
- **SC-008**: The dashboard is the post-login landing route in
  **100%** of successful sign-ins (verified by the routing
  integration test).

## Assumptions

- **No new domain entities.** This spec is read-only over the
  existing Time Tracker (Spec 002) and Projects & Clients (Spec
  003) data. The only schema change is one new column
  (`dailyHoursGoal`) on the existing `UserPreferences` row.
- **Existing auth surface.** Spec 000 (Foundation) provides
  identity and JWT; Spec 001 (Shell) provides the protected
  dashboard route and the a11y CI gate. This spec consumes both
  without modifying them.
- **Time entries and timers already exist.** Spec 002 ships the
  full `Timer` and `TimeEntry` write surface this dashboard reads
  from. The Time Tracker's existing local-zone week boundaries
  are reused; this spec does not reinvent week-start logic.
- **Projects, tasks, and clients already exist.** Spec 003 ships
  the `Client`, `Project`, `ProjectTask`, and `UserPreferences`
  entities and the per-project health projection
  (`burnPercent`, `isOverBudget`, `daysUntilDeadline`,
  `loggedHours`, `loggedAmount`, `billableHours`) this dashboard
  surfaces. This spec uses Spec 003's projections directly — it
  does not duplicate them.
- **UI is locked.** All visible UI uses the exported components
  in `product-plan/sections/dashboard/`. The shape exposed to
  those components (`DashboardProps`, `ActiveTimer`, `DaySummary`,
  `WeekSummary`, `DayBreakdown`, `ActiveProject`, `ActivityEvent`,
  `ProjectHealth`, `Budget`) is the contract; backend DTOs match
  this shape exactly. No new components are invented.
- **Single currency.** Money budgets and hourly rates are stored
  and displayed in a single app-wide currency. Earnings tiles
  format using that currency.
- **Single time zone per user.** A user has one local time zone
  (the same one the Time Tracker uses). Cross-time-zone travel
  scenarios are out of scope.
- **No background jobs.** All aggregates are computed at request
  time via LINQ projections. No materialized views, no
  scheduled re-computation, no Redis cache.
- **No new write endpoints from the dashboard.** Start-timer
  and Stop-timer reuse Spec 002's endpoints. Log-time and
  Create-invoice fire callbacks; they do not write anything new
  in this spec. View-projects is a pure route change.
- **`project-status` events are computed, not persisted.** The
  spec explicitly does not introduce a project_events table. A
  persisted event stream is appropriate for an audit feature
  (Phase 2 / Spec 007), not for the Phase 1 dashboard.
- **Activity feed depth = 20 events.** A fixed constant. User-
  configurable feed length and pagination are out of scope.
- **Daily hours goal default = 8h.** A field exists on
  `UserPreferences` so the value can be tuned per user, but the
  UI to edit it is out of scope for this spec; users can set
  the value directly in the database or via a later profile
  spec. The dashboard surfaces the field read-only.
- **Stale labels are acceptable for sub-second windows.** The
  activity feed reflects current project/client names at read
  time. A rename in another tab will appear on the next read,
  not via real-time push (no WebSockets in Phase 1).

## Dependencies

- **Spec 000 — Foundation**: identity, persistence, DI, validation,
  logging, test scaffolding.
- **Spec 001 — Shell**: protected dashboard route, navigation
  entry, the post-login redirect, the a11y CI gate.
- **Spec 002 — Time Tracker**: Timer + TimeEntry entities and
  endpoints; local-zone week boundaries; the manual-entry and
  start/stop flows that the quick-action buttons route to.
- **Spec 003 — Projects and Clients**: Client / Project /
  ProjectTask / UserPreferences entities and the per-project
  health projection (burnPercent, isOverBudget,
  daysUntilDeadline, loggedHours, loggedAmount, billableHours)
  the dashboard surfaces, plus the TanStack Query invalidation
  graph (R-019) the dashboard hooks into.

## Out of Scope (Phase 1, future specs)

- **Full activity log page.** The "View all" control fires its
  callback and shows a deferred notification. A dedicated
  activity-log route ships with Spec 005 (Reports) or as part
  of Spec 007 (Auth Hardening / Audit Log).
- **Invoice creation.** The "Create invoice" quick action fires
  its callback and shows a deferred notification. Invoicing
  ships with Spec 005.
- **Profile / settings UI for daily-hours-goal.** The field is
  added to `UserPreferences`; the editor UI is out of scope.
- **Persisted activity events / audit log.** All non-time-entry
  events are computed at read time. A persisted event store is
  Phase 2 (Spec 007).
- **Custom dashboards / configurable tiles.** The dashboard is
  the fixed Design OS layout. No drag-and-drop, no widget
  picker, no saved views.
- **Real-time push (WebSockets / SSE).** The dashboard refreshes
  on the existing TanStack Query invalidation graph. Live push
  is a Phase 3 concern.
- **Date-range picker on the dashboard.** "Today" and "This
  week" are computed from server time in the user's local
  zone. Historical ranges live in Spec 005 reports.
- **Cross-user / team dashboards.** Single-user scope only;
  multi-tenancy and team aggregates are Phase 2 (Spec 008) and
  the team-section parts of Spec 006.
- **Mobile push notifications for budget / deadline alerts.**
  Surfaced only inside the in-app activity feed for Phase 1;
  external push notifications are a Phase 3 concern (Spec
  014).
- **Cross-client reports / PDF / CSV export.** Spec 005.
- **Forecasting / "projected end-of-week earnings" / burn-rate
  trend lines.** Spec 005 or later.
- **Currency conversion.** Single-currency only.
