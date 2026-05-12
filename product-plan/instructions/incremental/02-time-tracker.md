# Milestone 2: Time Tracker

> **Provide alongside:** `product-plan/product-overview.md`
> **Prerequisites:** Milestone 1 (Shell) complete

---

## About This Handoff

**What you're receiving:**
- Finished UI designs (React components with full styling)
- Product requirements and user flow specifications
- Design system tokens (colors, typography)
- Sample data showing the shape of data components expect
- Test specs focused on user-facing behavior

**Your job:**
- Integrate these components into your application
- Wire up callback props to your routing and business logic
- Replace sample data with real data from your backend
- Implement loading, error, and empty states

The components are props-based — they accept data and fire callbacks. How you architect the backend, data layer, and business logic is up to you.

---

## Goal

Implement the Time Tracker — the core time-recording feature. Users start/stop a live timer, view and edit today's activity timeline, act on untracked-time gap cards, and log structured hours in a weekly timesheet grid.

## Overview

The Time Tracker is the primary tool freelancers and team members use daily. It has two views accessible via tabs: Tracker (live timer + activity timeline) and Timesheet (structured weekly grid). A persistent insights sidebar shows real-time stats.

**Key Functionality:**
- One-click timer start/stop with live elapsed time display
- Inline assignment of project, task, description, and billable flag while timer runs
- Activity timeline: chronological list of today's entries with inline editing
- Gap detection: cards appear for untracked intervals > 15 minutes
- Timesheet view: Mon–Sun grid with editable hour cells per project/task
- Insights sidebar: live totals for hours, billable %, and estimated earnings

## Components Provided

Copy from `product-plan/sections/time-tracker/components/`:

- `TimeTracker` — Root component with Tracker/Timesheet tab switcher
- `TimerPanel` — Live timer with project/task dropdowns and billable toggle
- `ActivityTimeline` — Chronological entry list + gap cards
- `TimeEntryRow` — Individual entry row with inline editing
- `GapCard` — Untracked time nudge card
- `InsightsSidebar` — Live stats panel
- `TimesheetView` — Weekly editable grid

## Props Reference

See `types.ts` for full definitions. Key interfaces:

```typescript
interface TimeTrackerProps {
  timerState: TimerState
  projects: Project[]
  timeEntries: TimeEntry[]
  gaps: Gap[]
  insightsSummary: InsightsSummary
  timesheetWeek: TimesheetWeek
  onTimerStart: () => void
  onTimerStop: () => void
  onTimerUpdate: (update: Partial<TimerState>) => void
  onAddEntry: (entry: Omit<TimeEntry, 'id'>) => void
  onUpdateEntry: (id: string, update: Partial<TimeEntry>) => void
  onDeleteEntry: (id: string) => void
  onLogGap: (gap: Gap) => void
  onUpdateTimesheet: (update: TimesheetUpdate) => void
}
```

**Callback props:**

| Callback | Triggered When |
|----------|----------------|
| `onTimerStart` | User clicks Start |
| `onTimerStop` | User clicks Stop |
| `onTimerUpdate` | User changes project/task/description/billable on active timer |
| `onAddEntry` | User manually adds a past entry |
| `onUpdateEntry` | User edits an entry field inline |
| `onDeleteEntry` | User deletes an entry |
| `onLogGap` | User clicks "Log this time" on a gap card |
| `onUpdateTimesheet` | User edits a timesheet cell |

## Expected User Flows

### Flow 1: Start and Stop the Timer

1. User lands on Time Tracker (Tracker tab active)
2. User sees Start button in the timer panel
3. User clicks Start — timer begins counting
4. User selects a project and task from the dropdowns
5. User clicks Stop — entry is logged to the timeline
6. **Outcome:** New entry appears in the activity timeline

### Flow 2: Edit a Timeline Entry Inline

1. User sees a completed entry in the activity timeline
2. User clicks on the description field
3. Field becomes editable in place (no modal)
4. User types a new description and presses Enter
5. **Outcome:** Entry updates with the new description

### Flow 3: Act on a Gap Card

1. User notices a gap card between two timeline entries
2. Card shows "You have 45 min untracked — log it?"
3. User clicks "Log this time"
4. Entry creation form pre-fills with the gap's time range
5. **Outcome:** Gap card disappears and a new entry is logged

### Flow 4: Log Hours in Timesheet

1. User clicks "Timesheet" tab
2. Weekly grid appears with project/task rows and Mon–Sun columns
3. User clicks a cell and types hours
4. User presses Enter or Tab
5. **Outcome:** Cell saves, totals update

## Empty States

- **No entries today:** Timeline shows empty state with "Add entry" CTA
- **No projects:** Timer can still start; project dropdown shows "No projects" message
- **No timesheet data:** Grid renders with empty cells, column totals show 0

## Testing

See `product-plan/sections/time-tracker/tests.md` for UI behavior test specs.

## Files to Reference

- `product-plan/sections/time-tracker/README.md` — Feature overview
- `product-plan/sections/time-tracker/tests.md` — UI behavior test specs
- `product-plan/sections/time-tracker/components/` — React components
- `product-plan/sections/time-tracker/types.ts` — TypeScript interfaces
- `product-plan/sections/time-tracker/sample-data.json` — Test data

## Done When

- [ ] Tracker tab renders with live timer panel and activity timeline
- [ ] Timer starts and stops correctly, updating elapsed time
- [ ] Entries can be added manually and edited inline
- [ ] Gap cards appear for untracked intervals and log correctly
- [ ] Insights sidebar reflects live data
- [ ] Timesheet tab renders with editable weekly grid
- [ ] All callback props are wired to working functionality
- [ ] Responsive on mobile
