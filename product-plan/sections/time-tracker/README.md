# Time Tracker

## Overview

The Time Tracker is the core of TrackFlow — a fast, frictionless interface for recording work time. It has two views: a Tracker view with a live timer panel and chronological activity timeline, and a Timesheet view for structured weekly hour logging. A persistent right-side insights widget shows real-time billable vs non-billable breakdowns and estimated daily earnings.

## User Flows

- Start or stop the active timer with one click; assign project and task via inline dropdowns while the timer runs
- Add a description and toggle billable/non-billable on the active timer without stopping it
- Log a past time entry manually using the "Add entry" action on the activity timeline
- Edit any field of a completed entry inline (description, project, task, time range, billable toggle)
- Delete a completed entry via the row action menu
- Act on untracked time gaps: gap detection cards appear at intervals with no logged time with a quick-log action
- Switch to Timesheet view to review and bulk-log hours across the current week
- Monitor the insights sidebar for live stats: total hours, billable split, and estimated earnings

## Design Decisions

- Two tabs at the top: Tracker (default) and Timesheet
- Live timer panel pinned at top with pulse/glow animation while active
- Gap detection cards use dashed border + muted color to distinguish from entry rows
- Insights sidebar is a persistent right column on desktop, collapses below timeline on mobile
- Timesheet is a weekly grid (Mon–Sun columns) with editable hour cells

## Data Shapes

**Entities:** `Project`, `Task`, `TimeEntry`, `TimerState`, `Gap`, `InsightsSummary`, `TimesheetWeek`

## Visual Reference

See `screenshot.png` for the target UI design (if captured).

## Components Provided

- `TimeTracker` — Root component with Tracker/Timesheet tab switcher
- `TimerPanel` — Live timer with project/task selector and billable toggle
- `ActivityTimeline` — Chronological list of time entries and gap cards
- `TimeEntryRow` — Individual entry row with inline editing
- `GapCard` — Untracked time nudge card
- `InsightsSidebar` — Live stats panel (hours, earnings, billable ratio)
- `TimesheetView` — Weekly grid with editable hour cells

## Callback Props

| Callback | Triggered When |
|----------|----------------|
| `onTimerStart` | User clicks Start |
| `onTimerStop` | User clicks Stop |
| `onTimerUpdate` | User changes project, task, description, or billable on active timer |
| `onAddEntry` | User adds a manual entry |
| `onUpdateEntry` | User edits an existing entry |
| `onDeleteEntry` | User deletes an entry |
| `onLogGap` | User logs time from a gap card |
| `onUpdateTimesheet` | User edits a timesheet cell |
