# Test Specs: Reports & Invoices

These test specs are **framework-agnostic**. Adapt them to your testing setup (Jest, Vitest, Playwright, Cypress, React Testing Library, etc.).

## Overview

Reports & Invoices has two top-level tabs. Reports includes filters, stats, and four sub-views. Invoices includes status filtering, invoice creation, and per-invoice actions. Key flows: switching tabs, filtering reports, exporting, creating invoices, and managing invoice status.

---

## User Flow Tests

### Flow 1: Switch Between Reports and Invoices

**Scenario:** User switches between the two top-level tabs.

**Setup:**
- Default view is "Reports"

**Steps:**
1. User sees "Reports" tab active by default
2. User clicks "Invoices" tab
3. Invoice list becomes visible
4. User clicks "Reports" tab
5. Report panel is shown again

**Expected Results:**
- [ ] "Reports" and "Invoices" tabs are visible
- [ ] Default active tab is "Reports"
- [ ] Switching to "Invoices" shows the invoice list
- [ ] Overdue count badge appears in "Invoices" tab when `invoices` has overdue entries

---

### Flow 2: Filter Report by Billable Status

**Scenario:** User filters to show only billable entries.

**Steps:**
1. User sees the segmented control: All / Billable / Non-bill.
2. User clicks "Billable"
3. `onFilterChange` fires with `{ ...currentFilters, billable: "billable" }`

**Expected Results:**
- [ ] Segmented control is visible with 3 options
- [ ] Selected option is highlighted (violet background)
- [ ] Clicking "Billable" calls `onFilterChange` with correct filter

---

### Flow 3: Export Report as CSV

**Scenario:** User exports the report as a CSV file.

**Steps:**
1. User sees "Export" button in the filter bar
2. User clicks "Export"
3. Dropdown appears with "PDF" and "CSV" options
4. User clicks "CSV"
5. `onExportReport` fires with `"csv"`

**Expected Results:**
- [ ] "Export" button is visible in the filter bar
- [ ] Clicking opens a dropdown with format options
- [ ] Clicking "CSV" calls `onExportReport` with `"csv"`
- [ ] Clicking "PDF" calls `onExportReport` with `"pdf"`
- [ ] Dropdown closes after selection

---

### Flow 4: Switch Report Sub-Views

**Scenario:** User switches through the four report sub-tabs.

**Steps:**
1. Default sub-view is "Summary"
2. User clicks "Detailed" tab
3. Detailed entry table appears
4. User clicks "Weekly" tab
5. Period breakdown table appears
6. User clicks "Team" tab
7. Member breakdown table appears

**Expected Results:**
- [ ] Four sub-tabs visible: Summary, Detailed, Weekly, Team
- [ ] Each tab renders a different table layout
- [ ] Summary shows project rows with sparklines
- [ ] Detailed shows individual time entries
- [ ] Weekly shows periods with billable split bars
- [ ] Team shows members with hours and billable %

---

### Flow 5: Create a New Invoice

**Scenario:** User creates a new invoice from the Invoices tab.

**Setup:**
- User is on the "Invoices" tab

**Steps:**
1. User sees "New Invoice" button in the invoice panel header
2. User clicks "New Invoice"
3. `onCreateInvoice` fires

**Expected Results:**
- [ ] "New Invoice" button is visible
- [ ] Clicking it calls `onCreateInvoice`

---

### Flow 6: Send a Draft Invoice

**Scenario:** User sends a draft invoice to a client.

**Setup:**
- At least one invoice with `status: "draft"`

**Steps:**
1. User sees a draft invoice card
2. "Send invoice" action is visible on the card
3. User clicks "Send invoice"
4. `onSendInvoice` fires with the invoice id

**Expected Results:**
- [ ] Draft invoices show "Send invoice" action
- [ ] Clicking calls `onSendInvoice` with correct id

---

### Flow 7: Mark Invoice as Paid

**Scenario:** User marks a sent invoice as paid.

**Setup:**
- At least one invoice with `status: "sent"` or `"overdue"`

**Steps:**
1. User sees a sent/overdue invoice card
2. "Mark as paid" action is visible
3. User clicks "Mark as paid"
4. `onMarkInvoicePaid` fires with the invoice id

**Expected Results:**
- [ ] Sent and overdue invoices show "Mark as paid"
- [ ] Clicking calls `onMarkInvoicePaid` with correct id
- [ ] Draft invoices do NOT show "Mark as paid"
- [ ] Paid invoices do NOT show "Mark as paid"

---

## Empty State Tests

### No Invoices

**Setup:**
- `invoices: []`

**Expected Results:**
- [ ] Invoice list shows "No invoices found." message
- [ ] "New Invoice" button is still visible

### All Invoices Filtered Out

**Setup:**
- User filters by status "overdue" but no overdue invoices exist

**Expected Results:**
- [ ] Empty state message shown for that status
- [ ] "New Invoice" button remains accessible

---

## Component Interaction Tests

### InvoicePanel

- [ ] Overdue invoices are sorted first in the list
- [ ] Overdue invoices have a red left border
- [ ] Status filter tabs update the displayed invoice list
- [ ] Count badge on each tab reflects number of invoices in that status
- [ ] "Overdue" tab badge is red regardless of selection state

### ReportPanel — Summary View

- [ ] Total row in the table shows sum of all hours and amounts
- [ ] Sparkline bars render proportional to weekly seconds
- [ ] Billable % mini-bar reflects `billableSeconds / totalSeconds`

### ReportPanel — Detailed View

- [ ] Billable entries show `$amount` in violet
- [ ] Non-billable entries show "—" in muted color
- [ ] Member name truncated to first name only

---

## Edge Cases

- [ ] Invoice with 0 tax percent hides the "incl. X% tax" line
- [ ] Invoice list with 1 item shows "1 line item" (singular)
- [ ] Invoice list with 3 items shows "3 line items" (plural)
- [ ] Summary table total row correctly sums amounts across all projects
- [ ] Weekly view: empty periods render as "—" with opacity-40 row
- [ ] Overdue invoice due date shows "Overdue since [date]" warning

---

## Accessibility Checks

- [ ] Tab buttons are keyboard navigable
- [ ] Export dropdown can be opened and dismissed with keyboard
- [ ] Invoice action buttons have accessible labels
- [ ] Table headers are properly scoped

---

## Sample Test Data

```typescript
const mockInvoice = {
  id: "inv-1",
  invoiceNumber: "INV-2026-001",
  clientId: "client-1",
  clientName: "Apex Studios",
  status: "overdue",
  issueDate: "2026-03-01",
  dueDate: "2026-03-31",
  paidDate: null,
  subtotal: 4800,
  taxPercent: 10,
  total: 5280,
  lineItems: [
    { id: "li-1", description: "Brand Refresh — Design", hours: 40, rate: 120, amount: 4800 }
  ]
}

const mockProjectBreakdown = {
  projectId: "proj-1",
  projectName: "Brand Refresh",
  clientName: "Apex Studios",
  totalSeconds: 144000,
  billableSeconds: 115200,
  entryCount: 18,
  amount: 3840,
  weeklySeconds: [18000, 21600, 14400, 25200, 18000, 0, 0]
}
```
