# Milestone 3: Projects & Clients

> **Provide alongside:** `product-plan/product-overview.md`
> **Prerequisites:** Milestone 1 (Shell) complete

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

Implement the Projects & Clients section — the organizational backbone of TrackFlow. Users manage a hierarchy of Clients → Projects → Tasks with budget tracking, billing rates, and team assignments.

## Overview

This section uses a two-panel layout: a scrollable client list on the left and a tabbed detail panel on the right. The client list stays visible as users navigate project detail, providing persistent context.

**Key Functionality:**
- Browse and search clients in the left panel
- View client detail across three tabs: Overview, Projects, Time Logged
- Create clients and projects via quick-add actions
- View project health: budget burn bar, deadline countdown, team avatars
- Change project status inline without navigating away
- Manage tasks within projects with estimated vs logged hours

## Components Provided

Copy from `product-plan/sections/projects-and-clients/components/`:

- `ProjectsAndClients` — Root two-panel layout
- `ClientListPanel` — Left panel with search, client list, and quick-add
- `ClientDetail` — Right panel with Overview/Projects/Time Logged tabs
- `ProjectCard` — Project health card with expandable tasks
- `TaskRow` — Task row with inline status and hours

## Props Reference

```typescript
interface ProjectsAndClientsProps {
  clients: Client[]
  onCreateClient: () => void
  onUpdateClient: (id: string, update: Partial<Client>) => void
  onCreateProject: (clientId: string, project: Omit<Project, 'id'>) => void
  onUpdateProject: (id: string, update: Partial<Project>) => void
  onUpdateProjectStatus: (id: string, status: ProjectStatus) => void
  onCreateTask: (projectId: string, task: Omit<Task, 'id'>) => void
  onUpdateTask: (id: string, update: Partial<Task>) => void
}
```

**Callback props:**

| Callback | Triggered When |
|----------|----------------|
| `onCreateClient` | User clicks "New client" |
| `onUpdateClient` | User saves client contact info edits |
| `onCreateProject` | User adds a project to a client |
| `onUpdateProject` | User edits project details |
| `onUpdateProjectStatus` | User changes project status |
| `onCreateTask` | User adds a task to a project |
| `onUpdateTask` | User edits a task |

## Expected User Flows

### Flow 1: Create a New Client

1. User clicks "New client" in the client list header
2. Form/modal appears with fields for name and industry
3. User fills in details and confirms
4. **Outcome:** New client appears in the list and is auto-selected

### Flow 2: Add a Project to a Client

1. User selects a client (Projects tab active)
2. User clicks "Add project"
3. Form appears: name, budget type, budget amount, hourly rate, deadline
4. User fills in details and confirms
5. **Outcome:** New project card appears in the Projects tab with burn bar at 0%

### Flow 3: Change Project Status

1. User clicks the status badge on a project card
2. Dropdown shows: Active, On Hold, Completed, Archived
3. User selects a new status
4. **Outcome:** Status badge updates immediately on the card

### Flow 4: Manage Tasks

1. User expands a project card to see tasks
2. User clicks "Add task"
3. Task form: name, type, assignee, due date, billable flag
4. User creates the task
5. **Outcome:** Task row appears with 0h logged vs estimated hours

## Empty States

- **No clients:** Left panel shows empty state with "New client" CTA; right panel shows "Select a client" placeholder
- **Client with no projects:** Projects tab shows empty state with "Add project" CTA
- **Project with no tasks:** Expanded task list shows "No tasks" with "Add task" CTA

## Testing

See `product-plan/sections/projects-and-clients/tests.md` for UI behavior test specs.

## Files to Reference

- `product-plan/sections/projects-and-clients/README.md` — Feature overview
- `product-plan/sections/projects-and-clients/tests.md` — UI behavior test specs
- `product-plan/sections/projects-and-clients/components/` — React components
- `product-plan/sections/projects-and-clients/types.ts` — TypeScript interfaces
- `product-plan/sections/projects-and-clients/sample-data.json` — Test data

## Done When

- [ ] Two-panel layout renders with client list and detail panel
- [ ] Clicking a client updates the detail panel
- [ ] Client search/filter works in real time
- [ ] Clients can be created via the quick-add button
- [ ] Projects can be created, edited, and have status changed
- [ ] Tasks can be created and updated
- [ ] Budget burn bar reflects actual logged time/spend
- [ ] All three detail tabs (Overview, Projects, Time Logged) render correctly
- [ ] Responsive on mobile (panels stack vertically)
