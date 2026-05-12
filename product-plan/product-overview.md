# TrackFlow — Product Overview

## Summary

TrackFlow is a project management and time tracking tool designed for freelancers, teams, and agencies to record work hours, manage projects and clients, analyze productivity, and generate invoices — all in one place. It provides a clear picture of where time is spent, what work is billable, and whether projects are profitable.

## Problems Solved

1. **Fragmented Time Tracking** — Consolidates start/stop timers, manual entry, and weekly timesheets into a single workflow so nothing gets missed.
2. **No Billable Hours Visibility** — Ties hourly rates to projects and clients, automatically calculating billable amounts and surfacing earnings in real time.
3. **Tedious Invoice Creation** — Generates invoices directly from approved time entries so billing takes seconds, not hours.
4. **Lack of Productivity Reporting** — Analytics and reports surface time and profitability data in detailed, summary, and weekly views.
5. **No Centralized Team Attendance** — Brings employee attendance, overtime tracking, and time-off requests into the same platform as project time tracking.

## Key Features

- Start/stop timer with automatic time capture
- Manual time entry and structured weekly timesheet view
- Project, task, and client management with budget tracking
- Configurable billable hourly rates per project or client
- Detailed, summary, and weekly productivity reports
- One-click invoice generation from logged billable time
- Team attendance and overtime tracking
- Time-off request submission and approval workflow

## Planned Sections

1. **Time Tracker** — The core of TrackFlow: start/stop timers, manual time entry, and a structured weekly timesheet view for logging and reviewing work hours.
2. **Projects & Clients** — Manage clients, projects, and tasks; set budgets and billable rates; and assign logged time to the right place so progress and spend are always visible.
3. **Dashboard** — A real-time overview of active timers, hours logged today and this week, top projects by time spent, and earnings — giving users an at-a-glance summary of their work.
4. **Reports & Invoices** — Generate detailed, summary, and weekly reports for any time range, export data, and create professional invoices from approved billable time entries.
5. **Team Management** — Track employee attendance and overtime, manage team member profiles, and handle time-off requests and approvals in one place.

## Design System

**Colors:**
- Primary: `violet` (actions, active states, key accents)
- Secondary: `amber` (warnings, billing indicators, badges)
- Neutral: `slate` (backgrounds, borders, text)

**Typography:**
- Heading: Space Grotesk (section titles, card headings, brand name)
- Body: Inter (all body text, labels, navigation)
- Mono: JetBrains Mono (time values, numbers, amounts, code)

## Implementation Sequence

Build this product in milestones:

1. **Shell** — Design tokens, Google Fonts, application shell with sidebar navigation
2. **Time Tracker** — Timer panel, activity timeline, timesheet view, insights sidebar
3. **Projects & Clients** — Client list panel, client detail with projects tab, project cards with tasks
4. **Dashboard** — Bento grid with timer card, stats, weekly chart, project cards, activity feed
5. **Reports & Invoices** — Report views (summary/detailed/weekly/team), invoice list with status management
6. **Team Management** — Team overview, member list with hours bars, member detail panel, time-off queue

Each milestone has a dedicated instruction document in `instructions/incremental/`.
