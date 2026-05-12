# Reports & Invoices

## Overview

Reports & Invoices is the financial visibility layer of TrackFlow. It surfaces time data in four report views (Summary by project, Detailed entries, Weekly breakdown, Team breakdown) and manages the full invoice lifecycle — from draft through sent and paid. Overdue invoices are surfaced prominently across both the tab badge and the invoice list.

## User Flows

- Switch between Reports and Invoices via the top-level tab bar
- In Reports: filter by date range, client, project, and billable/non-billable
- View summary stats: total hours, billable hours, billable %, and estimated earnings
- Drill into four report sub-views: Summary (by project with sparklines), Detailed (entry-level log), Weekly (period breakdown), Team (per-member breakdown)
- Export reports as PDF or CSV via the Export button
- In Invoices: filter invoices by status (All, Draft, Sent, Paid, Overdue)
- Create a new invoice with "New Invoice"
- Send a draft invoice directly from the invoice card
- Mark a sent or overdue invoice as paid
- Duplicate any invoice for quick re-use

## Design Decisions

- Two top-level sticky tabs: Reports and Invoices
- Overdue count badge appears in the Invoices tab when overdue invoices exist
- Reports has a filter bar with date range picker, client/project dropdowns, and billable segmented control
- Report sub-tabs: Summary, Detailed, Weekly, Team (each renders a different table layout)
- Summary table includes sparklines (7-bar mini chart) showing weekly trend per project
- Invoice cards: overdue invoices get a red left border; sorted overdue-first within each status filter
- Invoice action buttons are contextual: Draft → "Send invoice"; Sent/Overdue → "Mark as paid"

## Data Shapes

**Entities:** `ReportEntry`, `ProjectBreakdown`, `ClientBreakdown`, `MemberBreakdown`, `PeriodBreakdown`, `Invoice`, `LineItem`

## Visual Reference

See `screenshot.png` for the target UI design.

## Components Provided

- `ReportsAndInvoices` — Root component with Reports/Invoices tab switcher
- `ReportPanel` — Full reports tab with filter bar, stats, sub-tabs, and table views
- `InvoicePanel` — Invoice list with status filter, creation, and per-card actions

## Callback Props

| Callback | Triggered When |
|----------|----------------|
| `onFilterChange` | User changes any report filter |
| `onExportReport` | User clicks Export → PDF or CSV |
| `onCreateInvoice` | User clicks "New Invoice" |
| `onViewInvoice` | User clicks "View" on an invoice |
| `onSendInvoice` | User clicks "Send invoice" on a draft |
| `onMarkInvoicePaid` | User clicks "Mark as paid" |
| `onDuplicateInvoice` | User clicks "Duplicate" |
