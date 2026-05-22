import type { TimesheetWeek } from '../types'

const DOT_COLORS: Record<string, string> = {
  violet: 'bg-violet-500',
  emerald: 'bg-emerald-500',
  amber: 'bg-amber-500',
  slate: 'bg-slate-400',
  blue: 'bg-blue-500',
}

interface TimesheetViewProps {
  week: TimesheetWeek
  onCellUpdate?: (rowIndex: number, dayIndex: number, hours: number) => void
}

export function TimesheetView({ week, onCellUpdate }: TimesheetViewProps) {
  const colTotals = week.days.map((_, di) =>
    week.rows.reduce((sum, row) => sum + row.hours[di], 0)
  )
  const grandTotal = colTotals.reduce((a, b) => a + b, 0)

  return (
    <div className="bg-white dark:bg-slate-900 rounded-2xl border border-slate-200 dark:border-slate-800 overflow-hidden">
      {/* Header */}
      <div className="flex items-center justify-between px-5 py-4 border-b border-slate-100 dark:border-slate-800">
        <div>
          <h2
            className="text-sm font-semibold text-slate-900 dark:text-white"
            style={{ fontFamily: "'Space Grotesk', sans-serif" }}
          >
            Week of {week.days[0]} – {week.days[week.days.length - 1]}
          </h2>
          <p className="text-xs text-slate-500 dark:text-slate-400 mt-0.5">
            <span
              className="font-semibold text-slate-700 dark:text-slate-300 tabular-nums"
              style={{ fontFamily: "'JetBrains Mono', monospace" }}
            >
              {grandTotal.toFixed(1)}h
            </span>{' '}
            logged this week
          </p>
        </div>
        <div className="flex items-center gap-1">
          <button className="text-xs px-2.5 py-1.5 text-slate-500 dark:text-slate-400 hover:bg-slate-100 dark:hover:bg-slate-800 rounded-lg transition-colors font-medium">
            ← Prev
          </button>
          <button className="text-xs px-2.5 py-1.5 text-slate-500 dark:text-slate-400 hover:bg-slate-100 dark:hover:bg-slate-800 rounded-lg transition-colors font-medium">
            Next →
          </button>
        </div>
      </div>

      {/* Grid */}
      <div className="overflow-x-auto">
        <table className="w-full border-collapse min-w-[640px]">
          <thead>
            <tr className="border-b border-slate-100 dark:border-slate-800">
              <th className="text-left px-5 py-3 text-[11px] font-bold uppercase tracking-wide text-slate-400 dark:text-slate-500 w-48">
                Project / Task
              </th>
              {week.days.map((day, i) => (
                <th
                  key={day}
                  className={[
                    'px-2 py-3 text-[11px] font-bold uppercase tracking-wide text-center w-14',
                    i >= 5
                      ? 'text-slate-300 dark:text-slate-700'
                      : 'text-slate-400 dark:text-slate-500',
                  ].join(' ')}
                >
                  {day}
                </th>
              ))}
              <th className="px-5 py-3 text-[11px] font-bold uppercase tracking-wide text-right text-slate-400 dark:text-slate-500 w-16">
                Total
              </th>
            </tr>
          </thead>
          <tbody>
            {week.rows.map((row, rowIdx) => {
              const rowTotal = row.hours.reduce((a, b) => a + b, 0)
              const dotColor = DOT_COLORS[row.project.color] ?? 'bg-slate-400'
              return (
                <tr
                  key={rowIdx}
                  className="border-b border-slate-100 dark:border-slate-800/50 hover:bg-slate-50 dark:hover:bg-slate-800/30 transition-colors"
                >
                  <td className="px-5 py-3">
                    <div className="flex items-center gap-2.5 min-w-0">
                      <div className={`w-2.5 h-2.5 rounded-full shrink-0 ${dotColor}`} />
                      <div className="min-w-0">
                        <p className="text-sm font-medium text-slate-800 dark:text-slate-200 truncate">
                          {row.project.name}
                        </p>
                        <p className="text-xs text-slate-500 dark:text-slate-400 truncate">
                          {row.task?.name ?? '(no task)'}
                        </p>
                      </div>
                    </div>
                  </td>
                  {row.hours.map((h, dayIdx) => (
                    <td key={dayIdx} className="px-1.5 py-2 text-center">
                      <input
                        type="number"
                        min={0}
                        max={24}
                        step={0.25}
                        defaultValue={h > 0 ? h : ''}
                        placeholder="—"
                        className={[
                          'w-12 text-center text-sm tabular-nums px-1 py-1.5 rounded-lg border outline-none transition-colors',
                          h > 0
                            ? 'text-slate-800 dark:text-slate-200 border-transparent bg-transparent hover:bg-slate-100 dark:hover:bg-slate-800 hover:border-slate-200 dark:hover:border-slate-700 focus:bg-white dark:focus:bg-slate-800 focus:border-violet-400 dark:focus:border-violet-600 placeholder-slate-300 dark:placeholder-slate-700'
                            : 'text-slate-300 dark:text-slate-700 border-transparent bg-transparent hover:bg-slate-100 dark:hover:bg-slate-800 hover:border-slate-200 dark:hover:border-slate-700 focus:bg-white dark:focus:bg-slate-800 focus:border-violet-400 dark:focus:border-violet-600 placeholder-slate-300 dark:placeholder-slate-700',
                        ].join(' ')}
                        style={{ fontFamily: "'JetBrains Mono', monospace" }}
                        onBlur={(e) => {
                          const val = parseFloat(e.target.value)
                          if (!isNaN(val)) onCellUpdate?.(rowIdx, dayIdx, val)
                        }}
                      />
                    </td>
                  ))}
                  <td className="px-5 py-3 text-right">
                    <span
                      className={`text-sm font-semibold tabular-nums ${
                        rowTotal > 0
                          ? 'text-slate-800 dark:text-slate-200'
                          : 'text-slate-300 dark:text-slate-700'
                      }`}
                      style={{ fontFamily: "'JetBrains Mono', monospace" }}
                    >
                      {rowTotal > 0 ? `${rowTotal.toFixed(1)}h` : '—'}
                    </span>
                    {row.isBillable && rowTotal > 0 && (
                      <span className="ml-1 text-xs text-amber-500 dark:text-amber-400">$</span>
                    )}
                  </td>
                </tr>
              )
            })}
          </tbody>
          <tfoot>
            <tr className="bg-slate-50 dark:bg-slate-800/50 border-t border-slate-200 dark:border-slate-700">
              <td className="px-5 py-3 text-[11px] font-bold uppercase tracking-wide text-slate-500 dark:text-slate-400">
                Daily Total
              </td>
              {colTotals.map((total, i) => (
                <td key={i} className="px-1.5 py-3 text-center">
                  <span
                    className={`text-sm font-bold tabular-nums ${
                      total > 0
                        ? 'text-slate-800 dark:text-slate-200'
                        : 'text-slate-300 dark:text-slate-700'
                    }`}
                    style={{ fontFamily: "'JetBrains Mono', monospace" }}
                  >
                    {total > 0 ? `${total.toFixed(1)}h` : '—'}
                  </span>
                </td>
              ))}
              <td className="px-5 py-3 text-right">
                <span
                  className="text-sm font-bold text-violet-700 dark:text-violet-400 tabular-nums"
                  style={{ fontFamily: "'JetBrains Mono', monospace" }}
                >
                  {grandTotal.toFixed(1)}h
                </span>
              </td>
            </tr>
          </tfoot>
        </table>
      </div>
    </div>
  )
}
