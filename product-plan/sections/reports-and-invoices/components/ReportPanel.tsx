import { useState } from 'react'
import { Download, ChevronDown, Calendar, Filter } from 'lucide-react'
import type {
  ReportFilters,
  ReportSummary,
  ReportEntry,
  ProjectBreakdown,
  ClientBreakdown,
  MemberBreakdown,
  PeriodBreakdown,
  ReportView,
  ExportFormat,
} from '../types'

interface ReportPanelProps {
  reportFilters: ReportFilters
  reportSummary: ReportSummary
  reportEntries: ReportEntry[]
  byProject: ProjectBreakdown[]
  byClient: ClientBreakdown[]
  byMember: MemberBreakdown[]
  byPeriod: PeriodBreakdown[]
  onFilterChange?: (filters: ReportFilters) => void
  onExportReport?: (format: ExportFormat) => void
}

const REPORT_VIEWS: { id: ReportView; label: string }[] = [
  { id: 'summary', label: 'Summary' },
  { id: 'detailed', label: 'Detailed' },
  { id: 'weekly', label: 'Weekly' },
  { id: 'team', label: 'Team' },
]

export function ReportPanel({
  reportFilters,
  reportSummary,
  reportEntries,
  byProject,
  byClient,
  byMember,
  byPeriod,
  onFilterChange,
  onExportReport,
}: ReportPanelProps) {
  const [reportView, setReportView] = useState<ReportView>('summary')
  const [showExportMenu, setShowExportMenu] = useState(false)

  return (
    <div>
      {/* Filter bar */}
      <div className="bg-white dark:bg-slate-900 border-b border-slate-100 dark:border-slate-800 px-4 sm:px-6 py-3">
        <div className="flex items-center gap-2 flex-wrap">
          <button className="flex items-center gap-2 px-3 py-1.5 rounded-lg border border-slate-200 dark:border-slate-700 text-sm text-slate-600 dark:text-slate-300 hover:border-violet-300 dark:hover:border-violet-600 transition-colors">
            <Calendar className="w-3.5 h-3.5 text-slate-400" strokeWidth={1.75} />
            <span className="font-medium tabular-nums text-xs">{reportFilters.dateRange.from}</span>
            <span className="text-slate-300 dark:text-slate-600 text-xs">→</span>
            <span className="font-medium tabular-nums text-xs">{reportFilters.dateRange.to}</span>
          </button>

          <button className="flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-slate-200 dark:border-slate-700 text-xs text-slate-500 dark:text-slate-400 hover:border-violet-300 dark:hover:border-violet-600 transition-colors">
            <Filter className="w-3 h-3" strokeWidth={1.75} />
            All clients
            <ChevronDown className="w-3 h-3 opacity-50" />
          </button>

          <button className="flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-slate-200 dark:border-slate-700 text-xs text-slate-500 dark:text-slate-400 hover:border-violet-300 dark:hover:border-violet-600 transition-colors">
            All projects
            <ChevronDown className="w-3 h-3 opacity-50" />
          </button>

          {/* Billable segmented control */}
          <div className="flex items-center rounded-lg border border-slate-200 dark:border-slate-700 overflow-hidden">
            {(['all', 'billable', 'non-billable'] as const).map(opt => (
              <button
                key={opt}
                onClick={() => onFilterChange?.({ ...reportFilters, billable: opt })}
                className={`px-2.5 py-1.5 text-xs font-medium transition-colors ${
                  reportFilters.billable === opt
                    ? 'bg-violet-600 text-white'
                    : 'text-slate-500 dark:text-slate-400 hover:bg-slate-50 dark:hover:bg-slate-800'
                }`}
              >
                {opt === 'non-billable' ? 'Non-bill.' : opt === 'all' ? 'All' : 'Billable'}
              </button>
            ))}
          </div>

          {/* Export */}
          <div className="ml-auto relative">
            <button
              onClick={() => setShowExportMenu(v => !v)}
              className="flex items-center gap-1.5 px-3.5 py-1.5 rounded-lg bg-violet-600 hover:bg-violet-500 text-white text-xs font-semibold transition-colors shadow-sm shadow-violet-900/20"
            >
              <Download className="w-3.5 h-3.5" strokeWidth={2} />
              Export
              <ChevronDown className="w-3 h-3 opacity-70" />
            </button>
            {showExportMenu && (
              <div className="absolute right-0 top-full mt-1 bg-white dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl shadow-xl overflow-hidden z-20 min-w-[100px]">
                {(['pdf', 'csv'] as const).map(fmt => (
                  <button
                    key={fmt}
                    onClick={() => { onExportReport?.(fmt); setShowExportMenu(false) }}
                    className="w-full px-4 py-2.5 text-sm text-left text-slate-700 dark:text-slate-200 hover:bg-violet-50 dark:hover:bg-violet-950/40 font-semibold uppercase tracking-wide"
                  >
                    {fmt}
                  </button>
                ))}
              </div>
            )}
          </div>
        </div>
      </div>

      {/* Stats row */}
      <div className="px-4 sm:px-6 pt-5 pb-4">
        <div className="grid grid-cols-2 lg:grid-cols-4 gap-3">
          <StatCard
            label="Total Hours"
            value={fmtHours(reportSummary.totalSeconds)}
            sub={`${reportSummary.entryCount} entries`}
          />
          <StatCard
            label="Billable Hours"
            value={fmtHours(reportSummary.billableSeconds)}
            sub={fmtHours(reportSummary.nonBillableSeconds) + ' non-bill.'}
          />
          <StatCard
            label="Billable %"
            value={`${reportSummary.billablePercent}%`}
            sub="of total time"
          />
          <StatCard
            label="Est. Earnings"
            value={`$${reportSummary.estimatedEarnings.toLocaleString()}`}
            sub="for period"
            highlight
          />
        </div>
      </div>

      {/* Sub-tabs */}
      <div className="px-4 sm:px-6 border-b border-slate-200 dark:border-slate-800">
        <div className="flex gap-0">
          {REPORT_VIEWS.map(view => (
            <button
              key={view.id}
              onClick={() => setReportView(view.id)}
              className={`px-4 py-2.5 text-sm font-medium border-b-2 -mb-px transition-all ${
                reportView === view.id
                  ? 'border-violet-600 dark:border-violet-400 text-violet-700 dark:text-violet-400'
                  : 'border-transparent text-slate-500 dark:text-slate-400 hover:text-slate-700 dark:hover:text-slate-200'
              }`}
            >
              {view.label}
            </button>
          ))}
        </div>
      </div>

      {/* View content */}
      <div className="px-4 sm:px-6 py-5">
        {reportView === 'summary' && <SummaryView byProject={byProject} />}
        {reportView === 'detailed' && <DetailedView entries={reportEntries} />}
        {reportView === 'weekly' && <WeeklyView periods={byPeriod} />}
        {reportView === 'team' && <TeamView members={byMember} />}
      </div>
    </div>
  )
}

