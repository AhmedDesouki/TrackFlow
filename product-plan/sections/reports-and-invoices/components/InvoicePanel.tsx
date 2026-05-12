import { useState } from 'react'
import { Plus, ExternalLink, Copy, CheckCircle, Send, AlertTriangle } from 'lucide-react'
import type { Invoice, InvoiceStatusFilter } from '../types'

interface InvoicePanelProps {
  invoices: Invoice[]
  onCreateInvoice?: () => void
  onViewInvoice?: (id: string) => void
  onSendInvoice?: (id: string) => void
  onMarkInvoicePaid?: (id: string) => void
  onDuplicateInvoice?: (id: string) => void
}

const STATUS_TABS: { id: InvoiceStatusFilter; label: string }[] = [
  { id: 'all', label: 'All' },
  { id: 'draft', label: 'Draft' },
  { id: 'sent', label: 'Sent' },
  { id: 'paid', label: 'Paid' },
  { id: 'overdue', label: 'Overdue' },
]

const STATUS_STYLES: Record<Invoice['status'], { badge: string; dot: string }> = {
  draft:   { badge: 'bg-slate-100 text-slate-600 dark:bg-slate-800 dark:text-slate-400',           dot: 'bg-slate-400' },
  sent:    { badge: 'bg-blue-50 text-blue-700 dark:bg-blue-950/40 dark:text-blue-400',             dot: 'bg-blue-500' },
  paid:    { badge: 'bg-emerald-50 text-emerald-700 dark:bg-emerald-950/40 dark:text-emerald-400', dot: 'bg-emerald-500' },
  overdue: { badge: 'bg-red-50 text-red-700 dark:bg-red-950/40 dark:text-red-400',                dot: 'bg-red-500' },
}

