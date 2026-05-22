import { useEffect, useMemo, useRef, useState } from 'react'
import { ChevronDown, DollarSign, Play, Square } from 'lucide-react'
import type { ActiveTimer, ProjectOption, ProjectRef, TaskOption, TaskRef } from '../types'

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
      <div className="relative z-10 rounded-2xl border border-violet-200 dark:border-violet-800/60 bg-gradient-to-br from-violet-50 via-white to-white dark:from-violet-950/30 dark:via-slate-900 dark:to-slate-900 p-6 shadow-sm">
        {/* Background glow — clipped to panel bounds via an inner overflow-hidden
            layer so the outer panel can let the project picker dropdown extend below. */}
        <div className="pointer-events-none absolute inset-0 overflow-hidden rounded-2xl">
          <div className="absolute -top-16 -right-16 w-64 h-64 rounded-full bg-violet-400/10 dark:bg-violet-500/10 blur-3xl" />
        </div>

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
          <ProjectPicker
            projects={projects}
            selectedProjectId={activeTimer.project?.id ?? null}
            onChange={(p) => onUpdate?.({ project: p, task: null })}
            variant="violet"
            dotColor={dotColor}
          />

          {/* Task */}
          <TaskPicker
            tasks={
              projects.find((p) => p.id === activeTimer.project?.id)?.tasks ?? []
            }
            projectSelected={activeTimer.project !== null}
            selectedTaskId={activeTimer.task?.id ?? null}
            onChange={(t) => onUpdate?.({ task: t })}
          />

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
  return (
    <div className="relative z-10 rounded-2xl border border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900 px-4 py-3 shadow-sm">
      <div className="flex items-center gap-2">
        <input
          className="flex-1 min-w-0 text-sm text-slate-800 dark:text-slate-100 placeholder-slate-400 dark:placeholder-slate-500 bg-transparent outline-none border-none"
          placeholder="What are you working on?"
          value={description}
          onChange={(e) => setDescription(e.target.value)}
        />
        <div className="flex items-center gap-1 shrink-0">
          {/* Project selector */}
          <ProjectPicker
            projects={projects}
            selectedProjectId={selectedProjectId}
            onChange={(p) => setSelectedProjectId(p?.id ?? null)}
            variant="ghost"
          />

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

// ── Project picker dropdown ────────────────────────────────────────────────
// Replaces the previous "click-to-cycle" button with a real popover list.
// Groups projects by client (per time-tracker-picker contract). Closes on
// outside click, Escape, or selection.

interface ProjectPickerProps {
  projects: ProjectOption[]
  selectedProjectId: string | null
  onChange: (project: ProjectRef | null) => void
  variant: 'ghost' | 'violet'
  dotColor?: string
}

function ProjectPicker({
  projects,
  selectedProjectId,
  onChange,
  variant,
  dotColor,
}: ProjectPickerProps) {
  const [open, setOpen] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)

  const selected = projects.find((p) => p.id === selectedProjectId) ?? null
  const selectedDot = dotColor ?? (selected ? DOT_COLORS[selected.color] ?? 'bg-slate-400' : 'bg-slate-400')

  // Group by client (null → "No client") preserving server-side sort
  const grouped = useMemo(() => {
    const out = new Map<string, ProjectOption[]>()
    for (const p of projects) {
      const key = p.client ?? 'No client'
      const list = out.get(key) ?? []
      list.push(p)
      out.set(key, list)
    }
    return Array.from(out.entries())
  }, [projects])

  useEffect(() => {
    if (!open) return
    function onPointer(e: MouseEvent) {
      if (!containerRef.current?.contains(e.target as Node)) setOpen(false)
    }
    function onKey(e: KeyboardEvent) {
      if (e.key === 'Escape') setOpen(false)
    }
    document.addEventListener('mousedown', onPointer)
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('mousedown', onPointer)
      document.removeEventListener('keydown', onKey)
    }
  }, [open])

  const triggerClass =
    variant === 'violet'
      ? 'flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-violet-100 dark:bg-violet-900/40 text-violet-700 dark:text-violet-300 text-sm font-medium transition-colors hover:bg-violet-200 dark:hover:bg-violet-900/60'
      : 'flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-sm font-medium text-slate-500 dark:text-slate-400 hover:text-slate-700 dark:hover:text-slate-200 hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors'

  return (
    <div ref={containerRef} className="relative">
      <button
        type="button"
        onClick={() => setOpen((v) => !v)}
        aria-haspopup="listbox"
        aria-expanded={open}
        className={triggerClass}
      >
        {selected ? (
          <>
            <span className={`w-2 h-2 rounded-full shrink-0 ${selectedDot}`} />
            {selected.name}
          </>
        ) : (
          'No Project'
        )}
        <ChevronDown className="w-3.5 h-3.5 ml-0.5 opacity-60" strokeWidth={2} />
      </button>

      {open && (
        <div
          role="listbox"
          className="absolute z-20 top-full left-0 mt-1 min-w-[14rem] max-h-72 overflow-y-auto rounded-lg border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-900 shadow-lg py-1"
        >
          <button
            type="button"
            role="option"
            aria-selected={selectedProjectId === null}
            onClick={() => {
              onChange(null)
              setOpen(false)
            }}
            className={[
              'w-full text-left px-3 py-1.5 text-sm flex items-center gap-2 transition-colors',
              selectedProjectId === null
                ? 'bg-violet-50 dark:bg-violet-950/40 text-violet-700 dark:text-violet-300'
                : 'text-slate-700 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800',
            ].join(' ')}
          >
            <span className="w-2 h-2 rounded-full shrink-0 bg-slate-400" />
            No Project
          </button>

          {grouped.map(([client, items]) => (
            <div key={client}>
              <div className="px-3 pt-2 pb-1 text-[10px] font-semibold uppercase tracking-wider text-slate-400 dark:text-slate-500">
                {client}
              </div>
              {items.map((p) => {
                const dot = DOT_COLORS[p.color] ?? 'bg-slate-400'
                const isSelected = p.id === selectedProjectId
                return (
                  <button
                    key={p.id}
                    type="button"
                    role="option"
                    aria-selected={isSelected}
                    onClick={() => {
                      onChange({ id: p.id, name: p.name, color: p.color })
                      setOpen(false)
                    }}
                    className={[
                      'w-full text-left px-3 py-1.5 text-sm flex items-center gap-2 transition-colors',
                      isSelected
                        ? 'bg-violet-50 dark:bg-violet-950/40 text-violet-700 dark:text-violet-300'
                        : 'text-slate-700 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800',
                    ].join(' ')}
                  >
                    <span className={`w-2 h-2 rounded-full shrink-0 ${dot}`} />
                    {p.name}
                  </button>
                )
              })}
            </div>
          ))}

          {projects.length === 0 && (
            <div className="px-3 py-2 text-xs text-slate-400 dark:text-slate-500">
              No projects available.
            </div>
          )}
        </div>
      )}
    </div>
  )
}

