export type BillableFilter = 'all' | 'billable' | 'non-billable'
export type ReportView = 'summary' | 'detailed' | 'weekly' | 'team'
export type InvoiceStatus = 'draft' | 'sent' | 'paid' | 'overdue'
export type InvoiceStatusFilter = 'all' | InvoiceStatus
export type ExportFormat = 'pdf' | 'csv'

export interface DateRange {
  from: string // YYYY-MM-DD
  to: string   // YYYY-MM-DD
}

export interface ReportFilters {
  dateRange: DateRange
  clientIds: string[]
  projectIds: string[]
  billable: BillableFilter
}

export interface ReportSummary {
  totalSeconds: number
  billableSeconds: number
  nonBillableSeconds: number
  estimatedEarnings: number
  billablePercent: number
  entryCount: number
}

export interface ReportEntry {
  id: string
  date: string // YYYY-MM-DD
  projectId: string
  projectName: string
  clientName: string
  memberName: string
  description: string
  durationSeconds: number
  billable: boolean
  hourlyRate: number
  amount: number
}

export interface ProjectBreakdown {
  projectId: string
  projectName: string
  clientName: string
  totalSeconds: number
  billableSeconds: number
  nonBillableSeconds: number
  amount: number
  entryCount: number
  weeklySeconds: number[] // 7 values, one per day of the current week
}

export interface ClientBreakdown {
  clientId: string
  clientName: string
  totalSeconds: number
  billableSeconds: number
  amount: number
  projectCount: number
  entryCount: number
}

export interface MemberBreakdown {
  memberId: string
  memberName: string
  avatarInitials: string
  totalSeconds: number
  billableSeconds: number
  billablePercent: number
  amount: number
  projectCount: number
}

export interface PeriodBreakdown {
  date: string  // YYYY-MM-DD
  label: string // human-readable, e.g. "May 1"
  totalSeconds: number
  billableSeconds: number
}

export interface LineItem {
  id: string
  description: string
  projectName: string
  hours: number
  rate: number
  amount: number
}

export interface Invoice {
  id: string
  invoiceNumber: string
  clientId: string
  clientName: string
  status: InvoiceStatus
  issueDate: string   // YYYY-MM-DD
  dueDate: string     // YYYY-MM-DD
  paidDate: string | null
  lineItems: LineItem[]
  subtotal: number
  taxPercent: number
  taxAmount: number
  total: number
  notes: string
}

export interface ReportsAndInvoicesProps {
  reportFilters: ReportFilters
  reportSummary: ReportSummary
  reportEntries: ReportEntry[]
  byProject: ProjectBreakdown[]
  byClient: ClientBreakdown[]
  byMember: MemberBreakdown[]
  byPeriod: PeriodBreakdown[]
  invoices: Invoice[]

  /** Update the active report filters (date range, client/project selection, billable toggle) */
  onFilterChange?: (filters: ReportFilters) => void
  /** Export the current report in the specified format */
  onExportReport?: (format: ExportFormat) => void
  /** Create a new invoice, optionally pre-scoped to a client and date range */
  onCreateInvoice?: (clientId?: string, dateRange?: DateRange) => void
  /** Update an existing invoice (line items, tax, notes, status) */
  onUpdateInvoice?: (invoiceId: string, changes: Partial<Invoice>) => void
  /** Send a draft invoice */
  onSendInvoice?: (invoiceId: string) => void
  /** Mark a sent or overdue invoice as paid */
  onMarkInvoicePaid?: (invoiceId: string) => void
  /** Duplicate an invoice as a new draft */
  onDuplicateInvoice?: (invoiceId: string) => void
  /** Open the detail/edit view for an invoice */
  onViewInvoice?: (invoiceId: string) => void
}
