# Team Management

## Overview

Team Management gives workspace owners and managers visibility into their team's activity, utilization, and time-off. The overview strip shows aggregate stats, a member list panel on the left enables browsing and search, and a detail panel on the right surfaces per-member weekly hours, active projects, all-time earnings, and time-off requests with inline approve/deny actions.

## User Flows

- View aggregate team stats: total members, active today, idle count, pending time-off
- Browse the member list; search/filter by name or role
- Click a member to open their detail panel on the right (replaces list on mobile)
- See a member's weekly hours vs target with a progress bar; idle members are flagged
- View a member's active project assignments
- Review all-time summary: total hours, billable %, and estimated earnings
- Manage time-off requests per member: approve or deny pending requests
- Switch to the Time-Off queue view to see all team-level requests sorted by pending-first
- Approve or deny time-off requests from the queue view
- Invite a new team member via the "Invite" button

## Design Decisions

- Overview strip: 4-stat grid (Total Members, Active Today, Idle, Pending Time-Off)
- Two-column layout: member list left, detail panel right (width 80–96 on large screens)
- Members list includes hours bar, employment type badge, and project chips per row
- Idle detection: member flagged "Idle" if weeklyLoggedHours / weeklyTargetHours < 0.5
- Active timer indicator: pulsing emerald dot on member avatar
- View toggle: Members / Time-Off switches the left panel content
- Time-off queue: pending requests highlighted with amber background tint, sorted pending-first
- Detail panel scrolls independently; max-height prevents overflow on short viewports

## Data Shapes

**Entities:** `TeamMember`, `TimeOffRequest`, `MemberProject`, `AllTimeSummary`, `TeamSummary`

## Visual Reference

See `screenshot.png` for the target UI design.

## Components Provided

- `TeamManagement` — Root layout with overview strip, member list, and time-off queue
- `MemberDetailPanel` — Member detail: weekly hours, projects, all-time stats, time-off requests

## Callback Props

| Callback | Triggered When |
|----------|----------------|
| `onApproveTimeOff` | User clicks "Approve" on a pending request |
| `onDenyTimeOff` | User clicks "Deny" on a pending request |
| `onViewMember` | User navigates to full member profile |
| `onInviteMember` | User clicks "Invite" |
