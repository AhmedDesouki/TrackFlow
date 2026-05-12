import { useState } from 'react'
import { ChevronDown, ChevronRight, AlertTriangle, Calendar, Plus } from 'lucide-react'
import type { Project, Task, ProjectStatus, ProjectsAndClientsProps } from '../types'
import { TaskRow } from './TaskRow'

const STATUS_CONFIG: Record<ProjectStatus, { label: string; cls: string }> = {
  active:    { label: 'Active',    cls: 'bg-violet-100 text-violet-700 dark:bg-violet-950/50 dark:text-violet-300' },
  'on-hold': { label: 'On Hold',  cls: 'bg-amber-100  text-amber-700  dark:bg-amber-950/50  dark:text-amber-300'  },
  completed: { label: 'Completed', cls: 'bg-slate-100  text-slate-600  dark:bg-slate-800     dark:text-slate-400'  },
  archived:  { label: 'Archived',  cls: 'bg-slate-100  text-slate-400  dark:bg-slate-900     dark:text-slate-600'  },
}

function burnBarColor(pct: number) {
  if (pct >= 100) return 'bg-red-500'
  if (pct >= 80)  return 'bg-amber-500'
  return 'bg-violet-500 dark:bg-violet-400'
}

function fmtBudget(p: Project) {
  return p.budget.type === 'money'
    ? `$${p.budget.amount.toLocaleString()}`
    : `${p.budget.amount}h`
}

function fmtLogged(p: Project) {
  return p.budget.type === 'money'
    ? `$${p.loggedAmount.toLocaleString()}`
    : `${p.loggedHours}h`
}

interface ProjectCardProps {
  project: Project
  onUpdateStatus?: (status: ProjectStatus) => void
  onCreateTask?: (task: Omit<Task, 'id' | 'loggedHours'>) => void
  onUpdateTask?: ProjectsAndClientsProps['onUpdateTask']
}