// ─── Stat Card ────────────────────────────────────────────────────────────────

function StatCard({ label, value, sub, highlight }: {
  label: string; value: string; sub: string; highlight?: boolean
}) {
  return (
    <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-100 dark:border-slate-800 p-4">
      <p className="text-xs font-medium text-slate-400 dark:text-slate-500 mb-1">{label}</p>
      <p
        className={`text-2xl font-bold tabular-nums leading-none ${highlight ? 'text-violet-700 dark:text-violet-400' : 'text-slate-900 dark:text-white'}`}
        style={{ fontFamily: "'Space Grotesk', sans-serif" }}
      >
        {value}
      </p>
      <p className="text-xs text-slate-400 dark:text-slate-500 mt-1">{sub}</p>
    </div>
  )
}

// ─── Sparkline ────────────────────────────────────────────────────────────────

function Sparkline({ values, maxValue }: { values: number[]; maxValue: number }) {
  return (
    <div className="flex items-end gap-[2px] h-5 w-14">
      {values.map((v, i) => (
        <div
          key={i}
          className={`flex-1 rounded-[1px] ${v > 0 ? 'bg-violet-500/70 dark:bg-violet-400/60' : 'bg-slate-150 dark:bg-slate-700'}`}
          style={{
            height: v > 0 ? `${Math.max((v / maxValue) * 100, 15)}%` : '3px',
          }}
        />
      ))}
    </div>
  )
}

// ─── Summary View ─────────────────────────────────────────────────────────────

