# TrackFlow — Complete Implementation Instructions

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

## Testing

Each section includes a `tests.md` file with UI behavior test specs. These are **framework-agnostic** — adapt them to your testing setup.

**For each section:**
1. Read `product-plan/sections/[section-id]/tests.md`
2. Write tests for key user flows (success and failure paths)
3. Implement the feature to make tests pass
4. Refactor while keeping tests green

---

## Product Overview

**TrackFlow** is a time-tracking SaaS for freelancers, teams, and agencies. It enables accurate time recording, project budget management, client invoicing, and team utilization visibility.

**The five core sections:**

1. **Time Tracker** — Live timer + activity timeline + weekly timesheet
2. **Projects & Clients** — Client and project management with budget tracking
3. **Dashboard** — At-a-glance command center with live stats
4. **Reports & Invoices** — Financial reporting and invoice management
5. **Team Management** — Team utilization, time-off, and HR visibility

**Design system:**
- Primary: `violet` — buttons, active states, accents
- Secondary: `amber` — warnings, highlights
- Neutral: `slate` — backgrounds, borders, text
- Fonts: Space Grotesk (UI/headings), Inter (body), JetBrains Mono (numbers)

---

# Milestone 1: Shell

## Goal

Set up design tokens and the application shell — the persistent navigation chrome that wraps all sections.

## Design System

Configure your styling system using the tokens in `product-plan/design-system/`:

- `tokens.css` — CSS custom properties
- `tailwind-colors.md` — Tailwind color role reference
- `fonts.md` — Google Fonts import and usage

## Application Shell

Copy from `product-plan/shell/components/`:

- `AppShell.tsx` — Fixed `w-64` left sidebar + scrollable content area
- `MainNav.tsx` — Navigation links with icons
- `UserMenu.tsx` — User avatar and logout menu at sidebar bottom

**Navigation routes:**

| Label | Route |
|-------|-------|
| Dashboard | `/dashboard` |
| Time Tracker | `/time-tracker` |
| Projects | `/projects` |
| Reports | `/reports` |
| Team | `/team` |
| Notifications | `/notifications` |

**User Menu props:** `userName`, `avatarUrl?`, `onLogout`

## Done When

- [ ] Design tokens configured
- [ ] Shell renders with sidebar navigation
- [ ] Navigation links to correct routes
- [ ] User menu works
- [ ] Responsive on mobile

---

# Milestone 2: Time Tracker

## Goal

Implement the core time-recording feature: live timer, activity timeline, gap detection, and weekly timesheet.

## Overview

The Time Tracker is the primary daily tool. Tracker tab: live timer panel + chronological activity timeline. Timesheet tab: Mon–Sun editable weekly grid. Persistent insights sidebar: live stats.

**Key Functionality:**
- One-click timer start/stop with live elapsed time
- Inline project/task/description assignment while timer runs
- Timeline with inline-editable entries
- Gap detection cards for untracked intervals > 15 min
- Weekly timesheet grid with editable cells
- Insights sidebar: total hours, billable %, estimated earnings

## Components

Copy from `product-plan/sections/time-tracker/components/`:
`TimeTracker`, `TimerPanel`, `ActivityTimeline`, `TimeEntryRow`, `GapCard`, `InsightsSidebar`, `TimesheetView`

## Callback Props

| Callback | Triggered When |
|----------|----------------|
| `onTimerStart` | User clicks Start |
| `onTimerStop` | User clicks Stop |
| `onTimerUpdate` | User changes project/task/description/billable |
| `onAddEntry` | User manually adds a past entry |
| `onUpdateEntry` | User edits an entry inline |
| `onDeleteEntry` | User deletes an entry |
| `onLogGap` | User clicks "Log this time" on a gap card |
| `onUpdateTimesheet` | User edits a timesheet cell |

## Expected User Flows

### Start and Stop the Timer
1. User clicks Start → timer counts up
2. User assigns project, task, and description inline
3. User clicks Stop → entry logged to timeline