export function ProjectCard({ project, onUpdateStatus, onCreateTask, onUpdateTask }: ProjectCardProps) {
  const [tasksOpen, setTasksOpen]   = useState(false)
  const [statusOpen, setStatusOpen] = useState(false)

  const cfg      = STATUS_CONFIG[project.status]
  const barColor = burnBarColor(project.health.burnPercent)
  const isWarn   = project.health.burnPercent >= 80
  const isUrgent = project.health.daysUntilDeadline >= 0 && project.health.daysUntilDeadline <= 14
  const isPast   = project.health.daysUntilDeadline < 0

  const doneTasks       = project.tasks.filter(t => t.status === 'done').length
  const inProgressTasks = project.tasks.filter(t => t.status === 'in-progress').length

  return (
    <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-200 dark:border-slate-800 overflow-visible">
      <div className="p-4">
        {/* Header row */}
        <div className="flex items-start gap-2 mb-3">
          <div className="flex-1 min-w-0">
            <h4
              className="text-sm font-semibold text-slate-900 dark:text-white leading-snug"
              style={{ fontFamily: "'Space Grotesk', sans-serif" }}
            >
              {project.name}
            </h4>
            {project.description && (
              <p className="text-xs text-slate-400 dark:text-slate-500 mt-0.5 line-clamp-1">
                {project.description}
              </p>
            )}
          </div>

          {/* Status dropdown */}
          <div className="relative shrink-0">
            <button
              onClick={() => setStatusOpen(v => !v)}
              className={`flex items-center gap-1 px-2 py-0.5 rounded-full text-xs font-semibold transition-opacity hover:opacity-75 ${cfg.cls}`}
            >
              {cfg.label}
              <ChevronDown className="w-3 h-3" strokeWidth={2.25} />
            </button>
            {statusOpen && (
              <>
                <div className="fixed inset-0 z-10" onClick={() => setStatusOpen(false)} />
                <div className="absolute right-0 top-full mt-1 z-20 bg-white dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-lg shadow-xl py-1 min-w-32">
                  {(Object.entries(STATUS_CONFIG) as [ProjectStatus, typeof STATUS_CONFIG[ProjectStatus]][]).map(([s, c]) => (
                    <button
                      key={s}
                      onClick={() => { onUpdateStatus?.(s); setStatusOpen(false) }}
                      className={`w-full text-left px-3 py-1.5 text-xs font-medium hover:bg-slate-50 dark:hover:bg-slate-700 transition-colors ${
                        s === project.status ? 'text-violet-700 dark:text-violet-300' : 'text-slate-700 dark:text-slate-200'
                      }`}
                    >
                      {c.label}
                    </button>
                  ))}
                </div>
              </>
            )}
          </div>
        </div>

        {/* Budget burn bar */}
        <div className="mb-3">
          <div className="flex items-center justify-between mb-1">
            <span className="text-[11px] text-slate-500 dark:text-slate-400 font-medium">Budget</span>
            <div className="flex items-center gap-1.5">
              {isWarn && <AlertTriangle className="w-3 h-3 text-amber-500" strokeWidth={2} />}
              <span className={`text-[11px] font-semibold tabular-nums ${
                project.health.burnPercent >= 100 ? 'text-red-600 dark:text-red-400' :
                isWarn ? 'text-amber-600 dark:text-amber-400' : 'text-slate-700 dark:text-slate-300'
              }`}>
                {fmtLogged(project)} / {fmtBudget(project)}
              </span>
              <span className="text-[11px] text-slate-400 dark:text-slate-500">
                ({project.health.burnPercent}%)
              </span>
            </div>
          </div>
          <div className="h-1.5 bg-slate-100 dark:bg-slate-800 rounded-full overflow-hidden">
            <div
              className={`h-full rounded-full transition-all duration-500 ${barColor}`}
              style={{ width: `${Math.min(project.health.burnPercent, 100)}%` }}
            />
          </div>
        </div>

        {/* Meta row */}
        <div className="flex items-center gap-3 flex-wrap text-xs">
          {/* Deadline */}
          <div className={`flex items-center gap-1 ${
            isPast ? 'text-slate-400 dark:text-slate-600' :
            isUrgent ? 'text-amber-600 dark:text-amber-400 font-medium' :
            'text-slate-500 dark:text-slate-400'
          }`}>
            <Calendar className="w-3 h-3 shrink-0" strokeWidth={1.75} />
            {isPast
              ? 'Completed'
              : project.health.daysUntilDeadline === 0
              ? 'Due today'
              : `${project.health.daysUntilDeadline}d left`}
          </div>

          {/* Rate */}
          <span className="text-slate-400 dark:text-slate-500 font-mono">
            ${project.hourlyRate}/hr
          </span>

          {/* Team avatars */}
          {project.teamMembers.length > 0 && (
            <div className="ml-auto flex -space-x-1.5">
              {project.teamMembers.slice(0, 4).map(member => (
                <div
                  key={member}
                  className="w-5 h-5 rounded-full bg-slate-200 dark:bg-slate-700 border-2 border-white dark:border-slate-900 flex items-center justify-center"
                  title={member}
                >
                  <span className="text-[9px] font-bold text-slate-600 dark:text-slate-300 leading-none">
                    {member.charAt(0)}
                  </span>
                </div>
              ))}
              {project.teamMembers.length > 4 && (
                <div className="w-5 h-5 rounded-full bg-violet-100 dark:bg-violet-950/60 border-2 border-white dark:border-slate-900 flex items-center justify-center">
                  <span className="text-[9px] font-bold text-violet-600 dark:text-violet-400 leading-none">
                    +{project.teamMembers.length - 4}
                  </span>
                </div>
              )}
            </div>
          )}
        </div>
      </div>

      {/* Tasks toggle */}
      <div className="border-t border-slate-100 dark:border-slate-800/80">
        {project.tasks.length > 0 ? (
          <button
            onClick={() => setTasksOpen(v => !v)}
            className="w-full flex items-center gap-2 px-4 py-2.5 text-xs text-slate-500 dark:text-slate-400 hover:text-slate-700 dark:hover:text-slate-200 hover:bg-slate-50 dark:hover:bg-slate-800/40 transition-colors"
          >
            {tasksOpen
              ? <ChevronDown className="w-3.5 h-3.5 shrink-0" strokeWidth={2} />
              : <ChevronRight className="w-3.5 h-3.5 shrink-0" strokeWidth={2} />
            }
            <span className="font-medium">{project.tasks.length} task{project.tasks.length !== 1 ? 's' : ''}</span>
            <span className="ml-auto flex items-center gap-1.5 text-[11px]">
              <span className="text-emerald-500">{doneTasks} done</span>
              {inProgressTasks > 0 && (
                <>
                  <span className="text-slate-300 dark:text-slate-700">·</span>
                  <span className="text-violet-500">{inProgressTasks} in progress</span>
                </>
              )}
            </span>
          </button>
        ) : (
          <button
            onClick={() => onCreateTask?.({ projectId: project.id, name: '', type: 'deliverable', status: 'open', billable: true, assignee: null, dueDate: null })}
            className="flex items-center gap-1.5 px-4 py-2.5 text-xs text-slate-400 dark:text-slate-500 hover:text-violet-600 dark:hover:text-violet-400 transition-colors"
          >
            <Plus className="w-3.5 h-3.5" strokeWidth={2} />
            Add task
          </button>
        )}
      </div>

      {/* Expanded tasks */}
      {tasksOpen && project.tasks.length > 0 && (
        <div className="border-t border-slate-100 dark:border-slate-800/60 divide-y divide-slate-100 dark:divide-slate-800/40">
          {project.tasks.map(task => (
            <TaskRow
              key={task.id}
              task={task}
              onUpdateTask={updates => onUpdateTask?.(task.id, updates)}
            />
          ))}
          <div className="px-4 py-2">
            <button
              onClick={() => onCreateTask?.({ projectId: project.id, name: '', type: 'deliverable', status: 'open', billable: true, assignee: null, dueDate: null })}
              className="flex items-center gap-1.5 text-xs text-slate-400 dark:text-slate-500 hover:text-violet-600 dark:hover:text-violet-400 transition-colors"
            >
              <Plus className="w-3.5 h-3.5" strokeWidth={2} />
              Add task
            </button>
          </div>
        </div>
      )}
    </div>
  )
}
