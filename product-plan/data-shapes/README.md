# Data Shapes

This directory documents the UI data contracts — the TypeScript interfaces that TrackFlow's components expect. These are the shapes the frontend needs; your backend and data layer should map to them.

## Core Entities

| Entity | Description |
|--------|-------------|
| `User` | The person using TrackFlow — solo freelancer or team member |
| `Client` | Organization or person work is performed for and billed to |
| `Project` | Body of work for a client, with budget, rate, and deadline |
| `Task` | Granular unit of work within a project, billable or not |
| `TimeEntry` | A single logged time block linked to user, project, and optionally task |
| `Invoice` | Billing document generated from billable time entries |
| `Employee` | Team member with employment type, weekly target hours, and HR details |
| `TimeOffRequest` | Leave request submitted by an employee, follows approve/deny workflow |

## Relationships

- Client → has many → Projects
- Project → belongs to → Client, has many → Tasks
- Task → belongs to → Project
- User → has many → TimeEntries
- TimeEntry → belongs to → User + Project + optional Task
- Invoice → belongs to → Client, references → TimeEntries (as line items snapshot)
- Employee → extends → User with attendance/employment details
- TimeOffRequest → belongs to → Employee

## Section-Specific Types

Each section has its own `types.ts` file in `sections/[section-id]/types.ts`. These define the exact prop interfaces the components accept:

- `sections/time-tracker/types.ts` — Timer, TimeEntry, Gap, Insights, Timesheet shapes
- `sections/projects-and-clients/types.ts` — Client, Project, Task shapes with health/budget computed fields
- `sections/dashboard/types.ts` — ActiveTimer, DaySummary, WeekSummary, ActiveProject, ActivityEvent
- `sections/reports-and-invoices/types.ts` — ReportEntry, ProjectBreakdown, Invoice, LineItem
- `sections/team-management/types.ts` — TeamMember, TimeOffRequest, MemberProject, AllTimeSummary

See `overview.ts` for shared types used across sections.
