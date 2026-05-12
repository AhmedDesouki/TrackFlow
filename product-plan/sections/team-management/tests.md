# Test Specs: Team Management

These test specs are **framework-agnostic**. Adapt them to your testing setup (Jest, Vitest, Playwright, Cypress, React Testing Library, etc.).

## Overview

Team Management has a member list + detail panel layout and a time-off queue view. Key flows: selecting members, approving/denying time-off requests, switching views, and inviting new members.

---

## User Flow Tests

### Flow 1: Select a Member and View Detail

**Scenario:** User clicks a member to view their detail panel.

**Setup:**
- Multiple members in `members` array
- First member pre-selected by default

**Steps:**
1. User sees member list on the left
2. User clicks a different member row
3. Detail panel updates to show selected member's info
4. Detail panel shows weekly hours, active projects, all-time stats, and time-off requests

**Expected Results:**
- [ ] Member list shows name, role, employment type, hours bar, and project chips
- [ ] Clicking a member updates the detail panel
- [ ] Selected member is visually highlighted (violet left border + tinted background)
- [ ] Detail panel shows member name, role, email, and employment type badge

---

### Flow 2: Approve a Time-Off Request (from Detail Panel)

**Scenario:** Manager approves a pending time-off request from the member detail panel.

**Setup:**
- Selected member has at least one `pending` time-off request

**Steps:**
1. User sees a pending time-off request in the detail panel
2. Request shows type, date range, and days count
3. "Approve" and "Deny" actions are visible
4. User clicks "Approve"
5. `onApproveTimeOff` fires with the request id

**Expected Results:**
- [ ] Pending requests show "Approve" and "Deny" buttons
- [ ] Clicking "Approve" calls `onApproveTimeOff` with correct request id
- [ ] Approved/denied requests do NOT show action buttons
- [ ] Request reason is displayed in italic if present

---

### Flow 3: Deny a Time-Off Request (from Queue View)

**Scenario:** Manager switches to Time-Off view and denies a request from the queue.

**Steps:**
1. User clicks "Time-Off" toggle button
2. Left panel switches to time-off queue view
3. Pending requests are sorted first and highlighted in amber
4. User clicks "Deny" on a pending request
5. `onDenyTimeOff` fires with the request id

**Expected Results:**
- [ ] "Members" and "Time-Off" toggle buttons are visible
- [ ] Clicking "Time-Off" shows the queue
- [ ] Pending count badge appears on the "Time-Off" button when > 0
- [ ] Pending requests have amber background tint
- [ ] Clicking "Deny" calls `onDenyTimeOff` with correct request id

---

### Flow 4: Search for a Member

**Scenario:** User searches for a team member by name.

**Steps:**
1. User types a name in the search field
2. Member list filters to show matching names/roles
3. User clears the search field
4. Full member list is restored

**Expected Results:**
- [ ] Search input is visible
- [ ] Typing filters the list in real time
- [ ] No matches shows "No members found." empty state
- [ ] Clearing the field restores full list
- [ ] Searching switches view to "Members" (not "Time-Off")

---

### Flow 5: Invite a New Team Member

**Scenario:** User clicks "Invite" to add a new member.

**Steps:**
1. User sees "Invite" button in the toolbar
2. User clicks "Invite"
3. `onInviteMember` fires

**Expected Results:**
- [ ] "Invite" button is visible in the toolbar
- [ ] Clicking calls `onInviteMember`

---

### Flow 6: Close the Detail Panel

**Scenario:** User closes the member detail panel.

**Steps:**
1. A member is selected and detail panel is visible
2. User clicks the "X" close button in the detail panel
3. Detail panel closes
4. `selectedMemberId` is cleared (no member selected)

**Expected Results:**
- [ ] Close button is visible in the detail panel header
- [ ] Clicking it hides the detail panel

---

## Empty State Tests

### No Members

**Setup:**
- `members: []`

**Expected Results:**
- [ ] Member list shows "No members found." message
- [ ] Detail panel area is empty or hidden
- [ ] "Invite" button is still visible

### No Time-Off Requests

**Setup:**
- `timeOffRequests: []`

**Expected Results:**
- [ ] Time-Off queue shows empty state with calendar icon and message
- [ ] No pending count badge on "Time-Off" toggle

### Member with No Projects

**Setup:**
- Selected member has `projects: []`

**Expected Results:**
- [ ] Projects section in detail panel shows "No active project assignments."
- [ ] No project chips in the member list row

### Member with No Time-Off Requests

**Setup:**
- Selected member has `timeOffRequests: []`

**Expected Results:**
- [ ] Time-Off section shows "No time-off requests." with calendar icon

---

## Component Interaction Tests

### TeamManagement (Overview Strip)

- [ ] 4 summary stats render: Total Members, Active Today, Idle This Week, Pending Time-Off
- [ ] Stats values match the `teamSummary` prop

### Member List Row

- [ ] Avatar shows colored background with initials
- [ ] Active timer pulse dot appears when `hasActiveTimer: true`
- [ ] "Idle" badge appears when `weeklyLoggedHours / weeklyTargetHours < 0.5`
- [ ] Hours bar width reflects `weeklyLoggedHours / weeklyTargetHours * 100%`
- [ ] Idle members get amber hours bar; active get violet
- [ ] Up to 3 project chips shown; "+N" overflow for more

### MemberDetailPanel

- [ ] Weekly hours progress bar reflects `weeklyLoggedHours / weeklyTargetHours`
- [ ] "Weekly target reached" shown when `hoursRemaining <= 0`
- [ ] "X h remaining" shown when target not yet met
- [ ] All-time stats: total hours, billable %, estimated earnings
- [ ] "Idle" badge in header when member is idle

---

## Edge Cases

- [ ] Member with `weeklyTargetHours: 0` does not cause division-by-zero error
- [ ] Time-off request spanning a single day shows only one date (not a range)
- [ ] Time-off request with `days > 1` shows "X days" (plural)
- [ ] Time-off request with `days === 1` shows "1 day" (singular)
- [ ] Member with over 100% weekly hours shows bar capped at 100%
- [ ] All-time earnings displayed as "$Xk" (abbreviated)

---

## Accessibility Checks

- [ ] Member list rows are keyboard navigable
- [ ] Approve/Deny buttons have accessible labels
- [ ] Search field has a label or placeholder
- [ ] Close button in detail panel has accessible label
- [ ] Toggle buttons have clear active state for screen readers

---

## Sample Test Data

```typescript
const mockMember = {
  id: "member-1",
  name: "Sarah Chen",
  role: "Senior Designer",
  email: "sarah@trackflow.io",
  avatarInitials: "SC",
  avatarColor: "violet",
  employmentType: "full-time",
  weeklyLoggedHours: 28,
  weeklyTargetHours: 40,
  hasActiveTimer: false,
  projects: [
    { id: "proj-1", name: "Brand Refresh", clientName: "Apex Studios", colorAccent: "violet" }
  ],
  allTimeSummary: {
    totalHours: 1240,
    billableHours: 992,
    estimatedEarnings: 119040
  },
  timeOffRequests: []
}

const mockTimeOffRequest = {
  id: "req-1",
  memberId: "member-1",
  memberName: "Sarah Chen",
  avatarInitials: "SC",
  avatarColor: "violet",
  type: "vacation",
  startDate: "2026-06-02",
  endDate: "2026-06-06",
  days: 5,
  status: "pending",
  reason: "Annual family vacation"
}
```
