# Projects & Clients

## Overview

Projects & Clients organizes work around who you work for and what you deliver. Users manage a hierarchy of Clients → Projects → Tasks, with each project carrying budget, billing rates, status, and team assignments. The section uses a two-panel layout that keeps the client list always visible while surfacing rich project detail on the right.

## User Flows

- Browse clients in the left panel; click a client to open their detail on the right
- View client detail across three tabs: Overview, Projects, and Time Logged
- Create a new client via quick-add in the client list header; edit client details inline
- Add a project to a client with name, budget, rate, deadline, status, and team members
- View project health: budget burn bar, overrun warning at 80%+, deadline countdown
- Change project status inline from the project card (Active, On Hold, Completed, Archived)
- Add tasks to a project with assignees, due dates, and billable flags
- Update task status and details inline; see estimated vs logged hours per task
- Search/filter clients by name

## Design Decisions

- Two-panel layout: scrollable client list left, tabbed detail panel right
- Client list items: name, industry tag, active project count, avatar initial
- Detail panel tabs: Overview (contact info + stats), Projects (cards with health indicators), Time Logged (per-project breakdown)
- Project cards expand to show tasks with estimated vs logged hours
- Mobile: panels stack vertically; detail panel slides over the list

## Data Shapes

**Entities:** `Client`, `Project`, `Task`, `ContactInfo`, `ClientStats`, `ProjectHealth`

## Visual Reference

See `screenshot.png` for the target UI design (if captured).

## Components Provided

- `ProjectsAndClients` — Root two-panel layout
- `ClientListPanel` — Left panel with search and client list
- `ClientDetail` — Right panel with Overview/Projects/Time Logged tabs
- `ProjectCard` — Project card with burn bar, status, and expandable tasks
- `TaskRow` — Individual task row with inline editing

## Callback Props

| Callback | Triggered When |
|----------|----------------|
| `onCreateClient` | User clicks "New client" |
| `onUpdateClient` | User edits client contact info |
| `onCreateProject` | User adds a project to a client |
| `onUpdateProject` | User edits project details |
| `onUpdateProjectStatus` | User changes project status |
| `onCreateTask` | User adds a task to a project |
| `onUpdateTask` | User edits task details |
