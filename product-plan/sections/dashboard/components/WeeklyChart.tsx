import type { WeekSummary } from '../types'

const DAY_LABELS = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun']

interface WeeklyChartProps {
  weekSummary: WeekSummary
}

export function WeeklyChart({ weekSummary }: WeeklyChartProps) {
  const today = new Date().toISOString().split('T')[0]
  const maxSeconds = Math.max(...weekSummary.dailyBreakdown.map(d => d.totalSeconds), 1)

  return (
    <div className="rounded-2xl bg-white dark:bg-slate-900 border border-slate-100 dark:border-slate-800 p-5">
      <div className="flex items-center justify-between mb-4">
        <h3
          className="text-sm font-semibold text-slate-900 dark:text-white"
          style={{ fontFamily: "'Space Grotesk', sans-serif" }}
        >
          This Week
        </h3>
        <span className="text-xs text-slate-400 dark:text-slate-500">
          {fmtHours(weekSummary.totalSeconds)} total
        </span>
      </div>

      <div className="flex items-end gap-1.5 h-24">
        {weekSummary.dailyBreakdown.map((day, i) => {
          const isToday = day.date === today
          const isPast = day.date < today
          const pct = day.totalSeconds > 0 ? (day.totalSeconds / maxSeconds) * 100 : 0
          const billablePct = day.totalSeconds > 0 ? (day.billableSeconds / day.totalSeconds) * 100 : 0

          return (
            <div key={day.date} className="flex-1 flex flex-col items-center gap-1 group">
              {/* Bar */}
              <div className="w-full flex flex-col justify-end" style={{ height: '80px' }}>
                {day.totalSeconds > 0 ? (
                  <div
                    className="w-full rounded-t-md overflow-hidden relative"
                    style={{ height: `${Math.max(pct, 4)}%` }}
                  >
                    {/* Billable portion */}
                    <div
                      className={`absolute bottom-0 left-0 right-0 transition-all ${
                        isToday ? 'bg-violet-500' : 'bg-violet-400/50 dark:bg-violet-500/40'
                      }`}
                      style={{ height: `${billablePct}%` }}
                    />
                    {/* Non-billable portion */}
                    <div
                      className={`absolute top-0 left-0 right-0 ${
                        isToday ? 'bg-violet-300/60' : 'bg-slate-200 dark:bg-slate-700'
                      }`}
                      style={{ height: `${100 - billablePct}%` }}
                    />
                  </div>
                ) : (
                  <div
                    className="w-full rounded-t-md bg-slate-100 dark:bg-slate-800/50"
                    style={{ height: '4px' }}
                  />
                )}
              </div>

              {/* Label */}
              <span
                className={`text-[10px] font-medium tabular-nums ${
                  isToday
                    ? 'text-violet-600 dark:text-violet-400'
                    : isPast
                    ? 'text-slate-500 dark:text-slate-400'
                    : 'text-slate-300 dark:text-slate-600'
                }`}
              >
                {DAY_LABELS[i]}
              </span>

              {/* Tooltip on hover */}
              {day.totalSeconds > 0 && (
                <div className="absolute -top-8 left-1/2 -translate-x-1/2 opacity-0 group-hover:opacity-100 transition-opacity pointer-events-none z-10">
                  <div className="bg-slate-900 dark:bg-slate-700 text-white text-[10px] px-2 py-1 rounded whitespace-nowrap">
                    {fmtHours(day.totalSeconds)}
                  </div>
                </div>
              )}
            </div>
          )
        })}
      </div>

      {/* Legend */}
      <div className="flex items-center gap-3 mt-3 pt-3 border-t border-slate-100 dark:border-slate-800">
        <div className="flex items-center gap-1.5">
          <div className="w-2.5 h-2.5 rounded-sm bg-violet-500" />
          <span className="text-[11px] text-slate-500 dark:text-slate-400">Billable</span>
        </div>
        <div className="flex items-center gap-1.5">
          <div className="w-2.5 h-2.5 rounded-sm bg-slate-200 dark:bg-slate-700" />
          <span className="text-[11px] text-slate-500 dark:text-slate-400">Non-billable</span>
        </div>
        <div className="ml-auto text-[11px] text-slate-400 dark:text-slate-500">
          ${weekSummary.estimatedEarnings.toLocaleString()} est.
        </div>
      </div>
    </div>
  )
}

function fmtHours(s: number): string {
  const h = s / 3600
  return h % 1 === 0 ? `${h}h` : `${h.toFixed(1)}h`
}
