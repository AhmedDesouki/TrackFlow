# Milestone 6: Team Management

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

Implement Team Management — the HR and visibility layer for workspace owners and managers. Users monitor team utilization, manage time-off requests, and invite new members.

## Overview

The section leads with a 4-stat overview strip, then a two-column layout: a member list with hours bars and project chips on the left, and a scrollable detail panel on the right. A toggle switches the left panel to a team-level time-off queue.

**Key Functionality:**
- Aggregate team stats: total members, active today, idle, pending time-off
- Browse and search team members by name or role
- View per-member weekly hours vs target with idle detection
- Detail panel: weekly progress, active projects, all-time stats, time-off requests
- Approve or deny time-off requests per member or from the queue view
- Invite new team members

## Components Provided

Copy from `product-plan/sections/team-management/components/`:

- `TeamManagement` — Root layout: overview strip + member list + time-off queue
- `MemberDetailPanel` — Per-member detail with weekly stats, projects, time-off

## Props Reference

```typescript
interface TeamManagementProps {
  teamSummary: TeamSummary
  members: TeamMember[]
  timeOffRequests: TimeOffRequest[]
  onApproveTimeOff?: (requestId: string) => void
  onDenyTimeOff?: (requestId: string) => void
  onViewMember?: (memberId: string) => void
  onInviteMember?: () => void
}
```

**Callback props:**

| Callback | Triggered When |
|----------|----------------|
| `onApproveTimeOff` | User clicks "Approve" on a pending request |
| `onDenyTimeOff` | User clicks "Deny" on a pending request |
| `onViewMember` | User navigates to full member profile |
| `onInviteMember` | User clicks "Invite" |

## Expected User Flows

### Flow 1: View Member Detail

1. User sees the member list on the left
2. User clicks a member row
3. Detail panel on the right shows member info
4. Panel shows: weekly hours bar, active projects, all-time stats, time-off requests
5. **Outcome:** Manager gets a full picture of the member's activity

### Flow 2: Approve a Time-Off Request (from Detail)

1. User selects a member with a pending time-off request
2. Detail panel shows the request with "Approve" and "Deny" buttons
3. User clicks "Approve"
4. `onApproveTimeOff(requestId)` fires
5. **Outcome:** Request status changes to "Approved"; action buttons disappear

### Flow 3: Manage Time-Off from Queue View

1. User clicks "Time-Off" toggle in the toolbar
2. Left panel shows all team-level time-off requests sorted pending-first
3. Pending requests have amber background; "Approve" / "Deny" inline
4. User approves or denies a request
5. **Outcome:** Request status updates in the queue

### Flow 4: Invite a Team Member

1. User clicks the "Invite" button in the toolbar
2. `onInviteMember()` fires
3. **Outcome:** Invitation flow begins (email form, magic link, etc.)

## Empty States

- **No members:** Member list shows "No members found." with "Invite" button visible
- **No time-off requests:** Queue shows empty state with calendar icon
- **Member with no projects:** Detail panel projects section shows "No active project assignments."
- **Member with no time-off:** Detail panel shows "No time-off requests."

## Testing

See `product-plan/sections/team-management/tests.md` for UI behavior test specs.

## Files to Reference

- `product-plan/sections/team-management/README.md` — Feature overview
- `product-plan/sections/team-management/tests.md` — UI behavior test specs
- `product-plan/sections/team-management/components/` — React components
- `product-plan/sections/team-management/types.ts` — TypeScript interfaces
- `product-plan/sections/team-management/sample-data.json` — Test data
- `product-plan/sections/team-management/screenshot.png` — Visual reference

## Done When

- [ ] Overview strip shows real aggregate stats
- [ ] Member list renders with hours bars and idle detection
- [ ] Clicking a member opens the detail panel
- [ ] Detail panel shows weekly hours, active projects, all-time stats
- [ ] Time-off requests are visible per member in the detail panel
- [ ] Approve/deny actions update request status
- [ ] Time-Off queue view shows all team requests sorted by pending-first
- [ ] Member search/filter works in real time
- [ ] Invite button triggers the invitation flow
- [ ] Responsive on mobile (detail panel overlays list)