export function InvoicePanel({
  invoices,
  onCreateInvoice,
  onViewInvoice,
  onSendInvoice,
  onMarkInvoicePaid,
  onDuplicateInvoice,
}: InvoicePanelProps) {
  const [statusFilter, setStatusFilter] = useState<InvoiceStatusFilter>('all')

  const counts = STATUS_TABS.reduce((acc, tab) => {
    acc[tab.id] = tab.id === 'all'
      ? invoices.length
      : invoices.filter(i => i.status === tab.id).length
    return acc
  }, {} as Record<InvoiceStatusFilter, number>)

  const filtered = statusFilter === 'all'
    ? invoices
    : invoices.filter(i => i.status === statusFilter)

  // Sort: overdue first, then by issue date desc
  const sorted = [...filtered].sort((a, b) => {
    if (a.status === 'overdue' && b.status !== 'overdue') return -1
    if (b.status === 'overdue' && a.status !== 'overdue') return 1
    return b.issueDate.localeCompare(a.issueDate)
  })

  return (
    <div>
      {/* Header bar */}
      <div className="bg-white dark:bg-slate-900 border-b border-slate-100 dark:border-slate-800 px-4 sm:px-6 py-3 flex items-center justify-between gap-4 flex-wrap">
        {/* Status tabs */}
        <div className="flex items-center gap-1 flex-wrap">
          {STATUS_TABS.map(tab => {
            const count = counts[tab.id]
            const isOverdue = tab.id === 'overdue'
            return (
              <button
                key={tab.id}
                onClick={() => setStatusFilter(tab.id)}
                className={`flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-sm font-medium transition-colors ${
                  statusFilter === tab.id
                    ? 'bg-violet-50 dark:bg-violet-950/40 text-violet-700 dark:text-violet-400'
                    : 'text-slate-500 dark:text-slate-400 hover:text-slate-700 dark:hover:text-slate-200 hover:bg-slate-50 dark:hover:bg-slate-800'
                }`}
              >
                {tab.label}
                {count > 0 && (
                  <span className={`text-[11px] px-1.5 py-0.5 rounded-full font-semibold ${
                    statusFilter === tab.id
                      ? 'bg-violet-100 text-violet-700 dark:bg-violet-900/50 dark:text-violet-300'
                      : isOverdue && count > 0
                      ? 'bg-red-100 text-red-600 dark:bg-red-950/40 dark:text-red-400'
                      : 'bg-slate-100 text-slate-500 dark:bg-slate-800 dark:text-slate-400'
                  }`}>
                    {count}
                  </span>
                )}
              </button>
            )
          })}
        </div>

        <button
          onClick={onCreateInvoice}
          className="flex items-center gap-1.5 px-4 py-2 bg-violet-600 hover:bg-violet-500 text-white text-sm font-semibold rounded-xl transition-colors shadow-sm shadow-violet-900/20 shrink-0"
        >
          <Plus className="w-4 h-4" strokeWidth={2.5} />
          New Invoice
        </button>
      </div>

      {/* Invoice list */}
      <div className="px-4 sm:px-6 py-5 space-y-3">
        {sorted.length === 0 ? (
          <div className="flex flex-col items-center justify-center py-20 text-center">
            <p className="text-slate-400 dark:text-slate-500 text-sm">
              No {statusFilter !== 'all' ? statusFilter : ''} invoices found.
            </p>
          </div>
        ) : (
          sorted.map(invoice => {
            const s = STATUS_STYLES[invoice.status]
            const isOverdue = invoice.status === 'overdue'
            const isDraft = invoice.status === 'draft'
            const canPay = invoice.status === 'sent' || invoice.status === 'overdue'

            return (
              <div
                key={invoice.id}
                className={`bg-white dark:bg-slate-900 rounded-xl border overflow-hidden hover:shadow-sm transition-all ${
                  isOverdue
                    ? 'border-l-4 border-l-red-500 border-t-slate-100 border-r-slate-100 border-b-slate-100 dark:border-t-slate-800 dark:border-r-slate-800 dark:border-b-slate-800'
                    : 'border-slate-100 dark:border-slate-800 hover:border-slate-200 dark:hover:border-slate-700'
                }`}
              >
                <div className="p-4 sm:p-5">
                  <div className="flex items-start gap-4">
                    {/* Left: invoice info */}
                    <div className="flex-1 min-w-0">
                      <div className="flex items-center gap-2.5 mb-1 flex-wrap">
                        <p
                          className="font-semibold text-slate-900 dark:text-white"
                          style={{ fontFamily: "'Space Grotesk', sans-serif" }}
                        >
                          {invoice.invoiceNumber}
                        </p>
                        <span className={`flex items-center gap-1 text-xs font-semibold px-2 py-0.5 rounded-full ${s.badge}`}>
                          <span className={`w-1.5 h-1.5 rounded-full ${s.dot}`} />
                          {invoice.status.charAt(0).toUpperCase() + invoice.status.slice(1)}
                        </span>
                        {isOverdue && (
                          <span className="flex items-center gap-1 text-xs text-red-600 dark:text-red-400 font-medium">
                            <AlertTriangle className="w-3 h-3" strokeWidth={2} />
                            Overdue since {invoice.dueDate}
                          </span>
                        )}
                      </div>

                      <p className="text-sm font-medium text-slate-600 dark:text-slate-400">{invoice.clientName}</p>

                      <div className="flex items-center gap-3 mt-2 flex-wrap">
                        <span className="text-xs text-slate-400 dark:text-slate-500">
                          Issued {invoice.issueDate}
                        </span>
                        {invoice.paidDate ? (
                          <span className="text-xs text-emerald-600 dark:text-emerald-400 font-medium">
                            Paid {invoice.paidDate}
                          </span>
                        ) : (
                          <span className={`text-xs font-medium ${isOverdue ? 'text-red-500 dark:text-red-400' : 'text-slate-400 dark:text-slate-500'}`}>
                            Due {invoice.dueDate}
                          </span>
                        )}
                        <span className="text-xs text-slate-300 dark:text-slate-600">·</span>
                        <span className="text-xs text-slate-400 dark:text-slate-500">
                          {invoice.lineItems.length} line item{invoice.lineItems.length !== 1 ? 's' : ''}
                        </span>
                      </div>
                    </div>

                    {/* Right: amount */}
                    <div className="shrink-0 text-right">
                      <p
                        className="text-xl font-bold tabular-nums text-slate-900 dark:text-white"
                        style={{ fontFamily: "'JetBrains Mono', monospace" }}
                      >
                        ${invoice.total.toLocaleString()}
                      </p>
                      {invoice.taxPercent > 0 && (
                        <p className="text-xs text-slate-400 dark:text-slate-500 mt-0.5">
                          incl. {invoice.taxPercent}% tax
                        </p>
                      )}
                      <p className="text-xs text-slate-400 dark:text-slate-500 mt-0.5">
                        subtotal ${invoice.subtotal.toLocaleString()}
                      </p>
                    </div>
                  </div>

                  {/* Action row */}
                  <div className="flex items-center gap-4 mt-4 pt-3.5 border-t border-slate-50 dark:border-slate-800">
                    <button
                      onClick={() => onViewInvoice?.(invoice.id)}
                      className="flex items-center gap-1 text-xs font-medium text-slate-500 dark:text-slate-400 hover:text-violet-700 dark:hover:text-violet-400 transition-colors"
                    >
                      <ExternalLink className="w-3 h-3" strokeWidth={1.75} />
                      View
                    </button>

                    {isDraft && (
                      <button
                        onClick={() => onSendInvoice?.(invoice.id)}
                        className="flex items-center gap-1 text-xs font-medium text-blue-600 dark:text-blue-400 hover:text-blue-700 dark:hover:text-blue-300 transition-colors"
                      >
                        <Send className="w-3 h-3" strokeWidth={1.75} />
                        Send invoice
                      </button>
                    )}

                    {canPay && (
                      <button
                        onClick={() => onMarkInvoicePaid?.(invoice.id)}
                        className="flex items-center gap-1 text-xs font-medium text-emerald-600 dark:text-emerald-400 hover:text-emerald-700 dark:hover:text-emerald-300 transition-colors"
                      >
                        <CheckCircle className="w-3 h-3" strokeWidth={1.75} />
                        Mark as paid
                      </button>
                    )}

                    <button
                      onClick={() => onDuplicateInvoice?.(invoice.id)}
                      className="flex items-center gap-1 text-xs font-medium text-slate-400 dark:text-slate-500 hover:text-slate-600 dark:hover:text-slate-300 transition-colors ml-auto"
                    >
                      <Copy className="w-3 h-3" strokeWidth={1.75} />
                      Duplicate
                    </button>
                  </div>
                </div>
              </div>
            )
          })
        )}
      </div>
    </div>
  )
}
