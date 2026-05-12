# Milestone 5: Reports & Invoices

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

Implement Reports & Invoices — the financial visibility and billing management feature. Users analyze time data in four report views and manage the full invoice lifecycle from draft to paid.

## Overview

This section has two top-level tabs: Reports and Invoices. Reports surfaces time data with filters and four sub-views (Summary, Detailed, Weekly, Team). Invoices manages the billing workflow with status filtering and per-invoice actions.

**Key Functionality:**
- Filter reports by date range, client, project, and billable status
- View four report formats: project summary with sparklines, detailed entry log, weekly period breakdown, team member breakdown
- Export reports as PDF or CSV
- Filter invoices by status: All, Draft, Sent, Paid, Overdue
- Create, send, mark-as-paid, and duplicate invoices
- Overdue invoices surface prominently (badge in tab, red left border on card, sorted first)

## Components Provided

Copy from `product-plan/sections/reports-and-invoices/components/`:

- `ReportsAndInvoices` — Root component with sticky top-level tabs
- `ReportPanel` — Reports tab: filter bar, stats, sub-tabs, table views
- `InvoicePanel` — Invoices tab: status filter, invoice list, per-card actions

## Props Reference

```typescript
interface ReportsAndInvoicesProps {
  reportFilters: ReportFilters
  reportSummary: ReportSummary
  reportEntries: ReportEntry[]
  byProject: ProjectBreakdown[]
  byClient: ClientBreakdown[]
  byMember: MemberBreakdown[]
  byPeriod: PeriodBreakdown[]
  invoices: Invoice[]
  onFilterChange?: (filters: ReportFilters) => void
  onExportReport?: (format: 'pdf' | 'csv') => void
  onCreateInvoice?: () => void
  onViewInvoice?: (id: string) => void
  onSendInvoice?: (id: string) => void
  onMarkInvoicePaid?: (id: string) => void
  onDuplicateInvoice?: (id: string) => void
}
```

**Callback props:**

| Callback | Triggered When |
|----------|----------------|
| `onFilterChange` | User changes date range, client, project, or billable filter |
| `onExportReport` | User selects PDF or CSV from Export dropdown |
| `onCreateInvoice` | User clicks "New Invoice" |
| `onViewInvoice` | User clicks "View" on an invoice card |
| `onSendInvoice` | User clicks "Send invoice" on a draft |
| `onMarkInvoicePaid` | User clicks "Mark as paid" on a sent/overdue invoice |
| `onDuplicateInvoice` | User clicks "Duplicate" on any invoice |

## Expected User Flows

### Flow 1: Filter and View a Report

1. User is on the Reports tab (default)
2. User clicks the date range button and sets a custom range
3. `onFilterChange` fires with updated `dateRange`
4. User clicks the billable segmented control → "Billable only"
5. `onFilterChange` fires with `billable: "billable"`
6. **Outcome:** Report stats and tables update to reflect the filters

### Flow 2: Export a Report

1. User clicks the "Export" button in the filter bar
2. Dropdown shows PDF and CSV options
3. User clicks "CSV"
4. `onExportReport("csv")` fires
5. **Outcome:** File download begins (or export job triggered)

### Flow 3: Send a Draft Invoice

1. User clicks "Invoices" tab
2. User finds a Draft invoice card
3. User clicks "Send invoice"
4. `onSendInvoice(id)` fires
5. **Outcome:** Invoice status changes to "Sent"

### Flow 4: Mark an Invoice as Paid

1. User filters by "Overdue" to see overdue invoices
2. User finds an overdue invoice card
3. User clicks "Mark as paid"
4. `onMarkInvoicePaid(id)` fires
5. **Outcome:** Invoice status changes to "Paid"; removed from overdue view

## Empty States

- **No invoices:** Invoice list shows "No invoices found." with "New Invoice" button visible
- **Filtered to 0 invoices:** Empty state for the selected status filter
- **No report entries:** Tables render empty (0 rows, "0h" totals)

## Testing

See `product-plan/sections/reports-and-invoices/tests.md` for UI behavior test specs.

## Files to Reference

- `product-plan/sections/reports-and-invoices/README.md` — Feature overview
- `product-plan/sections/reports-and-invoices/tests.md` — UI behavior test specs
- `product-plan/sections/reports-and-invoices/components/` — React components
- `product-plan/sections/reports-and-invoices/types.ts` — TypeScript interfaces
- `product-plan/sections/reports-and-invoices/sample-data.json` — Test data
- `product-plan/sections/reports-and-invoices/screenshot.png` — Visual reference

## Done When

- [ ] Reports and Invoices tabs switch correctly
- [ ] Overdue count badge appears in the Invoices tab when overdue invoices exist
- [ ] Report filters are wired to real data queries
- [ ] All four report sub-views render correctly (Summary, Detailed, Weekly, Team)
- [ ] Export triggers file download or backend export job
- [ ] Invoice list filters by status correctly
- [ ] Invoice actions (send, mark paid, duplicate) call correct callbacks
- [ ] Overdue invoices are sorted first and styled with red left border
- [ ] Responsive on mobile (table horizontal scrolling)
