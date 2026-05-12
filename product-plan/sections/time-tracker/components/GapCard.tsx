import { X, Zap } from 'lucide-react'
import type { GapSuggestion } from '../types'

function formatTime(iso: string): string {
  return new Date(iso).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit', hour12: false })
}

interface GapCardProps {
  gap: GapSuggestion
  onLog?: () => void
  onDismiss?: () => void
}

export function GapCard({ gap, onLog, onDismiss }: GapCardProps) {
  return (
    <div className="flex items-center justify-between gap-3 rounded-xl border border-dashed border-slate-300 dark:border-slate-700 bg-slate-50/80 dark:bg-slate-800/30 px-4 py-2.5">
      <div className="flex items-center gap-2 min-w-0">
        <Zap className="w-3.5 h-3.5 text-amber-500 dark:text-amber-400 shrink-0" strokeWidth={2.25} />
        <p className="text-xs text-slate-500 dark:text-slate-400 truncate">
          <span className="font-semibold text-slate-700 dark:text-slate-300">{gap.label}</span>
          <span className="mx-1.5 text-slate-300 dark:text-slate-600">·</span>
          <span
            className="tabular-nums text-slate-500 dark:text-slate-400"
            style={{ fontFamily: "'JetBrains Mono', monospace" }}
          >
            {formatTime(gap.startedAt)} – {formatTime(gap.endedAt)}
          </span>
        </p>
      </div>
      <div className="flex items-center gap-1.5 shrink-0">
        <button
          onClick={onLog}
          className="text-xs font-semibold text-amber-700 dark:text-amber-400 px-3 py-1.5 bg-amber-50 dark:bg-amber-900/30 hover:bg-amber-100 dark:hover:bg-amber-900/50 rounded-lg transition-colors"
        >
          Log this time
        </button>
        <button
          onClick={onDismiss}
          className="flex items-center justify-center w-7 h-7 rounded-lg text-slate-400 hover:text-slate-600 dark:hover:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors"
          aria-label="Dismiss"
        >
          <X className="w-3.5 h-3.5" strokeWidth={2} />
        </button>
      </div>
    </div>
  )
}