### Edit a Timeline Entry Inline
1. User clicks a field on an entry row
2. Field becomes editable in place (no modal)
3. User edits and presses Enter → `onUpdateEntry` fires

### Act on a Gap Card
1. Gap card appears between entries for untracked time
2. User clicks "Log this time"
3. `onLogGap` fires with the gap's time range

### Use the Timesheet
1. User clicks "Timesheet" tab
2. Weekly grid appears with editable hour cells
3. User edits a cell → `onUpdateTimesheet` fires

## Empty States
- No entries today: timeline empty state with "Add entry" CTA
- No projects: timer starts anyway; dropdown shows "No projects"
- No timesheet data: grid renders with empty cells

## Files
- `product-plan/sections/time-tracker/README.md`
- `product-plan/sections/time-tracker/tests.md`
- `product-plan/sections/time-tracker/components/`
- `product-plan/sections/time-tracker/types.ts`
- `product-plan/sections/time-tracker/sample-data.json`

## Done When
- [ ] Tracker tab with live timer and timeline works
- [ ] Timer start/stop wired to real functionality
- [ ] Entries editable inline; delete works
- [ ] Gap cards appear and log correctly
- [ ] Insights sidebar reflects live data
- [ ] Timesheet tab renders with editable cells
- [ ] Responsive on mobile

---

# Milestone 3: Projects & Clients

## Goal

Implement the organizational backbone: Client → Project → Task hierarchy with budget tracking and team assignments.

## Overview

Two-panel layout: client list (left) + tabbed detail panel (right). Three detail tabs: Overview, Projects, Time Logged. Project cards show budget burn bar, deadline chip, and team avatars.

**Key Functionality:**
- Browse/search clients; select to view detail
- Create clients and projects via quick-add
- Project health: burn bar, deadline countdown, overrun warning at 80%
- Change project status inline
- Manage tasks with estimated vs logged hours

## Components

Copy from `product-plan/sections/projects-and-clients/components/`:
`ProjectsAndClients`, `ClientListPanel`, `ClientDetail`, `ProjectCard`, `TaskRow`

## Callback Props

| Callback | Triggered When |
|----------|----------------|
| `onCreateClient` | User clicks "New client" |
| `onUpdateClient` | User saves client edits |
| `onCreateProject` | User adds a project |
| `onUpdateProject` | User edits project details |
| `onUpdateProjectStatus` | User changes project status |
| `onCreateTask` | User adds a task |
| `onUpdateTask` | User edits a task |

## Expected User Flows

### Create a New Client
1. User clicks "New client" → form appears
2. User fills in name and industry → `onCreateClient` fires
3. New client auto-selected in list

### Add a Project to a Client
1. User opens Projects tab for a client
2. User clicks "Add project" → form with budget, rate, deadline
3. `onCreateProject(clientId, projectData)` fires

### Change Project Status
1. User clicks the status badge on a project card
2. Dropdown: Active, On Hold, Completed, Archived
3. `onUpdateProjectStatus(projectId, status)` fires

## Empty States
- No clients: empty left panel + "Select a client" right panel placeholder
- Client with no projects: "No projects yet" with "Add project" CTA
- Project with no tasks: "No tasks" with "Add task" CTA

## Files
- `product-plan/sections/projects-and-clients/README.md`
- `product-plan/sections/projects-and-clients/tests.md`
- `product-plan/sections/projects-and-clients/components/`
- `product-plan/sections/projects-and-clients/types.ts`
- `product-plan/sections/projects-and-clients/sample-data.json`

## Done When
- [ ] Two-panel layout works; clicking client updates detail
- [ ] Search/filter works in real time
- [ ] Clients, projects, and tasks can be created and edited
- [ ] Budget burn bar reflects real data
- [ ] Status dropdown works inline
- [ ] All three detail tabs render correctly
- [ ] Responsive (panels stack on mobile)

