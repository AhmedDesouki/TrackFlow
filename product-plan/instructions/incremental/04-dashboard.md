# Milestone 4: Dashboard

> **Provide alongside:** `product-plan/product-overview.md`
> **Prerequisites:** Milestones 1–3 complete (Shell, Time Tracker, Projects & Clients)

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

Implement the Dashboard — the at-a-glance command center that surfaces the active timer, today's and weekly stats, project health, and recent activity in a bento grid layout.

## Overview

The Dashboard answers "What am I working on, how am I doing, and what needs attention?" It sits at the home route and aggregates data from across TrackFlow (timer state, time entries, projects, activity log) into a single view.

**Key Functionality:**
- Live timer card: shows active timer details and session earnings, or idle state
- Start/stop timer directly from the dashboard
- 4-stat grid: today's hours, weekly hours, billable %, estimated earnings
- Quick action bar: Start/Stop timer, Log time, Create invoice, View projects
- Weekly bar chart: 7-day view of billable vs non-billable hours
- Today's billable split card with daily goal progress
- Active project cards with burn bars, deadlines, and team avatars
- Recent activity feed with typed event icons

## Components Provided

Copy from `product-plan/sections/dashboard/components/`:

- `Dashboard` — Root bento grid layout
- `TimerCard` — Dark hero timer card with animations
- `WeeklyChart` — 7-day bar chart
- `DashboardProjectCard` — Compact project health card
- `ActivityFeed` — Recent activity list with typed icons

## Props Reference

```typescript
interface DashboardProps {
  activeTimer: ActiveTimer | null
  daySummary: DaySummary
  weekSummary: WeekSummary
  activeProjects: ActiveProject[]
  recentActivity: ActivityEvent[]
  onTimerStart?: () => void
  onTimerStop?: () => void
  onLogTime?: () => void
  onCreateInvoice?: () => void
  onViewProject?: (projectId: string) => void
  onViewAllActivity?: () => void
}
```

**Callback props:**

| Callback | Triggered When |
|----------|----------------|
| `onTimerStart` | User clicks "Start timer" |
| `onTimerStop` | User clicks "Stop" on active timer card |
| `onLogTime` | User clicks "Log time" quick action |
| `onCreateInvoice` | User clicks "Create invoice" quick action |
| `onViewProject` | User clicks a project card |
| `onViewAllActivity` | User clicks "View all" in activity feed |

## Expected User Flows

### Flow 1: Start Timer from Dashboard

1. User sees "No active timer" state in the timer card
2. User clicks "Start timer" (primary button)
3. `onTimerStart` fires → redirects to Time Tracker (or starts timer in place)
4. **Outcome:** Dashboard timer card shows live elapsed time

### Flow 2: Navigate to a Project

1. User sees active project cards in the grid
2. User clicks a project card
3. `onViewProject(projectId)` fires
4. **Outcome:** App navigates to the Projects & Clients section for that project

### Flow 3: Use Quick Actions

1. User sees the quick action bar below the top section
2. User clicks "Log time" → `onLogTime` fires
3. User clicks "Create invoice" → `onCreateInvoice` fires
4. **Outcome:** Each action triggers the appropriate flow in other sections

## Empty States

- **No active timer:** Timer card shows "No active timer" with "Start tracking your work time" message
- **No active projects:** Projects grid renders with "0 projects" count and empty grid area
- **No recent activity:** Activity feed renders empty gracefully

## Testing

See `product-plan/sections/dashboard/tests.md` for UI behavior test specs.

## Files to Reference

- `product-plan/sections/dashboard/README.md` — Feature overview
- `product-plan/sections/dashboard/tests.md` — UI behavior test specs
- `product-plan/sections/dashboard/components/` — React components
- `product-plan/sections/dashboard/types.ts` — TypeScript interfaces
- `product-plan/sections/dashboard/sample-data.json` — Test data
- `product-plan/sections/dashboard/screenshot.png` — Visual reference

## Done When

- [ ] Dashboard renders at the home/dashboard route
- [ ] Timer card shows live state when timer is active
- [ ] Stats grid shows today's and weekly hours from real data
- [ ] Weekly chart renders with billable/non-billable split
- [ ] Active project cards link to project detail
- [ ] Activity feed shows recent events in real time
- [ ] Quick actions trigger correct navigation/callbacks
- [ ] Responsive on mobile (bento grid collapses to single column)
