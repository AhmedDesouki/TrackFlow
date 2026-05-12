import type { InsightsSummary } from '../types'

function fmt(seconds: number): string {
  const h = Math.floor(seconds / 3600)
  const m = Math.floor((seconds % 3600) / 60)
  if (h > 0 && m > 0) return `${h}h ${m.toString().padStart(2, '0')}m`
  if (h > 0) return `${h}h`
  return `${m}m`
}

interface InsightsSidebarProps {
  summary: InsightsSummary
}

export function InsightsSidebar({ summary }: InsightsSidebarProps) {
  const pct = Math.round(summary.billableRatio * 100)

  return (
    <div className="bg-white dark:bg-slate-900 rounded-2xl border border-slate-200 dark:border-slate-800 p-5 sticky top-6">
      {/* Header */}
      <div className="flex items-center justify-between mb-5">
        <p className="text-[11px] font-bold uppercase tracking-widest text-slate-400 dark:text-slate-500">
          Today's Summary
        </p>
        {summary.activeTimerIncluded && (
          <span className="flex items-center gap-1.5 text-[11px] font-bold text-violet-600 dark:text-violet-400 uppercase tracking-wide">
            <span className="relative flex h-1.5 w-1.5">
              <span className="animate-ping absolute inline-flex h-full w-full rounded-full bg-violet-400 opacity-75" />
              <span className="relative inline-flex h-1.5 w-1.5 rounded-full bg-violet-500" />
            </span>
            Live
          </span>
        )}
      </div>

      {/* Total logged */}
      <div className="mb-6">
        <p
          className="text-4xl font-bold text-slate-900 dark:text-white tabular-nums leading-none"
          style={{ fontFamily: "'JetBrains Mono', monospace" }}
        >
          {fmt(summary.totalSeconds)}
        </p>
        <p className="text-xs text-slate-500 dark:text-slate-400 mt-1.5">Total logged today</p>
      </div>

      {/* Billable ratio */}
      <div className="mb-5">
        <div className="flex items-center justify-between mb-2">
          <span className="text-xs font-medium text-slate-600 dark:text-slate-400">Billable ratio</span>
          <span
            className="text-xs font-bold text-violet-600 dark:text-violet-400 tabular-nums"
            style={{ fontFamily: "'JetBrains Mono', monospace" }}
          >
            {pct}%
          </span>
        </div>
        <div className="h-1.5 rounded-full bg-slate-100 dark:bg-slate-800 overflow-hidden">
          <div
            className="h-full bg-violet-500 rounded-full transition-all duration-700"
            style={{ width: `${pct}%` }}
          />
        </div>
      </div>

      {/* Billable / Non-billable split */}
      <div className="space-y-2.5 pb-5 border-b border-slate-100 dark:border-slate-800 mb-5">
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-2">
            <span className="w-2 h-2 rounded-full bg-violet-500 shrink-0" />
            <span className="text-xs text-slate-600 dark:text-slate-400">Billable</span>
          </div>
          <span
            className="text-sm font-semibold text-slate-800 dark:text-slate-200 tabular-nums"
            style={{ fontFamily: "'JetBrains Mono', monospace" }}
          >
            {fmt(summary.billableSeconds)}
          </span>
        </div>
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-2">
            <span className="w-2 h-2 rounded-full bg-slate-300 dark:bg-slate-600 shrink-0" />
            <span className="text-xs text-slate-600 dark:text-slate-400">Non-billable</span>
          </div>
          <span
            className="text-sm font-semibold text-slate-800 dark:text-slate-200 tabular-nums"
            style={{ fontFamily: "'JetBrains Mono', monospace" }}
          >
            {fmt(summary.nonBillableSeconds)}
          </span>
        </div>
      </div>

      {/* Estimated earnings */}
      <div>
        <p className="text-[11px] font-bold uppercase tracking-widest text-slate-400 dark:text-slate-500 mb-3">
          Est. Earnings
        </p>
        <p
          className="text-3xl font-bold text-amber-600 dark:text-amber-400 tabular-nums leading-none"
          style={{ fontFamily: "'JetBrains Mono', monospace" }}
        >
          ${summary.estimatedEarnings.toFixed(0)}
        </p>
        <p className="text-xs text-slate-400 dark:text-slate-500 mt-1.5">
          Based on active project rates
        </p>
      </div>
    </div>
  )
}
