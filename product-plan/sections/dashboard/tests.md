# Test Specs: Dashboard

These test specs are **framework-agnostic**. Adapt them to your testing setup (Jest, Vitest, Playwright, Cypress, React Testing Library, etc.).

## Overview

The Dashboard is the at-a-glance command center. Key flows: active timer display and control, quick actions, stats display, project card navigation, and activity feed.

---

## User Flow Tests

### Flow 1: Start Timer from Dashboard

**Scenario:** User starts a timer from the dashboard when no timer is running.

**Setup:**
- `activeTimer: null`
- At least one active project

**Steps:**
1. User sees "Start timer" quick action button (primary/violet)
2. Timer card shows "No active timer" state
3. User clicks "Start timer"
4. `onTimerStart` fires

**Expected Results:**
- [ ] "Start timer" quick action is visible and styled as primary
- [ ] Timer card shows idle state when `activeTimer` is null
- [ ] Clicking "Start timer" calls `onTimerStart`

---

### Flow 2: Stop Running Timer from Dashboard

**Scenario:** User stops the currently running timer.

**Setup:**
- `activeTimer` is populated (project, elapsed seconds, billable rate)

**Steps:**
1. Timer card shows live elapsed time, project name, client name
2. "Live" indicator with pulsing red dot is visible
3. Quick action button shows "Timer running…" (not primary)
4. User clicks "Stop" on the timer card
5. `onTimerStop` fires

**Expected Results:**
- [ ] Timer card shows project and client name
- [ ] Elapsed time increments every second
- [ ] Session earnings display when `billable: true` and `hourlyRate > 0`
- [ ] "Stop" button calls `onTimerStop`
- [ ] Quick action label changes to "Timer running…" when active

---

### Flow 3: Navigate to a Project

**Scenario:** User clicks a project card to navigate to the project detail.

**Setup:**
- Multiple projects in `activeProjects`

**Steps:**
1. User sees active project cards in the "Active Projects" grid
2. User clicks a project card
3. `onViewProject` fires with the project's id

**Expected Results:**
- [ ] Project cards render with name, client name, burn bar, deadline chip, and team avatars
- [ ] Clicking a card calls `onViewProject` with the correct project id
- [ ] Burn bar color is amber at 80%+ and red at 100%+
- [ ] Deadline chip shows appropriate label (days left, overdue, due today)

---

### Flow 4: Use Quick Actions

**Scenario:** User uses the quick action bar to log time and create an invoice.

**Steps:**
1. User sees quick action row: "Start timer" / "Timer running…", "Log time", "Create invoice", "View projects"
2. User clicks "Log time"
3. `onLogTime` fires
4. User clicks "Create invoice"
5. `onCreateInvoice` fires

**Expected Results:**
- [ ] All four quick actions are visible
- [ ] Each action calls its respective callback
- [ ] "Log time" calls `onLogTime`
- [ ] "Create invoice" calls `onCreateInvoice`

---

### Flow 5: View All Activity

**Scenario:** User clicks "View all" in the activity feed.

**Steps:**
1. User sees recent activity events in the feed
2. User clicks "View all"
3. `onViewAllActivity` fires

**Expected Results:**
- [ ] Activity feed renders events with title, timestamp, and type icon
- [ ] "View all" button is visible
- [ ] Clicking it calls `onViewAllActivity`

---

## Empty State Tests

### No Active Timer

**Setup:**
- `activeTimer: null`

**Expected Results:**
- [ ] Timer card shows "No active timer" message
- [ ] Elapsed time shows 00:00:00
- [ ] "Start timer" button is shown (primary styling)
- [ ] Session earnings section is hidden

### No Active Projects

**Setup:**
- `activeProjects: []`

**Expected Results:**
- [ ] "Active Projects" section shows "0 projects" count
- [ ] Project grid area is empty (no error thrown)

### No Recent Activity

**Setup:**
- `recentActivity: []`

**Expected Results:**
- [ ] Activity feed renders without errors
- [ ] Empty feed area is shown gracefully

---

## Component Interaction Tests

### TimerCard

- [ ] Shows elapsed time in HH:MM:SS format when active
- [ ] "Live" label and pulsing red dot visible when `activeTimer` is not null
- [ ] Billable badge `$X/hr` visible only when `billable: true`
- [ ] Session earnings update as `elapsed` increments

### WeeklyChart

- [ ] Renders 7 bars (Mon–Sun)
- [ ] Today's bar is highlighted in solid violet
- [ ] Past days use muted violet for billable, slate for non-billable
- [ ] Future days appear as flat placeholder bars
- [ ] Total hours displayed in header

### DashboardProjectCard

- [ ] Project name, client name, and budget label rendered
- [ ] Burn bar width = `Math.min(burnPercent, 100)%`
- [ ] Team member initials render (up to 3 + overflow count)
- [ ] Hourly rate displayed in accent color

### ActivityFeed

- [ ] Each event renders: icon, title, relative time, optional duration
- [ ] `timer-start` events get emerald play icon
- [ ] `timer-stop` events get slate square icon
- [ ] `time-entry` events get violet clock icon
- [ ] `project-status` warning gets amber triangle icon
- [ ] `project-status` success gets emerald checkmark icon
- [ ] Billable badge shown when `event.billable === true`

---

## Edge Cases

- [ ] Timer elapsed > 3600s displays hours correctly (e.g., 01:15:30)
- [ ] Project burn at exactly 100% shows red bar and "100%" in red
- [ ] Activity event without `projectName` renders without subtitle
- [ ] Week summary with all zeros renders chart without errors
- [ ] "Just now" displayed for events < 1 minute old

---

## Accessibility Checks

- [ ] Start/Stop buttons have descriptive accessible labels
- [ ] Quick action buttons are keyboard reachable
- [ ] Project cards are focusable and activatable via keyboard
- [ ] Activity feed items are readable by screen readers

---

## Sample Test Data

```typescript
const mockActiveTimer = {
  id: "timer-1",
  projectName: "Brand Refresh",
  clientName: "Apex Studios",
  elapsedSeconds: 5400,
  billable: true,
  hourlyRate: 120,
  description: "Implementing homepage redesign"
}

const mockProject = {
  id: "proj-1",
  name: "Brand Refresh",
  clientName: "Apex Studios",
  colorAccent: "violet",
  hourlyRate: 120,
  budget: { type: "money", amount: 8000 },
  loggedAmount: 6400,
  loggedHours: 53.3,
  teamMembers: ["Sarah Chen", "Marcus Reid", "Lena Park"],
  health: {
    burnPercent: 80,
    isOverBudget: false,
    daysUntilDeadline: 12
  }
}

const mockEvent = {
  id: "event-1",
  type: "timer-stop",
  title: "Stopped timer",
  description: "Brand Refresh — UI implementation",
  projectName: "Brand Refresh",
  clientName: "Apex Studios",
  timestamp: new Date(Date.now() - 1800000).toISOString(),
  durationSeconds: 7200,
  billable: true
}
```
