import { useState } from 'react'
import { MoreHorizontal, Trash2, Pencil, DollarSign } from 'lucide-react'
import type { TimeEntry } from '../types'

function formatTime(iso: string): string {
  return new Date(iso).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit', hour12: false })
}

function formatDuration(seconds: number): string {
  const h = Math.floor(seconds / 3600)
  const m = Math.floor((seconds % 3600) / 60)
  if (h > 0 && m > 0) return `${h}h ${m.toString().padStart(2, '0')}m`
  if (h > 0) return `${h}h`
  return `${m}m`
}

const DOT_COLORS: Record<string, string> = {
  violet: 'bg-violet-500',
  emerald: 'bg-emerald-500',
  amber: 'bg-amber-500',
  slate: 'bg-slate-400',
  blue: 'bg-blue-500',
}

const BADGE_COLORS: Record<string, string> = {
  violet: 'bg-violet-100 text-violet-700 dark:bg-violet-500/15 dark:text-violet-300',
  emerald: 'bg-emerald-100 text-emerald-700 dark:bg-emerald-500/15 dark:text-emerald-300',
  amber: 'bg-amber-100 text-amber-700 dark:bg-amber-500/15 dark:text-amber-300',
  slate: 'bg-slate-100 text-slate-600 dark:bg-slate-500/15 dark:text-slate-300',
  blue: 'bg-blue-100 text-blue-700 dark:bg-blue-500/15 dark:text-blue-300',
}

interface TimeEntryRowProps {
  entry: TimeEntry
  isLast?: boolean
  onUpdate?: (patch: Partial<TimeEntry>) => void
  onDelete?: () => void
}

export function TimeEntryRow({ entry, isLast, onUpdate, onDelete }: TimeEntryRowProps) {
  const [editingDesc, setEditingDesc] = useState(false)
  const [desc, setDesc] = useState(entry.description)
  const [menuOpen, setMenuOpen] = useState(false)

  const dotColor = DOT_COLORS[entry.project?.color ?? 'slate'] ?? 'bg-slate-400'
  const badgeColor = BADGE_COLORS[entry.project?.color ?? 'slate'] ?? BADGE_COLORS.slate

  const commitDesc = () => {
    setEditingDesc(false)
    onUpdate?.({ description: desc })
  }

  return (
    <div className="group relative flex items-center gap-3 px-5 py-3.5 hover:bg-slate-50 dark:hover:bg-slate-800/40 transition-colors">
      {/* Time range */}
      <div
        className="w-[82px] shrink-0 text-xs text-slate-400 dark:text-slate-500 leading-tight"
        style={{ fontFamily: "'JetBrains Mono', monospace" }}
      >
        <span className="tabular-nums">{formatTime(entry.startedAt)}</span>
        <span className="block text-slate-300 dark:text-slate-700 my-0.5 text-[10px]">↓</span>
        <span className="tabular-nums">{formatTime(entry.endedAt)}</span>
      </div>

      {/* Project color dot */}
      <div className={`w-2 h-2 rounded-full shrink-0 ${dotColor}`} />

      {/* Description */}
      <div className="flex-1 min-w-0">
        {editingDesc ? (
          <input
            autoFocus
            className="w-full text-sm text-slate-800 dark:text-slate-100 bg-transparent outline-none border-b border-violet-400 dark:border-violet-500 pb-0.5"
            value={desc}
            onChange={(e) => setDesc(e.target.value)}
            onBlur={commitDesc}
            onKeyDown={(e) => {
              if (e.key === 'Enter') commitDesc()
              if (e.key === 'Escape') {
                setDesc(entry.description)
                setEditingDesc(false)
              }
            }}
          />
        ) : (
          <p
            className="text-sm text-slate-800 dark:text-slate-200 truncate cursor-text"
            onClick={() => setEditingDesc(true)}
          >
            {desc || (
              <span className="text-slate-400 dark:text-slate-500 italic">No description</span>
            )}
          </p>
        )}
        {entry.task && (
          <p className="text-xs text-slate-500 dark:text-slate-400 mt-0.5 truncate">
            {entry.task.name}
          </p>
        )}
      </div>

      {/* Project badge */}
      {entry.project && (
        <span className={`hidden sm:inline text-xs font-medium px-2 py-0.5 rounded-md shrink-0 ${badgeColor}`}>
          {entry.project.name}
        </span>
      )}

      {/* Billable indicator + earnings */}
      <div className="w-[60px] shrink-0 flex items-center justify-end gap-1">
        {entry.isBillable ? (
          <>
            <DollarSign className="w-3.5 h-3.5 text-amber-500 dark:text-amber-400 shrink-0" strokeWidth={2} />
            {entry.earnings != null && (
              <span
                className="text-xs font-semibold text-amber-600 dark:text-amber-400 tabular-nums"
                style={{ fontFamily: "'JetBrains Mono', monospace" }}
              >
                ${entry.earnings.toFixed(0)}
              </span>
            )}
          </>
        ) : null}
      </div>

      {/* Duration */}
      <span
        className="text-sm font-semibold text-slate-700 dark:text-slate-300 tabular-nums shrink-0 w-[52px] text-right"
        style={{ fontFamily: "'JetBrains Mono', monospace" }}
      >
        {formatDuration(entry.durationSeconds)}
      </span>

      {/* Action menu */}
      <div className="relative shrink-0 w-8">
        <button
          onClick={() => setMenuOpen(!menuOpen)}
          className="opacity-0 group-hover:opacity-100 transition-opacity p-1.5 rounded-lg text-slate-400 hover:text-slate-600 dark:hover:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-700"
        >
          <MoreHorizontal className="w-4 h-4" strokeWidth={1.75} />
        </button>
        {menuOpen && (
          <>
            <div className="fixed inset-0 z-10" onClick={() => setMenuOpen(false)} />
            <div
              className={[
                'absolute right-0 z-20 bg-white dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl shadow-lg overflow-hidden w-32',
                // Flip the menu upward on the last row so the panel's outer
                // overflow-hidden doesn't clip it.
                isLast ? 'bottom-full mb-1' : 'top-full mt-1',
              ].join(' ')}
            >
              <button
                onClick={() => {
                  setEditingDesc(true)
                  setMenuOpen(false)
                }}
                className="w-full flex items-center gap-2.5 px-3 py-2.5 text-sm text-slate-700 dark:text-slate-300 hover:bg-slate-50 dark:hover:bg-slate-700 transition-colors"
              >
                <Pencil className="w-3.5 h-3.5" strokeWidth={1.75} />
                Edit
              </button>
              <button
                onClick={() => {
                  onDelete?.()
                  setMenuOpen(false)
                }}
                className="w-full flex items-center gap-2.5 px-3 py-2.5 text-sm text-red-600 dark:text-red-400 hover:bg-red-50 dark:hover:bg-red-500/10 transition-colors"
              >
                <Trash2 className="w-3.5 h-3.5" strokeWidth={1.75} />
                Delete
              </button>
            </div>
          </>
        )}
      </div>
    </div>
  )
}