function SummaryView({ byProject }: { byProject: ProjectBreakdown[] }) {
  const sparkMax = Math.max(...byProject.flatMap(p => p.weeklySeconds), 1)
  const totalHours = byProject.reduce((s, p) => s + p.totalSeconds, 0)
  const totalAmount = byProject.reduce((s, p) => s + p.amount, 0)

  return (
    <div className="rounded-xl border border-slate-200 dark:border-slate-800 overflow-hidden bg-white dark:bg-slate-900">
      <div className="overflow-x-auto">
        <table className="w-full text-sm min-w-[500px]">
          <thead>
            <tr className="border-b border-slate-100 dark:border-slate-800 bg-slate-50 dark:bg-slate-950/60">
              <th className="text-left px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider">
                Project / Client
              </th>
              <th className="text-left px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider hidden md:table-cell">
                Trend
              </th>
              <th className="text-right px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider">
                Hours
              </th>
              <th className="text-right px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider hidden sm:table-cell">
                Billable %
              </th>
              <th className="text-right px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider">
                Amount
              </th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-50 dark:divide-slate-800/60">
            {byProject.map(project => {
              const billPct = project.totalSeconds > 0
                ? Math.round((project.billableSeconds / project.totalSeconds) * 100)
                : 0
              return (
                <tr key={project.projectId} className="hover:bg-slate-50 dark:hover:bg-slate-800/30 transition-colors">
                  <td className="px-4 py-3.5">
                    <p className="font-medium text-slate-900 dark:text-white text-sm">{project.projectName}</p>
                    <p className="text-xs text-slate-400 dark:text-slate-500 mt-0.5">
                      {project.clientName} · {project.entryCount} entries
                    </p>
                  </td>
                  <td className="px-4 py-3.5 hidden md:table-cell">
                    <Sparkline values={project.weeklySeconds} maxValue={sparkMax} />
                  </td>
                  <td className="px-4 py-3.5 text-right">
                    <span
                      className="font-semibold text-slate-900 dark:text-white tabular-nums"
                      style={{ fontFamily: "'JetBrains Mono', monospace" }}
                    >
                      {fmtHours(project.totalSeconds)}
                    </span>
                  </td>
                  <td className="px-4 py-3.5 text-right hidden sm:table-cell">
                    <div className="flex items-center justify-end gap-2">
                      <div className="w-14 h-1.5 bg-slate-100 dark:bg-slate-800 rounded-full overflow-hidden">
                        <div className="h-full bg-violet-500 rounded-full" style={{ width: `${billPct}%` }} />
                      </div>
                      <span className="text-xs font-medium text-slate-600 dark:text-slate-400 tabular-nums w-7 text-right">
                        {billPct}%
                      </span>
                    </div>
                  </td>
                  <td className="px-4 py-3.5 text-right">
                    <span
                      className="font-semibold text-violet-700 dark:text-violet-400 tabular-nums"
                      style={{ fontFamily: "'JetBrains Mono', monospace" }}
                    >
                      ${project.amount.toLocaleString()}
                    </span>
                  </td>
                </tr>
              )
            })}
          </tbody>
          <tfoot>
            <tr className="border-t-2 border-slate-200 dark:border-slate-700 bg-slate-50 dark:bg-slate-950/60">
              <td className="px-4 py-3 text-sm font-semibold text-slate-700 dark:text-slate-300">Total</td>
              <td className="hidden md:table-cell" />
              <td className="px-4 py-3 text-right font-bold tabular-nums text-slate-900 dark:text-white"
                style={{ fontFamily: "'JetBrains Mono', monospace" }}>
                {fmtHours(totalHours)}
              </td>
              <td className="hidden sm:table-cell" />
              <td className="px-4 py-3 text-right font-bold tabular-nums text-violet-700 dark:text-violet-400"
                style={{ fontFamily: "'JetBrains Mono', monospace" }}>
                ${totalAmount.toLocaleString()}
              </td>
            </tr>
          </tfoot>
        </table>
      </div>
    </div>
  )
}

// ─── Detailed View ────────────────────────────────────────────────────────────

