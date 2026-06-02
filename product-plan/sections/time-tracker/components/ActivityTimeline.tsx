import { Clock } from 'lucide-react'
import type { TimeEntry, GapSuggestion, ProjectOption } from '../types'
import { TimeEntryRow } from './TimeEntryRow'
import { GapCard } from './GapCard'

function formatDuration(seconds: number): string {
  const h = Math.floor(seconds / 3600)
  const m = Math.floor((seconds % 3600) / 60)
  if (h > 0 && m > 0) return `${h}h ${m.toString().padStart(2, '0')}m`
  if (h > 0) return `${h}h`
  return `${m}m`
}

type TimelineItem =
  | { kind: 'entry'; entry: TimeEntry }
  | { kind: 'gap'; gap: GapSuggestion }

interface ActivityTimelineProps {
  entries: TimeEntry[]
  gaps: GapSuggestion[]
  projects: ProjectOption[]
  onEntryUpdate?: (id: string, patch: Partial<TimeEntry>) => void
  onEntryDelete?: (id: string) => void
  onGapLog?: (gapId: string, entry: Omit<TimeEntry, 'id' | 'earnings'>) => void
  onGapDismiss?: (gapId: string) => void
}

export function ActivityTimeline({
  entries,
  gaps,
  onEntryUpdate,
  onEntryDelete,
  onGapLog,
  onGapDismiss,
}: ActivityTimelineProps) {
  const totalSeconds = entries.reduce((sum, e) => sum + e.durationSeconds, 0)

  const items: TimelineItem[] = [
    ...entries.map((e) => ({ kind: 'entry' as const, entry: e })),
    ...gaps.map((g) => ({ kind: 'gap' as const, gap: g })),
  ].sort((a, b) => {
    const aTime = new Date(a.kind === 'entry' ? a.entry.startedAt : a.gap.startedAt).getTime()
    const bTime = new Date(b.kind === 'entry' ? b.entry.startedAt : b.gap.startedAt).getTime()
    return aTime - bTime
  })

  if (items.length === 0) {
    return (
      <div className="bg-white dark:bg-slate-900 rounded-2xl border border-slate-200 dark:border-slate-800 px-6 py-12 text-center">
        <Clock className="w-8 h-8 text-slate-300 dark:text-slate-600 mx-auto mb-3" strokeWidth={1.5} />
        <p className="text-sm font-medium text-slate-600 dark:text-slate-400">No entries yet today</p>
        <p className="text-xs text-slate-400 dark:text-slate-500 mt-1">
          Start the timer or add a manual entry
        </p>
      </div>
    )
  }

  return (
    <div className="bg-white dark:bg-slate-900 rounded-2xl border border-slate-200 dark:border-slate-800 overflow-hidden">
      {/* Header */}
      <div className="flex items-center justify-between px-5 py-4 border-b border-slate-100 dark:border-slate-800">
        <div className="flex items-center gap-2">
          <Clock className="w-4 h-4 text-slate-400 dark:text-slate-500" strokeWidth={1.75} />
          <span
            className="text-sm font-semibold text-slate-800 dark:text-slate-200"
            style={{ fontFamily: "'Space Grotesk', sans-serif" }}
          >
            Today
          </span>
        </div>
        <span
          className="text-sm font-semibold text-slate-600 dark:text-slate-300 tabular-nums"
          style={{ fontFamily: "'JetBrains Mono', monospace" }}
        >
          {formatDuration(totalSeconds)} logged
        </span>
      </div>

      {/* Timeline items */}
      <div>
        {items.map((item, idx) => {
          const isLast = idx === items.length - 1
          return item.kind === 'entry' ? (
            <div key={item.entry.id} className={!isLast ? 'border-b border-slate-100 dark:border-slate-800/50' : ''}>
              <TimeEntryRow
                entry={item.entry}
                isLast={isLast}
                onUpdate={(patch) => onEntryUpdate?.(item.entry.id, patch)}
                onDelete={() => onEntryDelete?.(item.entry.id)}
              />
            </div>
          ) : (
            <div key={item.gap.id} className="px-4 py-2 border-b border-slate-100 dark:border-slate-800/50">
              <GapCard
                gap={item.gap}
                onLog={() =>
                  onGapLog?.(item.gap.id, {
                    startedAt: item.gap.startedAt,
                    endedAt: item.gap.endedAt,
                    durationSeconds: item.gap.durationSeconds,
                    description: '',
                    project: null,
                    task: null,
                    isBillable: false,
                    hourlyRate: null,
                  })
                }
                onDismiss={() => onGapDismiss?.(item.gap.id)}
              />
            </div>
          )
        })}
      </div>
    </div>
  )
}
