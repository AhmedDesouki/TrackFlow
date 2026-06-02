// ─── Shared References ───────────────────────────────────────────────────────

export interface ProjectRef {
  id: string
  name: string
  color: string
}

export interface TaskRef {
  id: string
  name: string
}

// ─── Active Timer ─────────────────────────────────────────────────────────────

export interface ActiveTimer {
  id: string
  isRunning: boolean
  startedAt: string
  elapsedSeconds: number
  description: string
  project: ProjectRef | null
  task: TaskRef | null
  isBillable: boolean
  hourlyRate: number | null
}

// ─── Time Entries ─────────────────────────────────────────────────────────────

export interface TimeEntry {
  id: string
  startedAt: string
  endedAt: string
  durationSeconds: number
  description: string
  project: ProjectRef | null
  task: TaskRef | null
  isBillable: boolean
  hourlyRate: number | null
  earnings: number | null
}

// ─── Gap Suggestions ──────────────────────────────────────────────────────────

export interface GapSuggestion {
  id: string
  afterEntryId: string | null
  beforeEntryId: string | null
  startedAt: string
  endedAt: string
  durationSeconds: number
  label: string
}

// ─── Projects & Tasks (for selectors) ────────────────────────────────────────

export interface TaskOption {
  id: string
  name: string
  isBillable: boolean
}

export interface ProjectOption {
  id: string
  name: string
  client: string | null
  color: string
  defaultRate: number | null
  tasks: TaskOption[]
}

// ─── Insights Summary ─────────────────────────────────────────────────────────

export interface InsightsSummary {
  date: string
  totalSeconds: number
  billableSeconds: number
  nonBillableSeconds: number
  billableRatio: number
  estimatedEarnings: number
  activeTimerIncluded: boolean
  currency: string
}

// ─── Timesheet ────────────────────────────────────────────────────────────────

export interface TimesheetRow {
  project: ProjectRef
  task: TaskRef | null
  hours: number[]
  isBillable: boolean
}

export interface TimesheetWeek {
  weekStarting: string
  days: string[]
  rows: TimesheetRow[]
}

// ─── Component Props ──────────────────────────────────────────────────────────

export interface TimeTrackerProps {
  activeTimer: ActiveTimer | null
  timeEntries: TimeEntry[]
  gapSuggestions: GapSuggestion[]
  projects: ProjectOption[]
  insightsSummary: InsightsSummary
  timesheetWeek: TimesheetWeek

  /** Start the timer (optionally pre-assigned to a project/task) */
  onTimerStart?: (projectId?: string, taskId?: string) => void
  /** Stop the currently running timer and save the entry */
  onTimerStop?: () => void
  /** Update a field on the active timer without stopping it */
  onTimerUpdate?: (patch: Partial<Pick<ActiveTimer, 'description' | 'project' | 'task' | 'isBillable'>>) => void

  /** Create a new manual time entry */
  onEntryCreate?: (entry: Omit<TimeEntry, 'id' | 'earnings'>) => void
  /** Save an inline edit to a completed time entry */
  onEntryUpdate?: (id: string, patch: Partial<TimeEntry>) => void
  /** Delete a time entry from the timeline */
  onEntryDelete?: (id: string) => void

  /** Log time for a detected gap (quick-log action on the gap card) */
  onGapLog?: (gapId: string, entry: Omit<TimeEntry, 'id' | 'earnings'>) => void
  /** Dismiss a gap suggestion without logging */
  onGapDismiss?: (gapId: string) => void

  /** Save an edited hour value in the timesheet grid */
  onTimesheetCellUpdate?: (rowIndex: number, dayIndex: number, hours: number) => void

  /** Initial tab to display on mount (default: 'tracker') */
  initialTab?: 'tracker' | 'timesheet'
  /** Called whenever the active tab changes */
  onTabChange?: (tab: 'tracker' | 'timesheet') => void
}