function DetailedView({ entries }: { entries: ReportEntry[] }) {
  return (
    <div className="rounded-xl border border-slate-200 dark:border-slate-800 overflow-hidden bg-white dark:bg-slate-900">
      <div className="overflow-x-auto">
        <table className="w-full text-sm min-w-[700px]">
          <thead>
            <tr className="border-b border-slate-100 dark:border-slate-800 bg-slate-50 dark:bg-slate-950/60">
              {['Date', 'Project', 'Description', 'Member', 'Duration', 'Bill.', 'Rate', 'Amount'].map(col => (
                <th
                  key={col}
                  className={`px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider ${
                    ['Duration', 'Rate', 'Amount'].includes(col) ? 'text-right' : col === 'Bill.' ? 'text-center' : 'text-left'
                  }`}
                >
                  {col}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-50 dark:divide-slate-800/60">
            {entries.map(entry => (
              <tr key={entry.id} className="hover:bg-slate-50 dark:hover:bg-slate-800/30 transition-colors">
                <td className="px-4 py-3 text-xs tabular-nums text-slate-400 dark:text-slate-500 whitespace-nowrap">
                  {entry.date}
                </td>
                <td className="px-4 py-3">
                  <p className="text-xs font-medium text-slate-800 dark:text-slate-200 whitespace-nowrap">{entry.projectName}</p>
                  <p className="text-xs text-slate-400 dark:text-slate-500">{entry.clientName}</p>
                </td>
                <td className="px-4 py-3 max-w-[220px]">
                  <p className="text-xs text-slate-600 dark:text-slate-400 line-clamp-1">{entry.description}</p>
                </td>
                <td className="px-4 py-3">
                  <span className="text-xs text-slate-500 dark:text-slate-400">{entry.memberName.split(' ')[0]}</span>
                </td>
                <td className="px-4 py-3 text-right">
                  <span
                    className="text-xs font-medium text-slate-700 dark:text-slate-300 tabular-nums"
                    style={{ fontFamily: "'JetBrains Mono', monospace" }}
                  >
                    {fmtDuration(entry.durationSeconds)}
                  </span>
                </td>
                <td className="px-4 py-3 text-center">
                  <span className={`inline-block w-2 h-2 rounded-full ${entry.billable ? 'bg-violet-500' : 'bg-slate-300 dark:bg-slate-600'}`} />
                </td>
                <td className="px-4 py-3 text-right">
                  <span className="text-xs tabular-nums text-slate-400 dark:text-slate-500">
                    {entry.hourlyRate > 0 ? `$${entry.hourlyRate}/h` : '—'}
                  </span>
                </td>
                <td className="px-4 py-3 text-right">
                  <span
                    className={`text-xs font-semibold tabular-nums ${entry.billable ? 'text-violet-700 dark:text-violet-400' : 'text-slate-300 dark:text-slate-600'}`}
                    style={{ fontFamily: "'JetBrains Mono', monospace" }}
                  >
                    {entry.billable ? `$${entry.amount.toFixed(2)}` : '—'}
                  </span>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}

// ─── Weekly View ──────────────────────────────────────────────────────────────

function WeeklyView({ periods }: { periods: PeriodBreakdown[] }) {
  const maxSeconds = Math.max(...periods.map(p => p.totalSeconds), 1)

  return (
    <div className="rounded-xl border border-slate-200 dark:border-slate-800 overflow-hidden bg-white dark:bg-slate-900">
      <table className="w-full text-sm">
        <thead>
          <tr className="border-b border-slate-100 dark:border-slate-800 bg-slate-50 dark:bg-slate-950/60">
            <th className="text-left px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider">Date</th>
            <th className="text-left px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider hidden sm:table-cell">Billable split</th>
            <th className="text-right px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider">Total</th>
            <th className="text-right px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider">Billable</th>
            <th className="text-right px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider hidden sm:table-cell">Non-bill.</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-slate-50 dark:divide-slate-800/60">
          {periods.map(period => {
            const nonBillable = period.totalSeconds - period.billableSeconds
            const isEmpty = period.totalSeconds === 0
            const billPct = isEmpty ? 0 : (period.billableSeconds / period.totalSeconds) * 100
            return (
              <tr key={period.date} className={`hover:bg-slate-50 dark:hover:bg-slate-800/30 transition-colors ${isEmpty ? 'opacity-40' : ''}`}>
                <td className="px-4 py-3.5">
                  <p className="font-medium text-slate-800 dark:text-slate-200 text-sm">{period.label}</p>
                  <p className="text-xs text-slate-400 dark:text-slate-500 tabular-nums">{period.date}</p>
                </td>
                <td className="px-4 py-3.5 hidden sm:table-cell">
                  {!isEmpty ? (
                    <div className="flex h-2 w-32 rounded-full overflow-hidden bg-slate-100 dark:bg-slate-800">
                      <div className="bg-violet-500 transition-all" style={{ width: `${billPct}%` }} />
                    </div>
                  ) : (
                    <div className="h-2 w-32 rounded-full bg-slate-100 dark:bg-slate-800" />
                  )}
                </td>
                <td className="px-4 py-3.5 text-right">
                  <span
                    className="font-semibold tabular-nums text-slate-900 dark:text-white"
                    style={{ fontFamily: "'JetBrains Mono', monospace" }}
                  >
                    {isEmpty ? '—' : fmtHours(period.totalSeconds)}
                  </span>
                </td>
                <td className="px-4 py-3.5 text-right">
                  <span
                    className="font-medium tabular-nums text-violet-600 dark:text-violet-400"
                    style={{ fontFamily: "'JetBrains Mono', monospace" }}
                  >
                    {period.billableSeconds > 0 ? fmtHours(period.billableSeconds) : '—'}
                  </span>
                </td>
                <td className="px-4 py-3.5 text-right hidden sm:table-cell">
                  <span
                    className="tabular-nums text-slate-400 dark:text-slate-500"
                    style={{ fontFamily: "'JetBrains Mono', monospace" }}
                  >
                    {nonBillable > 0 ? fmtHours(nonBillable) : '—'}
                  </span>
                </td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}

// ─── Team View ────────────────────────────────────────────────────────────────

function TeamView({ members }: { members: MemberBreakdown[] }) {
  return (
    <div className="rounded-xl border border-slate-200 dark:border-slate-800 overflow-hidden bg-white dark:bg-slate-900">
      <table className="w-full text-sm">
        <thead>
          <tr className="border-b border-slate-100 dark:border-slate-800 bg-slate-50 dark:bg-slate-950/60">
            <th className="text-left px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider">Member</th>
            <th className="text-right px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider">Hours</th>
            <th className="text-right px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider hidden sm:table-cell">Billable %</th>
            <th className="text-right px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider">Amount</th>
            <th className="text-right px-4 py-3 text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider hidden md:table-cell">Projects</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-slate-50 dark:divide-slate-800/60">
          {members.map(member => (
            <tr key={member.memberId} className="hover:bg-slate-50 dark:hover:bg-slate-800/30 transition-colors">
              <td className="px-4 py-3.5">
                <div className="flex items-center gap-3">
                  <div className="w-8 h-8 rounded-full bg-violet-100 dark:bg-violet-900/30 flex items-center justify-center shrink-0">
                    <span className="text-xs font-bold text-violet-700 dark:text-violet-300">{member.avatarInitials}</span>
                  </div>
                  <span className="font-medium text-slate-800 dark:text-slate-200">{member.memberName}</span>
                </div>
              </td>
              <td className="px-4 py-3.5 text-right">
                <span
                  className="font-semibold tabular-nums text-slate-900 dark:text-white"
                  style={{ fontFamily: "'JetBrains Mono', monospace" }}
                >
                  {fmtHours(member.totalSeconds)}
                </span>
              </td>
              <td className="px-4 py-3.5 hidden sm:table-cell">
                <div className="flex items-center justify-end gap-2">
                  <div className="w-14 h-1.5 bg-slate-100 dark:bg-slate-800 rounded-full overflow-hidden">
                    <div className="h-full bg-violet-500 rounded-full" style={{ width: `${member.billablePercent}%` }} />
                  </div>
                  <span className="text-xs font-medium tabular-nums text-slate-600 dark:text-slate-400 w-7 text-right">
                    {member.billablePercent}%
                  </span>
                </div>
              </td>
              <td className="px-4 py-3.5 text-right">
                <span
                  className="font-semibold tabular-nums text-violet-700 dark:text-violet-400"
                  style={{ fontFamily: "'JetBrains Mono', monospace" }}
                >
                  ${member.amount.toLocaleString()}
                </span>
              </td>
              <td className="px-4 py-3.5 text-right hidden md:table-cell">
                <span className="text-sm text-slate-400 dark:text-slate-500">{member.projectCount}</span>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

// ─── Helpers ─────────────────────────────────────────────────────────────────

function fmtHours(s: number): string {
  const h = s / 3600
  return h % 1 === 0 ? `${h}h` : `${h.toFixed(1)}h`
}

function fmtDuration(s: number): string {
  const h = Math.floor(s / 3600)
  const m = Math.floor((s % 3600) / 60)
  if (h > 0) return `${h}h ${m}m`
  return `${m}m`
}