---

# Milestone 4: Dashboard

## Goal

Implement the at-a-glance command center that aggregates data from across TrackFlow into a single bento grid view.

## Overview

The Dashboard is the home/landing page. It shows the active timer, day/week stats, quick actions, weekly bar chart, billable split, active project cards, and recent activity feed.

**Key Functionality:**
- Live timer card: current project, elapsed time, session earnings
- Start/stop timer from the dashboard
- 4-stat grid: today's hours, weekly hours, billable %, estimated earnings
- Quick actions: Start timer, Log time, Create invoice, View projects
- Weekly bar chart (billable vs non-billable split per day)
- Billable split card with daily goal progress bar
- Active project cards with burn bars and deadline chips
- Recent activity feed with typed event icons

## Components

Copy from `product-plan/sections/dashboard/components/`:
`Dashboard`, `TimerCard`, `WeeklyChart`, `DashboardProjectCard`, `ActivityFeed`

## Callback Props

| Callback | Triggered When |
|----------|----------------|
| `onTimerStart` | User clicks "Start timer" |
| `onTimerStop` | User clicks "Stop" |
| `onLogTime` | User clicks "Log time" quick action |
| `onCreateInvoice` | User clicks "Create invoice" quick action |
| `onViewProject` | User clicks a project card |
| `onViewAllActivity` | User clicks "View all" in activity feed |

## Expected User Flows

### Start Timer from Dashboard
1. Timer card shows idle state
2. User clicks "Start timer" → `onTimerStart` fires
3. Dashboard updates to show live timer

### Navigate to Project
1. User clicks a project card
2. `onViewProject(projectId)` fires
3. App navigates to Projects & Clients for that project

## Empty States
- No active timer: timer card shows "No active timer" + "Start tracking" message
- No active projects: grid renders empty without error
- No recent activity: feed renders empty gracefully

## Files
- `product-plan/sections/dashboard/README.md`
- `product-plan/sections/dashboard/tests.md`
- `product-plan/sections/dashboard/components/`
- `product-plan/sections/dashboard/types.ts`
- `product-plan/sections/dashboard/sample-data.json`
- `product-plan/sections/dashboard/screenshot.png`

## Done When
- [ ] Dashboard renders at home/dashboard route with real data
- [ ] Timer card shows live state when timer is active
- [ ] Stats grid shows real today's and weekly hours
- [ ] Weekly chart renders with billable/non-billable split
- [ ] Project cards link to project detail
- [ ] Activity feed shows real recent events
- [ ] Quick actions work correctly
- [ ] Responsive (bento collapses to single column on mobile)

---

# Milestone 5: Reports & Invoices

## Goal

Implement financial reporting and invoice management — four report views and a full invoice lifecycle.

## Overview

Two top-level sticky tabs: Reports and Invoices. Reports has a filter bar and four sub-views. Invoices has status filtering and per-card actions.

**Key Functionality:**
- Filter reports by date range, client, project, billable status
- Four report sub-views: Summary (by project with sparklines), Detailed (entry-level log), Weekly (period breakdown), Team (per-member)
- Export as PDF or CSV
- Filter invoices by status: All, Draft, Sent, Paid, Overdue
- Create, send, mark-paid, and duplicate invoices
- Overdue badge in Invoices tab; overdue cards sorted first with red left border

## Components

Copy from `product-plan/sections/reports-and-invoices/components/`:
`ReportsAndInvoices`, `ReportPanel`, `InvoicePanel`

## Callback Props

| Callback | Triggered When |
|----------|----------------|
| `onFilterChange` | User changes any report filter |
| `onExportReport` | User selects export format |
| `onCreateInvoice` | User clicks "New Invoice" |
| `onViewInvoice` | User clicks "View" on an invoice |
| `onSendInvoice` | User clicks "Send invoice" on a draft |
| `onMarkInvoicePaid` | User clicks "Mark as paid" |
| `onDuplicateInvoice` | User clicks "Duplicate" |

