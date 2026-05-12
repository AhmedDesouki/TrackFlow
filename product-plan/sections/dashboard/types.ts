export type ActivityEventType = 'timer-start' | 'timer-stop' | 'time-entry' | 'project-status'
export type BudgetType = 'time' | 'money'
export type ActivitySeverity = 'info' | 'warning' | 'success'

export interface ActiveTimer {
  id: string
  projectId: string
  projectName: string
  clientName: string
  description: string
  startedAt: string // ISO 8601
  elapsedSeconds: number
  billable: boolean
  hourlyRate: number
}

export interface DaySummary {
  date: string // YYYY-MM-DD
  totalSeconds: number
  billableSeconds: number
  nonBillableSeconds: number
  estimatedEarnings: number
  goalPercent: number // 0–100, % of daily hours goal reached
}

export interface DayBreakdown {
  date: string // YYYY-MM-DD
  totalSeconds: number
  billableSeconds: number
}

export interface WeekSummary {
  weekStart: string
  weekEnd: string
  totalSeconds: number
  billableSeconds: number
  nonBillableSeconds: number
  estimatedEarnings: number
  dailyBreakdown: DayBreakdown[] // 7 entries, Mon–Sun
}

export interface Budget {
  type: BudgetType
  amount: number // hours when type=time, dollars when type=money
}

export interface ProjectHealth {
  burnPercent: number
  isOverBudget: boolean
  daysUntilDeadline: number // negative = overdue
}

export interface ActiveProject {
  id: string
  name: string
  clientName: string
  status: 'active'
  budget: Budget
  hourlyRate: number
  loggedHours: number
  loggedAmount: number
  billableHours: number
  deadline: string // YYYY-MM-DD
  teamMembers: string[]
  health: ProjectHealth
  colorAccent: string // Tailwind color name (e.g. 'violet', 'amber')
}

export interface ActivityEvent {
  id: string
  type: ActivityEventType
  timestamp: string // ISO 8601
  title: string
  description: string
  projectName: string | null
  clientName: string | null
  durationSeconds?: number // present on time-entry and timer-stop events
  billable?: boolean // present on time-entry and timer-start events
  severity?: ActivitySeverity // present on project-status events
}

export interface DashboardProps {
  activeTimer: ActiveTimer | null
  daySummary: DaySummary
  weekSummary: WeekSummary
  activeProjects: ActiveProject[]
  recentActivity: ActivityEvent[]
  /** Start a new timer — navigates to or opens the timer flow */
  onTimerStart?: () => void
  /** Stop the currently running timer */
  onTimerStop?: () => void
  /** Open the quick manual time-entry form */
  onLogTime?: () => void
  /** Navigate to invoice creation */
  onCreateInvoice?: () => void
  /** Navigate to a specific project's detail view */
  onViewProject?: (projectId: string) => void
  /** Navigate to the full activity log */
  onViewAllActivity?: () => void
}
