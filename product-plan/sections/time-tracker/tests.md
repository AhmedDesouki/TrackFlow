# Test Specs: Time Tracker

These test specs are **framework-agnostic**. Adapt them to your testing setup (Jest, Vitest, Playwright, Cypress, React Testing Library, etc.).

## Overview

The Time Tracker has two views (Tracker and Timesheet) and a persistent insights sidebar. Key flows to test: starting/stopping the timer, logging manual entries, editing entries inline, acting on gap cards, and switching views.

---

## User Flow Tests

### Flow 1: Start and Stop the Timer

**Scenario:** User starts a timer, assigns a project, and stops it.

#### Success Path

**Setup:**
- No active timer (`activeTimer: null`)
- At least one project in `projects` array

**Steps:**
1. User sees "Start" button in the timer panel
2. User clicks "Start"
3. `onTimerStart` callback fires
4. Timer panel updates: pulsing indicator appears, "Stop" button replaces "Start"
5. User selects a project from the project dropdown
6. `onTimerUpdate` fires with `{ projectId: selectedId }`
7. User clicks "Stop"
8. `onTimerStop` callback fires

**Expected Results:**
- [ ] "Start" button is visible when no timer active
- [ ] Clicking "Start" calls `onTimerStart`
- [ ] Timer display counts up once active
- [ ] Project dropdown shows available projects
- [ ] Selecting a project calls `onTimerUpdate`
- [ ] Clicking "Stop" calls `onTimerStop`

#### Failure Path: No project selected

**Steps:**
1. User starts timer without selecting a project

**Expected Results:**
- [ ] Timer still starts (project is optional to begin tracking)
- [ ] Description and billable toggle remain accessible

---

### Flow 2: Log a Manual Time Entry

**Scenario:** User adds a past time entry to the timeline.

**Setup:**
- Some entries already in `timeEntries`

**Steps:**
1. User clicks "Add entry" on the activity timeline
2. Form or modal appears with fields: description, project, task, start time, end time, billable toggle
3. User fills in required fields
4. User confirms the entry
5. `onAddEntry` fires with the entry data

**Expected Results:**
- [ ] "Add entry" trigger is visible on the timeline
- [ ] Entry form collects description, project, time range, billable flag
- [ ] Confirming calls `onAddEntry` with correct data
- [ ] New entry appears in the timeline after creation

---

### Flow 3: Edit a Time Entry Inline

**Scenario:** User edits the description of an existing entry without a modal.

**Setup:**
- At least one completed entry in `timeEntries`

**Steps:**
1. User clicks the description field on a timeline row
2. Field becomes editable in place
3. User types a new description
4. User presses Enter or clicks away
5. `onUpdateEntry` fires with updated entry data

**Expected Results:**
- [ ] Clicking a field on the row makes it editable
- [ ] No modal or page navigation occurs
- [ ] Confirming edit calls `onUpdateEntry` with the entry id and new value
- [ ] The row displays the updated value

#### Failure Path: Blur without change

**Expected Results:**
- [ ] If user clicks away without changing the value, `onUpdateEntry` is not called

---

### Flow 4: Delete a Time Entry

**Scenario:** User deletes an entry via the row action menu.

**Steps:**
1. User hovers or focuses on an entry row
2. Action menu appears (or is always visible)
3. User clicks "Delete"
4. Confirmation prompt appears
5. User confirms deletion
6. `onDeleteEntry` fires with the entry id

**Expected Results:**
- [ ] Delete action is accessible on entry rows
- [ ] Confirmation step prevents accidental deletion
- [ ] `onDeleteEntry` called with correct entry id
- [ ] Entry is removed from the timeline

---

### Flow 5: Act on a Gap Card

**Scenario:** User logs time from an untracked-time gap card.

**Setup:**
- Gap exists in `gaps` array (duration > 15 min)

**Steps:**
1. User sees a gap card between two timeline entries
2. Gap card shows gap duration and "Log this time" button
3. User clicks "Log this time"
4. `onLogGap` fires with the gap data

**Expected Results:**
- [ ] Gap card renders between entries when gap exists
- [ ] Gap card is visually distinct (dashed border, muted colors)
- [ ] Gap duration is displayed
- [ ] Clicking "Log this time" calls `onLogGap`

---

### Flow 6: Switch to Timesheet View

**Scenario:** User switches from Tracker to Timesheet view.

**Steps:**
1. User sees "Tracker" tab active by default
2. User clicks "Timesheet" tab
3. Timesheet grid replaces the tracker view
4. Grid shows Mon–Sun columns with project/task rows and editable hour cells
5. User edits a cell
6. `onUpdateTimesheet` fires with updated data

**Expected Results:**
- [ ] "Tracker" and "Timesheet" tabs are visible
- [ ] Clicking "Timesheet" shows the weekly grid
- [ ] Grid has day columns and project/task rows
- [ ] Editing a cell calls `onUpdateTimesheet`

---

## Empty State Tests

### No Time Entries Today

**Setup:**
- `timeEntries` is empty `[]`
- No active timer

**Expected Results:**
- [ ] Timeline shows an empty state message
- [ ] "Add entry" action is still accessible
- [ ] Insights sidebar shows 0h total

### No Projects Available

**Setup:**
- `projects` is empty `[]`

**Expected Results:**
- [ ] Timer can still start
- [ ] Project dropdown shows empty state or "No projects" message

---

## Component Interaction Tests

### TimerPanel

**Renders correctly:**
- [ ] Shows elapsed time in HH:MM:SS format when timer is active
- [ ] Shows billable earnings when `hourlyRate > 0`
- [ ] Pulsing indicator visible when timer is active

**User interactions:**
- [ ] Clicking "Start" calls `onTimerStart`
- [ ] Clicking "Stop" calls `onTimerStop`
- [ ] Billable toggle changes between billable/non-billable

### InsightsSidebar

- [ ] Displays total hours, billable hours, non-billable hours
- [ ] Billable ratio bar reflects `billableSeconds / totalSeconds`
- [ ] Estimated earnings updates when active timer data changes

---

## Edge Cases

- [ ] Timer running for over 24 hours displays correctly (e.g., 25:00:00)
- [ ] Entry with 0-second duration is handled gracefully
- [ ] Gap card only appears for gaps > 15 minutes
- [ ] Timesheet grid handles weeks with no logged hours (all cells empty)
- [ ] Insights sidebar shows 0% when no billable entries
- [ ] Very long descriptions truncate in timeline rows

---

## Accessibility Checks

- [ ] Timer Start/Stop button has accessible label
- [ ] Entry fields are keyboard navigable
- [ ] Gap card "Log this time" button is keyboard accessible
- [ ] Tab switching is keyboard accessible

---

## Sample Test Data

```typescript
const mockEntry = {
  id: "entry-1",
  startTime: "2026-05-11T09:00:00Z",
  endTime: "2026-05-11T10:30:00Z",
  durationSeconds: 5400,
  description: "Design review",
  projectId: "proj-1",
  projectName: "Brand Refresh",
  taskId: "task-1",
  taskName: "UI Design",
  billable: true,
  hourlyRate: 120
}

const mockGap = {
  id: "gap-1",
  startTime: "2026-05-11T10:30:00Z",
  endTime: "2026-05-11T11:15:00Z",
  durationMinutes: 45
}

const mockActiveTimer = {
  id: "timer-1",
  projectId: "proj-1",
  projectName: "Brand Refresh",
  clientName: "Apex Studios",
  startTime: "2026-05-11T14:00:00Z",
  elapsedSeconds: 3600,
  billable: true,
  hourlyRate: 120,
  description: "Implementing feedback"
}
```
