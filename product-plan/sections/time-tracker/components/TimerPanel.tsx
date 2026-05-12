import { useState } from 'react'
import { ChevronDown, DollarSign, Play, Square } from 'lucide-react'
import type { ActiveTimer, ProjectOption } from '../types'

function formatTimerClock(seconds: number): string {
  const h = Math.floor(seconds / 3600)
  const m = Math.floor((seconds % 3600) / 60)
  const s = seconds % 60
  return `${h.toString().padStart(2, '0')}:${m.toString().padStart(2, '0')}:${s.toString().padStart(2, '0')}`
}

const DOT_COLORS: Record<string, string> = {
  violet: 'bg-violet-500',
  emerald: 'bg-emerald-500',
  amber: 'bg-amber-500',
  slate: 'bg-slate-400',
  blue: 'bg-blue-500',
}

interface TimerPanelProps {
  activeTimer: ActiveTimer | null
  projects: ProjectOption[]
  onStart?: (projectId?: string, taskId?: string) => void
  onStop?: () => void
  onUpdate?: (patch: Partial<Pick<ActiveTimer, 'description' | 'project' | 'task' | 'isBillable'>>) => void
}

export function TimerPanel({ activeTimer, projects, onStart, onStop, onUpdate }: TimerPanelProps) {
  const [description, setDescription] = useState('')
  const [isBillable, setIsBillable] = useState(false)
  const [selectedProjectId, setSelectedProjectId] = useState<string | null>(null)

  // ── Running state ─────────────────────────────────────────────────────────
  if (activeTimer?.isRunning) {
    const dotColor = DOT_COLORS[activeTimer.project?.color ?? 'slate'] ?? 'bg-slate-400'

    return (
      <div className="relative overflow-hidden rounded-2xl border border-violet-200 dark:border-violet-800/60 bg-gradient-to-br from-violet-50 via-white to-white dark:from-violet-950/30 dark:via-slate-900 dark:to-slate-900 p-6 shadow-sm">
        {/* Background glow */}
        <div className="pointer-events-none absolute -top-16 -right-16 w-64 h-64 rounded-full bg-violet-400/10 dark:bg-violet-500/10 blur-3xl" />

        {/* Top row: live pill + stop button */}
        <div className="relative flex items-center justify-between mb-6">
          <div className="flex items-center gap-2">
            <span className="relative flex h-2 w-2">
              <span className="animate-ping absolute inline-flex h-full w-full rounded-full bg-violet-400 opacity-75" />
              <span className="relative inline-flex h-2 w-2 rounded-full bg-violet-500" />
            </span>
            <span className="text-xs font-bold uppercase tracking-widest text-violet-600 dark:text-violet-400">
              Live
            </span>
          </div>
          <button
            onClick={onStop}
            className="flex items-center gap-2 px-4 py-2 bg-red-500 hover:bg-red-600 text-white text-sm font-bold rounded-xl transition-colors shadow-sm"
          >
            <Square className="w-3.5 h-3.5" fill="currentColor" strokeWidth={0} />
            Stop
          </button>
        </div>

        {/* Large timer display */}
        <div
          className="relative text-5xl sm:text-6xl font-bold text-slate-900 dark:text-white tabular-nums mb-6 leading-none"
          style={{ fontFamily: "'JetBrains Mono', monospace" }}
        >
          {formatTimerClock(activeTimer.elapsedSeconds)}
        </div>

        {/* Description input */}
        <div className="relative mb-5">
          <input
            className="w-full bg-transparent text-base text-slate-800 dark:text-slate-100 placeholder-slate-400 dark:placeholder-slate-600 outline-none border-none"
            placeholder="Add a description..."
            defaultValue={activeTimer.description}
            onBlur={(e) => onUpdate?.({ description: e.target.value })}
          />
          <div className="absolute bottom-0 left-0 right-0 h-px bg-slate-200 dark:bg-slate-700" />
        </div>

        {/* Selector row */}
        <div className="relative flex flex-wrap items-center gap-2 pt-4">
          {/* Project */}
          <button
            onClick={() => onUpdate?.({ project: activeTimer.project })}
            className="flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-violet-100 dark:bg-violet-900/40 text-violet-700 dark:text-violet-300 text-sm font-medium transition-colors hover:bg-violet-200 dark:hover:bg-violet-900/60"
          >
            {activeTimer.project && (
              <span className={`w-2 h-2 rounded-full shrink-0 ${dotColor}`} />
            )}
            {activeTimer.project?.name ?? 'No Project'}
            <ChevronDown className="w-3.5 h-3.5 ml-0.5 opacity-60" strokeWidth={2} />
          </button>

          {/* Task */}
          <button
            onClick={() => onUpdate?.({ task: activeTimer.task })}
            className="flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-slate-100 dark:bg-slate-800 text-slate-700 dark:text-slate-300 text-sm font-medium transition-colors hover:bg-slate-200 dark:hover:bg-slate-700"
          >
            {activeTimer.task?.name ?? 'No Task'}
            <ChevronDown className="w-3.5 h-3.5 ml-0.5 opacity-60" strokeWidth={2} />
          </button>

          {/* Billable toggle */}
          <button
            onClick={() => onUpdate?.({ isBillable: !activeTimer.isBillable })}
            className={[
              'flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-sm font-medium transition-colors',
              activeTimer.isBillable
                ? 'bg-amber-50 dark:bg-amber-900/30 text-amber-700 dark:text-amber-400'
                : 'bg-slate-100 dark:bg-slate-800 text-slate-500 dark:text-slate-400 hover:bg-slate-200 dark:hover:bg-slate-700',
            ].join(' ')}
          >
            <DollarSign className="w-3.5 h-3.5" strokeWidth={2} />
            {activeTimer.isBillable ? 'Billable' : 'Non-billable'}
          </button>
        </div>
      </div>
    )
  }

  // ── Stopped state (compact bar) ───────────────────────────────────────────
  const selectedProject = projects.find((p) => p.id === selectedProjectId) ?? null

  return (
    <div className="rounded-2xl border border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900 px-4 py-3 shadow-sm">
      <div className="flex items-center gap-2">
        <input
          className="flex-1 min-w-0 text-sm text-slate-800 dark:text-slate-100 placeholder-slate-400 dark:placeholder-slate-500 bg-transparent outline-none border-none"
          placeholder="What are you working on?"
          value={description}
          onChange={(e) => setDescription(e.target.value)}
        />
        <div className="flex items-center gap-1 shrink-0">
          {/* Project selector */}
          <button
            onClick={() => {
              const nextIdx = (projects.findIndex((p) => p.id === selectedProjectId) + 1) % projects.length
              setSelectedProjectId(projects[nextIdx]?.id ?? null)
            }}
            className="flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-sm font-medium text-slate-500 dark:text-slate-400 hover:text-slate-700 dark:hover:text-slate-200 hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors"
          >
            {selectedProject ? (
              <>
                <span
                  className={`w-2 h-2 rounded-full shrink-0 ${DOT_COLORS[selectedProject.color] ?? 'bg-slate-400'}`}
                />
                {selectedProject.name}
              </>
            ) : (
              'No Project'
            )}
            <ChevronDown className="w-3.5 h-3.5 opacity-60" strokeWidth={2} />
          </button>

          {/* Billable toggle */}
          <button
            onClick={() => setIsBillable(!isBillable)}
            className={[
              'flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-sm font-medium transition-colors',
              isBillable
                ? 'text-amber-700 dark:text-amber-400 bg-amber-50 dark:bg-amber-900/30'
                : 'text-slate-400 dark:text-slate-500 hover:bg-slate-100 dark:hover:bg-slate-800',
            ].join(' ')}
          >
            <DollarSign className="w-3.5 h-3.5" strokeWidth={2} />
          </button>

          {/* Start button */}
          <button
            onClick={() => onStart?.(selectedProjectId ?? undefined)}
            className="flex items-center gap-1.5 px-4 py-2 bg-violet-600 hover:bg-violet-700 text-white text-sm font-bold rounded-xl transition-colors"
          >
            <Play className="w-3.5 h-3.5" fill="currentColor" strokeWidth={0} />
            Start
          </button>
        </div>
      </div>
    </div>
  )
}
