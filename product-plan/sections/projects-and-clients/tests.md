# Test Specs: Projects & Clients

These test specs are **framework-agnostic**. Adapt them to your testing setup (Jest, Vitest, Playwright, Cypress, React Testing Library, etc.).

## Overview

Projects & Clients is a two-panel section managing Clients → Projects → Tasks. Key flows: selecting clients, creating clients and projects, updating project status, managing tasks, and viewing time-logged data.

---

## User Flow Tests

### Flow 1: Browse and Select a Client

**Scenario:** User selects a client from the list to view their details.

#### Success Path

**Setup:**
- Multiple clients in `clients` array
- First client pre-selected by default

**Steps:**
1. User sees the client list on the left panel
2. User clicks on a client row
3. Right panel updates to show selected client's details
4. "Projects" tab is active by default

**Expected Results:**
- [ ] Client list shows client name, industry, and project count
- [ ] Clicking a client updates the right panel
- [ ] Right panel shows the selected client's name
- [ ] "Projects" tab is active by default after selection

---

### Flow 2: Create a New Client

**Scenario:** User creates a new client from the list header.

**Steps:**
1. User clicks "New client" button in the client list header
2. Client creation form or modal appears
3. User enters client name and industry
4. User confirms creation
5. `onCreateClient` fires with the new client data

**Expected Results:**
- [ ] "New client" button is visible in the client list
- [ ] Clicking it triggers a form/modal
- [ ] Confirming calls `onCreateClient`
- [ ] New client appears in the list

---

### Flow 3: Add a Project to a Client

**Scenario:** User adds a project to the currently selected client.

**Setup:**
- A client is selected
- "Projects" tab is active

**Steps:**
1. User clicks "Add project" button in the Projects tab
2. Project creation form appears with fields: name, budget type, budget amount, hourly rate, deadline, team members
3. User fills in project details
4. User confirms
5. `onCreateProject` fires with `clientId` and project data

**Expected Results:**
- [ ] "Add project" button is accessible in the Projects tab
- [ ] Form collects name, budget, rate, deadline
- [ ] Confirming calls `onCreateProject` with the correct client id
- [ ] New project card appears in the Projects tab

---

### Flow 4: Change Project Status

**Scenario:** User changes a project's status from Active to On Hold.

**Setup:**
- At least one project visible in Projects tab

**Steps:**
1. User finds a project card with "Active" status badge
2. User clicks the status dropdown/button on the card
3. Status options appear: Active, On Hold, Completed, Archived
4. User selects "On Hold"
5. `onUpdateProjectStatus` fires with `projectId` and `"on-hold"`

**Expected Results:**
- [ ] Current status is displayed on the project card
- [ ] Status change is accessible without navigating away
- [ ] `onUpdateProjectStatus` called with correct arguments
- [ ] Status badge updates on the card

---

### Flow 5: Add and Manage Tasks

**Scenario:** User adds a task to a project and updates its status.

**Steps:**
1. User expands a project card to view tasks
2. User clicks "Add task"
3. Task form appears: name, type (category/deliverable), assignee, due date, billable flag
4. User creates the task — `onCreateTask` fires
5. User clicks a task row's status to update it — `onUpdateTask` fires

**Expected Results:**
- [ ] Tasks are expandable within project cards
- [ ] "Add task" is visible per project
- [ ] `onCreateTask` called with project id and task data
- [ ] Task appears in the expanded list
- [ ] `onUpdateTask` called when task status changes

---

### Flow 6: Search Clients

**Scenario:** User searches for a client by name.

**Steps:**
1. User types in the search field in the client list header
2. List filters to show only matching clients (by name or industry)
3. User clears the search field
4. Full list is restored

**Expected Results:**
- [ ] Search field is visible in the client list
- [ ] Typing filters the client list in real time
- [ ] Clearing the field restores all clients
- [ ] "0 clients" or empty state shown when no matches

---

## Empty State Tests

### No Clients

**Setup:**
- `clients` is empty `[]`

**Expected Results:**
- [ ] Left panel shows empty state message
- [ ] Right panel shows "Select a client" placeholder
- [ ] "New client" button is still visible and functional

### Client with No Projects

**Setup:**
- Selected client has `projects: []`

**Expected Results:**
- [ ] Projects tab shows empty state: "No projects yet"
- [ ] "Add project" CTA is visible
- [ ] Overview tab still shows client contact info

### Project with No Tasks

**Setup:**
- A project exists but has `tasks: []`

**Expected Results:**
- [ ] Expanding the project card shows "No tasks" message
- [ ] "Add task" is visible

---

## Component Interaction Tests

### ClientListPanel

- [ ] Renders each client with name, industry badge, and project count
- [ ] Selected client is visually highlighted
- [ ] Search input filters the list in real time

### ProjectCard

- [ ] Budget burn bar width reflects `burnPercent`
- [ ] Bar color changes to amber at 80%+ and red at 100%+
- [ ] Deadline chip shows days remaining or "Due today" or "X days overdue"
- [ ] Team avatars (up to 3) + overflow count are rendered
- [ ] Status dropdown is accessible on the card

---

## Edge Cases

- [ ] Client name longer than 30 characters truncates in the list
- [ ] Project with 100%+ budget burn shows red burn bar and warning
- [ ] Overdue deadline (negative days) displays "Xd overdue" in red
- [ ] Project with 0 team members still renders card without avatar errors
- [ ] Empty search query restores full client list

---

## Accessibility Checks

- [ ] Client list items are keyboard navigable
- [ ] Detail panel tabs are keyboard accessible
- [ ] Status dropdowns have accessible labels
- [ ] Form fields have associated labels

---

## Sample Test Data

```typescript
const mockClient = {
  id: "client-1",
  name: "Apex Studios",
  industry: "Design Agency",
  avatarInitial: "A",
  avatarColor: "violet",
  activeProjectCount: 2,
  contact: {
    email: "hello@apexstudios.com",
    phone: "+1 (555) 234-5678",
    website: "apexstudios.com",
    notes: "Prefers async communication"
  }
}

const mockProject = {
  id: "proj-1",
  clientId: "client-1",
  name: "Brand Refresh",
  status: "active",
  budget: { type: "money", amount: 8000 },
  loggedAmount: 5200,
  hourlyRate: 120,
  deadline: "2026-06-15",
  teamMembers: ["Sarah Chen", "Marcus Reid"],
  colorAccent: "violet"
}

const mockTask = {
  id: "task-1",
  projectId: "proj-1",
  name: "UI Design",
  type: "deliverable",
  status: "in-progress",
  billable: true,
  estimatedHours: 20,
  loggedHours: 14
}
```