// ── Task picker dropdown ────────────────────────────────────────────────────
// FR-031: lists only the tasks of the selected project, sorted by name, with a
// "(no task)" option. Disabled when no project is selected. Task is cleared
// when the project changes (handled by the project picker's onChange).

interface TaskPickerProps {
  tasks: TaskOption[]
  projectSelected: boolean
  selectedTaskId: string | null
  onChange: (task: TaskRef | null) => void
}

function TaskPicker({ tasks, projectSelected, selectedTaskId, onChange }: TaskPickerProps) {
  const [open, setOpen] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)

  const sortedTasks = useMemo(
    () => [...tasks].sort((a, b) => a.name.localeCompare(b.name)),
    [tasks],
  )
  const selected = sortedTasks.find((t) => t.id === selectedTaskId) ?? null

  useEffect(() => {
    if (!open) return
    function onPointer(e: MouseEvent) {
      if (!containerRef.current?.contains(e.target as Node)) setOpen(false)
    }
    function onKey(e: KeyboardEvent) {
      if (e.key === 'Escape') setOpen(false)
    }
    document.addEventListener('mousedown', onPointer)
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('mousedown', onPointer)
      document.removeEventListener('keydown', onKey)
    }
  }, [open])

  const disabled = !projectSelected
  const triggerClass = [
    'flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-sm font-medium transition-colors',
    disabled
      ? 'bg-slate-50 dark:bg-slate-800/50 text-slate-400 dark:text-slate-500 cursor-not-allowed'
      : 'bg-slate-100 dark:bg-slate-800 text-slate-700 dark:text-slate-300 hover:bg-slate-200 dark:hover:bg-slate-700',
  ].join(' ')

  return (
    <div ref={containerRef} className="relative">
      <button
        type="button"
        disabled={disabled}
        onClick={() => setOpen((v) => !v)}
        aria-haspopup="listbox"
        aria-expanded={open}
        title={disabled ? 'Select a project first' : undefined}
        className={triggerClass}
      >
        {selected?.name ?? (disabled ? 'Select a project first' : 'No Task')}
        <ChevronDown className="w-3.5 h-3.5 ml-0.5 opacity-60" strokeWidth={2} />
      </button>

      {open && !disabled && (
        <div
          role="listbox"
          className="absolute z-20 top-full left-0 mt-1 min-w-[12rem] max-h-72 overflow-y-auto rounded-lg border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-900 shadow-lg py-1"
        >
          <button
            type="button"
            role="option"
            aria-selected={selectedTaskId === null}
            onClick={() => {
              onChange(null)
              setOpen(false)
            }}
            className={[
              'w-full text-left px-3 py-1.5 text-sm transition-colors',
              selectedTaskId === null
                ? 'bg-violet-50 dark:bg-violet-950/40 text-violet-700 dark:text-violet-300'
                : 'text-slate-700 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800',
            ].join(' ')}
          >
            (no task)
          </button>

          {sortedTasks.map((t) => {
            const isSelected = t.id === selectedTaskId
            return (
              <button
                key={t.id}
                type="button"
                role="option"
                aria-selected={isSelected}
                onClick={() => {
                  onChange({ id: t.id, name: t.name })
                  setOpen(false)
                }}
                className={[
                  'w-full text-left px-3 py-1.5 text-sm transition-colors',
                  isSelected
                    ? 'bg-violet-50 dark:bg-violet-950/40 text-violet-700 dark:text-violet-300'
                    : 'text-slate-700 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800',
                ].join(' ')}
              >
                {t.name}
              </button>
            )
          })}

          {sortedTasks.length === 0 && (
            <div className="px-3 py-2 text-xs text-slate-400 dark:text-slate-500">
              This project has no tasks yet.
            </div>
          )}
        </div>
      )}
    </div>
  )
}
