import { Clock, Play, Square, AlertTriangle, CheckCircle, Info } from 'lucide-react'
import type { ActivityEvent } from '../types'

interface ActivityFeedProps {
  events: ActivityEvent[]
  onViewAllActivity?: () => void
}

export function ActivityFeed({ events, onViewAllActivity }: ActivityFeedProps) {
  return (
    <div className="rounded-2xl bg-white dark:bg-slate-900 border border-slate-100 dark:border-slate-800 overflow-hidden">
      <div className="flex items-center justify-between px-5 py-4 border-b border-slate-100 dark:border-slate-800">
        <h3
          className="text-sm font-semibold text-slate-900 dark:text-white"
          style={{ fontFamily: "'Space Grotesk', sans-serif" }}
        >
          Recent Activity
        </h3>
        <button
          onClick={onViewAllActivity}
          className="text-xs font-medium text-violet-600 dark:text-violet-400 hover:text-violet-700 dark:hover:text-violet-300 transition-colors"
        >
          View all
        </button>
      </div>

      <div className="divide-y divide-slate-50 dark:divide-slate-800/60">
        {events.map(event => (
          <ActivityRow key={event.id} event={event} />
        ))}
      </div>
    </div>
  )
}

function ActivityRow({ event }: { event: ActivityEvent }) {
  const { icon, iconBg } = getEventIcon(event)
  const relTime = relativeTime(event.timestamp)

  return (
    <div className="flex gap-3 px-5 py-3.5 hover:bg-slate-50 dark:hover:bg-slate-800/30 transition-colors">
      <div className={`shrink-0 w-7 h-7 rounded-lg flex items-center justify-center mt-0.5 ${iconBg}`}>
        {icon}
      </div>
      <div className="flex-1 min-w-0">
        <div className="flex items-start justify-between gap-2">
          <div className="min-w-0">
            <p className="text-sm font-medium text-slate-800 dark:text-slate-200 leading-snug">
              {event.title}
            </p>
            {event.projectName && (
              <p className="text-[11px] text-slate-400 dark:text-slate-500 mt-0.5">
                {event.projectName}
                {event.clientName && ` · ${event.clientName}`}
              </p>
            )}
          </div>
          <div className="shrink-0 flex flex-col items-end gap-1">
            <span className="text-[11px] text-slate-400 dark:text-slate-500 whitespace-nowrap">{relTime}</span>
            {event.durationSeconds != null && (
              <span className="text-[11px] font-medium text-slate-500 dark:text-slate-400 tabular-nums">
                {fmtDuration(event.durationSeconds)}
              </span>
            )}
            {event.billable === true && (
              <span className="text-[10px] font-semibold text-violet-500 dark:text-violet-400 bg-violet-500/10 px-1.5 py-0.5 rounded-md">
                Billable
              </span>
            )}
          </div>
        </div>
        <p className="text-xs text-slate-500 dark:text-slate-500 mt-1 line-clamp-1 leading-relaxed">
          {event.description}
        </p>
      </div>
    </div>
  )
}

function getEventIcon(event: ActivityEvent): { icon: React.ReactNode; iconBg: string } {
  switch (event.type) {
    case 'timer-start':
      return {
        icon: <Play className="w-3.5 h-3.5 text-emerald-600 dark:text-emerald-400" strokeWidth={0} fill="currentColor" />,
        iconBg: 'bg-emerald-500/10',
      }
    case 'timer-stop':
      return {
        icon: <Square className="w-3.5 h-3.5 text-slate-500 dark:text-slate-400" strokeWidth={0} fill="currentColor" />,
        iconBg: 'bg-slate-100 dark:bg-slate-800',
      }
    case 'time-entry':
      return {
        icon: <Clock className="w-3.5 h-3.5 text-violet-600 dark:text-violet-400" strokeWidth={2} />,
        iconBg: 'bg-violet-500/10',
      }
    case 'project-status': {
      if (event.severity === 'warning') {
        return {
          icon: <AlertTriangle className="w-3.5 h-3.5 text-amber-600 dark:text-amber-400" strokeWidth={2} />,
          iconBg: 'bg-amber-500/10',
        }
      }
      if (event.severity === 'success') {
        return {
          icon: <CheckCircle className="w-3.5 h-3.5 text-emerald-600 dark:text-emerald-400" strokeWidth={2} />,
          iconBg: 'bg-emerald-500/10',
        }
      }
      return {
        icon: <Info className="w-3.5 h-3.5 text-blue-600 dark:text-blue-400" strokeWidth={2} />,
        iconBg: 'bg-blue-500/10',
      }
    }
    default:
      return {
        icon: <Clock className="w-3.5 h-3.5 text-slate-400" strokeWidth={2} />,
        iconBg: 'bg-slate-100 dark:bg-slate-800',
      }
  }
}

function fmtDuration(s: number): string {
  const h = Math.floor(s / 3600)
  const m = Math.floor((s % 3600) / 60)
  if (h > 0) return `${h}h ${m}m`
  return `${m}m`
}

function relativeTime(iso: string): string {
  const diff = Date.now() - new Date(iso).getTime()
  const m = Math.floor(diff / 60000)
  if (m < 1) return 'Just now'
  if (m < 60) return `${m}m ago`
  const h = Math.floor(m / 60)
  if (h < 24) return `${h}h ago`
  const d = Math.floor(h / 24)
  return `${d}d ago`
}