## Expected User Flows

### Filter Report
1. User sets date range → `onFilterChange` fires with updated `dateRange`
2. User selects "Billable" → `onFilterChange` fires with `billable: "billable"`

### Send a Draft Invoice
1. User finds Draft invoice
2. Clicks "Send invoice" → `onSendInvoice(id)` fires
3. Invoice status changes to "Sent"

### Mark Invoice Paid
1. User finds Overdue invoice
2. Clicks "Mark as paid" → `onMarkInvoicePaid(id)` fires
3. Invoice status changes to "Paid"

## Empty States
- No invoices: "No invoices found." + "New Invoice" visible
- Filtered to 0: empty state for selected status
- No report entries: tables show 0h totals

## Files
- `product-plan/sections/reports-and-invoices/README.md`
- `product-plan/sections/reports-and-invoices/tests.md`
- `product-plan/sections/reports-and-invoices/components/`
- `product-plan/sections/reports-and-invoices/types.ts`
- `product-plan/sections/reports-and-invoices/sample-data.json`
- `product-plan/sections/reports-and-invoices/screenshot.png`

## Done When
- [ ] Reports and Invoices tabs switch correctly
- [ ] Overdue badge appears in Invoices tab
- [ ] Report filters connect to real data queries
- [ ] All four report sub-views render correctly
- [ ] Export triggers download or backend job
- [ ] Invoice status filtering works
- [ ] Invoice actions (send, mark paid, duplicate) work
- [ ] Responsive (tables scroll horizontally on mobile)

---

# Milestone 6: Team Management

## Goal

Implement team visibility, utilization tracking, time-off management, and member invitations.

## Overview

Overview strip → two-column layout (member list + detail panel). Toggle switches left panel to time-off queue. Idle detection: members under 50% of weekly target hours are flagged.

**Key Functionality:**
- 4-stat overview: total members, active today, idle, pending time-off
- Browse/search members; click to open detail panel
- Per-member: weekly hours bar (idle = amber), project chips, active timer dot
- Detail panel: weekly progress, active projects, all-time stats, time-off requests
- Approve/deny time-off requests from detail panel or queue view
- Invite new team members

## Components

Copy from `product-plan/sections/team-management/components/`:
`TeamManagement`, `MemberDetailPanel`

## Callback Props

| Callback | Triggered When |
|----------|----------------|
| `onApproveTimeOff` | User clicks "Approve" |
| `onDenyTimeOff` | User clicks "Deny" |
| `onViewMember` | User navigates to full profile |
| `onInviteMember` | User clicks "Invite" |

## Expected User Flows

### View Member Detail
1. User clicks a member row
2. Detail panel shows weekly hours, projects, all-time stats, time-off

### Approve a Time-Off Request
1. User opens a member with pending requests
2. Clicks "Approve" → `onApproveTimeOff(requestId)` fires
3. Request status changes to "Approved"

### Manage from Queue
1. User clicks "Time-Off" toggle
2. Queue shows all requests sorted pending-first
3. User approves or denies requests inline

## Empty States
- No members: "No members found." + Invite button visible
- No time-off requests: queue shows empty state with calendar icon
- Member with no projects: "No active project assignments."

## Files
- `product-plan/sections/team-management/README.md`
- `product-plan/sections/team-management/tests.md`
- `product-plan/sections/team-management/components/`
- `product-plan/sections/team-management/types.ts`
- `product-plan/sections/team-management/sample-data.json`
- `product-plan/sections/team-management/screenshot.png`

## Done When
- [ ] Overview strip shows real aggregate stats
- [ ] Member list with hours bars and idle detection works
- [ ] Clicking member opens detail panel with real data
- [ ] Approve/deny time-off works from both detail and queue
- [ ] Member search/filter works in real time
- [ ] Invite button triggers invitation flow
- [ ] Responsive (detail panel overlays list on mobile)
