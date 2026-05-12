import { useState } from 'react'
import type { ReportsAndInvoicesProps } from '../types'
import { ReportPanel } from './ReportPanel'
import { InvoicePanel } from './InvoicePanel'

type MainTab = 'reports' | 'invoices'

export function ReportsAndInvoices(props: ReportsAndInvoicesProps) {
  const [activeTab, setActiveTab] = useState<MainTab>('reports')

  const overdueCount = props.invoices.filter(i => i.status === 'overdue').length

  return (
    <div className="min-h-full bg-slate-50 dark:bg-slate-950">
      {/* Top-level tabs — sticky */}
      <div className="sticky top-0 z-20 bg-white dark:bg-slate-900 border-b border-slate-200 dark:border-slate-800 px-4 sm:px-6">
        <div className="flex">
          <TabButton active={activeTab === 'reports'} onClick={() => setActiveTab('reports')}>
            Reports
          </TabButton>
          <TabButton active={activeTab === 'invoices'} onClick={() => setActiveTab('invoices')}>
            <span className="flex items-center gap-1.5">
              Invoices
              {overdueCount > 0 && (
                <span className="px-1.5 py-0.5 rounded-full text-[11px] bg-red-100 text-red-700 dark:bg-red-950/40 dark:text-red-400 font-semibold">
                  {overdueCount} overdue
                </span>
              )}
            </span>
          </TabButton>
        </div>
      </div>

      {/* Tab content */}
      {activeTab === 'reports' ? (
        <ReportPanel
          reportFilters={props.reportFilters}
          reportSummary={props.reportSummary}
          reportEntries={props.reportEntries}
          byProject={props.byProject}
          byClient={props.byClient}
          byMember={props.byMember}
          byPeriod={props.byPeriod}
          onFilterChange={props.onFilterChange}
          onExportReport={props.onExportReport}
        />
      ) : (
        <InvoicePanel
          invoices={props.invoices}
          onCreateInvoice={() => props.onCreateInvoice?.()}
          onViewInvoice={props.onViewInvoice}
          onSendInvoice={props.onSendInvoice}
          onMarkInvoicePaid={props.onMarkInvoicePaid}
          onDuplicateInvoice={props.onDuplicateInvoice}
        />
      )}
    </div>
  )
}

function TabButton({ children, active, onClick }: {
  children: React.ReactNode
  active: boolean
  onClick: () => void
}) {
  return (
    <button
      onClick={onClick}
      className={`flex items-center px-5 py-4 text-sm font-semibold border-b-2 -mb-px transition-all ${
        active
          ? 'border-violet-600 text-violet-700 dark:border-violet-400 dark:text-violet-400'
          : 'border-transparent text-slate-500 dark:text-slate-400 hover:text-slate-800 dark:hover:text-slate-200'
      }`}
    >
      {children}
    </button>
  )
}
