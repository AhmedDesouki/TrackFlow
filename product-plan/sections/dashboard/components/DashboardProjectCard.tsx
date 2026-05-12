import type { ActiveProject } from '../types'

const ACCENT_COLORS: Record<string, { bar: string; text: string; badge: string }> = {
  violet: { bar: 'bg-violet-500', text: 'text-violet-600 dark:text-violet-400', badge: 'bg-violet-500/10 text-violet-700 dark:text-violet-300' },
  blue: { bar: 'bg-blue-500', text: 'text-blue-600 dark:text-blue-400', badge: 'bg-blue-500/10 text-blue-700 dark:text-blue-300' },
  emerald: { bar: 'bg-emerald-500', text: 'text-emerald-600 dark:text-emerald-400', badge: 'bg-emerald-500/10 text-emerald-700 dark:text-emerald-300' },
  amber: { bar: 'bg-amber-500', text: 'text-amber-600 dark:text-amber-400', badge: 'bg-amber-500/10 text-amber-700 dark:text-amber-300' },
  red: { bar: 'bg-red-500', text: 'text-red-600 dark:text-red-400', badge: 'bg-red-500/10 text-red-700 dark:text-red-300' },
}

interface DashboardProjectCardProps {
  project: ActiveProject
  onViewProject?: (projectId: string) => void
}

export function DashboardProjectCard({ project, onViewProject }: DashboardProjectCardProps) {
  const { health } = project
  const accent = ACCENT_COLORS[project.colorAccent] ?? ACCENT_COLORS.violet

  const burnColor =
    health.isOverBudget || health.burnPercent >= 100
      ? 'bg-red-500'
      : health.burnPercent >= 80
      ? 'bg-amber-500'
      : accent.bar

  const deadlineLabel =
    health.daysUntilDeadline < 0
      ? `${Math.abs(health.daysUntilDeadline)}d overdue`
      : health.daysUntilDeadline === 0
      ? 'Due today'
      : `${health.daysUntilDeadline}d left`

  const deadlineColor =
    health.daysUntilDeadline < 0
      ? 'bg-red-500/10 text-red-600 dark:text-red-400'
      : health.daysUntilDeadline <= 14
      ? 'bg-amber-500/10 text-amber-600 dark:text-amber-400'
      : 'bg-slate-100 dark:bg-slate-800 text-slate-500 dark:text-slate-400'

  const budgetLabel =
    project.budget.type === 'money'
      ? `$${project.loggedAmount.toLocaleString()} / $${project.budget.amount.toLocaleString()}`
      : `${project.loggedHours}h / ${project.budget.amount}h`

  const initials = project.teamMembers
    .slice(0, 3)
    .map(name => name.split(' ').map(n => n[0]).join(''))

  return (
    <button
      onClick={() => onViewProject?.(project.id)}
      className="w-full text-left rounded-2xl bg-white dark:bg-slate-900 border border-slate-100 dark:border-slate-800 p-4 hover:border-slate-200 dark:hover:border-slate-700 hover:shadow-sm transition-all group"
    >
      {/* Header */}
      <div className="flex items-start justify-between gap-2 mb-3">
        <div className="min-w-0">
          <p
            className="text-sm font-semibold text-slate-900 dark:text-white truncate group-hover:text-violet-700 dark:group-hover:text-violet-300 transition-colors"
            style={{ fontFamily: "'Space Grotesk', sans-serif" }}
          >
            {project.name}
          </p>
          <p className="text-xs text-slate-400 dark:text-slate-500 truncate">{project.clientName}</p>
        </div>
        <span className={`shrink-0 text-[11px] font-semibold px-2 py-0.5 rounded-full ${deadlineColor}`}>
          {deadlineLabel}
        </span>
      </div>

      {/* Budget burn bar */}
      <div className="mb-2">
        <div className="flex items-center justify-between mb-1">
          <span className="text-[11px] text-slate-400 dark:text-slate-500">{budgetLabel}</span>
          <span
            className={`text-[11px] font-semibold ${
              health.isOverBudget || health.burnPercent >= 100
                ? 'text-red-600 dark:text-red-400'
                : health.burnPercent >= 80
                ? 'text-amber-600 dark:text-amber-400'
                : 'text-slate-600 dark:text-slate-400'
            }`}
          >
            {health.burnPercent}%
          </span>
        </div>
        <div className="h-1.5 bg-slate-100 dark:bg-slate-800 rounded-full overflow-hidden">
          <div
            className={`h-full rounded-full transition-all ${burnColor}`}
            style={{ width: `${Math.min(health.burnPercent, 100)}%` }}
          />
        </div>
      </div>

      {/* Footer: team avatars + rate */}
      <div className="flex items-center justify-between mt-3">
        <div className="flex -space-x-1.5">
          {initials.map((init, i) => (
            <div
              key={i}
              className="w-6 h-6 rounded-full bg-slate-200 dark:bg-slate-700 border-2 border-white dark:border-slate-900 flex items-center justify-center"
            >
              <span className="text-[9px] font-bold text-slate-600 dark:text-slate-300">{init}</span>
            </div>
          ))}
          {project.teamMembers.length > 3 && (
            <div className="w-6 h-6 rounded-full bg-slate-100 dark:bg-slate-800 border-2 border-white dark:border-slate-900 flex items-center justify-center">
              <span className="text-[9px] font-medium text-slate-400">+{project.teamMembers.length - 3}</span>
            </div>
          )}
        </div>
        <span className={`text-[11px] font-semibold ${accent.text}`}>
          ${project.hourlyRate}/hr
        </span>
      </div>
    </button>
  )
}
