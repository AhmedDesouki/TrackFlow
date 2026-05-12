import type { Task, TaskStatus } from '../types'

const STATUS_CONFIG: Record<TaskStatus, { label: string; dot: string; text: string }> = {
  open: { label: 'Open', dot: 'bg-slate-300 dark:bg-slate-600', text: 'text-slate-400 dark:text-slate-500' },
  'in-progress': { label: 'In Progress', dot: 'bg-violet-500', text: 'text-violet-600 dark:text-violet-400' },
  done: { label: 'Done', dot: 'bg-emerald-500', text: 'text-emerald-600 dark:text-emerald-400' },
}

interface TaskRowProps {
  task: Task
  onUpdateTask?: (updates: Partial<Pick<Task, 'name' | 'status' | 'assignee' | 'billable' | 'estimatedHours' | 'dueDate'>>) => void
}

export function TaskRow({ task, onUpdateTask }: TaskRowProps) {
  const cfg = STATUS_CONFIG[task.status]
  const isOver = task.estimatedHours != null && task.loggedHours > task.estimatedHours

  return (
    <div className="px-4 py-2.5 flex items-center gap-3 hover:bg-slate-50 dark:hover:bg-slate-800/40 transition-colors group">
      {/* Status dot — clickable to cycle */}
      <button
        onClick={() => {
          const next: TaskStatus = task.status === 'open' ? 'in-progress' : task.status === 'in-progress' ? 'done' : 'open'
          onUpdateTask?.({ status: next })
        }}
        className={`w-2 h-2 rounded-full shrink-0 transition-transform hover:scale-125 ${cfg.dot}`}
        title={`Status: ${cfg.label} (click to change)`}
      />

      {/* Name + meta */}
      <div className="flex-1 min-w-0">
        <p className={`text-xs font-medium truncate leading-snug ${
          task.status === 'done'
            ? 'text-slate-400 dark:text-slate-600 line-through'
            : 'text-slate-700 dark:text-slate-200'
        }`}>
          {task.name}
        </p>
        <div className="flex items-center gap-1.5 mt-0.5">
          <span className={`text-[10px] font-medium ${cfg.text}`}>{cfg.label}</span>
          <span className="text-slate-200 dark:text-slate-700">·</span>
          <span className="text-[10px] text-slate-400 dark:text-slate-500 capitalize">
            {task.type}
          </span>
          {!task.billable && (
            <>
              <span className="text-slate-200 dark:text-slate-700">·</span>
              <span className="text-[10px] text-slate-400 dark:text-slate-500">Non-billable</span>
            </>
          )}
        </div>
      </div>

      {/* Assignee avatar */}
      {task.assignee && (
        <div
          className="w-5 h-5 rounded-full bg-slate-200 dark:bg-slate-700 flex items-center justify-center shrink-0"
          title={task.assignee}
        >
          <span className="text-[9px] font-bold text-slate-600 dark:text-slate-300 leading-none">
            {task.assignee.charAt(0)}
          </span>
        </div>
      )}

      {/* Hours logged / estimated */}
      {task.estimatedHours != null && (
        <span className={`text-[10px] font-mono shrink-0 tabular-nums ${
          isOver ? 'text-amber-600 dark:text-amber-400' : 'text-slate-400 dark:text-slate-500'
        }`}>
          {task.loggedHours}h / {task.estimatedHours}h
        </span>
      )}
    </div>
  )
}
