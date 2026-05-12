# Dashboard

## Overview

The Dashboard is the at-a-glance command center for TrackFlow. It surfaces the active timer, today's and this week's stats, active project health, and a live activity feed — all in a bento grid layout with staggered entrance animations. The goal is to answer "What am I working on, how am I doing, and what needs attention?" in a single view.

## User Flows

- See the live timer card showing the currently running timer (project, client, elapsed time, session earnings)
- Start or stop the timer directly from the dashboard
- View today's hours, weekly hours, billable percentage, and estimated earnings in the stats grid
- Use quick action buttons to start timer, log time, create invoice, or jump to projects
- Inspect the weekly bar chart showing billable vs non-billable hours per day
- See today's billable/non-billable split with a segmented progress bar and daily goal indicator
- Browse active project cards with budget burn bars, deadline chips, and team avatars
- Review the recent activity feed with event type icons and relative timestamps

## Design Decisions

- Bento grid layout with staggered fade-up entrance animation
- Timer card uses dark `slate-950` background with ambient violet glow for visual hierarchy
- Stats use a 2×2 grid on the right of the timer card on large screens
- Weekly chart bars are split: violet for billable, muted for non-billable; today is highlighted
- Project cards use per-project color accents for the burn bar and rate label
- Activity feed icons map to event types (timer-start → emerald play, timer-stop → slate square, project-status → warning/success/info)

## Data Shapes

**Entities:** `ActiveTimer`, `DaySummary`, `WeekSummary`, `ActiveProject`, `ActivityEvent`

## Visual Reference

See `screenshot.png` for the target UI design.

## Components Provided

- `Dashboard` — Root bento grid layout with all sections
- `TimerCard` — Live timer hero card with animated pulse and earnings display
- `WeeklyChart` — 7-day bar chart with billable/non-billable split
- `DashboardProjectCard` — Compact project card with burn bar and team avatars
- `ActivityFeed` — Chronological activity list with typed event icons

## Callback Props

| Callback | Triggered When |
|----------|----------------|
| `onTimerStart` | User clicks "Start timer" |
| `onTimerStop` | User clicks "Stop" on active timer |
| `onLogTime` | User clicks "Log time" quick action |
| `onCreateInvoice` | User clicks "Create invoice" quick action |
| `onViewProject` | User clicks a project card |
| `onViewAllActivity` | User clicks "View all" in the activity feed |
