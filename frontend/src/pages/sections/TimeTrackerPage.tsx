import { useSearchParams } from 'react-router-dom'
import { TimeTracker } from '../../../../product-plan/sections/time-tracker/components'
import { ManageProjectsModal } from './ManageProjectsModal'
import { ConfirmCellReplaceDialog } from '../time-tracker/ConfirmCellReplaceDialog'
import type {
  ActiveTimer,
  TimeEntry,
  InsightsSummary,
  GapSuggestion,
  ProjectOption,
  TimesheetWeek,
} from '../../../../product-plan/sections/time-tracker/types'
import {
  useActiveTimer,
  useTimeEntries,
  useProjects,
  useInsightsToday,
  useGapsToday,
  useTimesheetWeek,
  useTimerMutations,
  useTimeEntryMutations,
  useGapMutations,
} from '../../hooks/useTimeTracker'
import { useTimesheetMutations } from '../../hooks/useTimesheetMutations'
import { todayLocalDate, currentMondayLocalDate, detectTimeZone } from '../../lib/timezone'

const tz = detectTimeZone()

const FALLBACK_INSIGHTS: InsightsSummary = {
  date: todayLocalDate(),
  totalSeconds: 0,
  billableSeconds: 0,
  nonBillableSeconds: 0,
  billableRatio: 0,
  estimatedEarnings: 0,
  activeTimerIncluded: false,
  currency: 'USD',
}

const FALLBACK_TIMESHEET: TimesheetWeek = {
  weekStarting: currentMondayLocalDate(),
  days: ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'],
  rows: [],
}

export function TimeTrackerPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const viewParam = searchParams.get('view')
  const initialTab: 'tracker' | 'timesheet' =
    viewParam === 'timesheet' ? 'timesheet' : 'tracker'
  // Pass includeInactive so archived projects stay selectable when ?includeInactive=true is set
  const includeInactive = searchParams.get('includeInactive') === 'true'

  const timerQuery = useActiveTimer()
  const entriesQuery = useTimeEntries()
  const projectsQuery = useProjects(includeInactive)
  const insightsQuery = useInsightsToday()
  const gapsQuery = useGapsToday()
  const timesheetQuery = useTimesheetWeek()

  const { startMutation, stopMutation, updateMutation: updateTimerMutation } = useTimerMutations()
  const { createMutation: createEntryMutation, updateMutation: updateEntryMutation, deleteMutation: deleteEntryMutation } = useTimeEntryMutations()
  const { dismissMutation } = useGapMutations()
  const { updateCellMutation, confirmDialogState } = useTimesheetMutations()

  const activeTimer: ActiveTimer | null = timerQuery.data ?? null
  const timeEntries: TimeEntry[] = entriesQuery.data ?? []
  const projects: ProjectOption[] = projectsQuery.data ?? []
  const insightsSummary: InsightsSummary = insightsQuery.data ?? FALLBACK_INSIGHTS
  const gapSuggestions: GapSuggestion[] = gapsQuery.data ?? []
  const timesheetWeek: TimesheetWeek = timesheetQuery.data ?? FALLBACK_TIMESHEET

  return (
    <>
    <ManageProjectsModal open={false} onClose={() => {}} />
    <ConfirmCellReplaceDialog
      isOpen={confirmDialogState.isOpen}
      candidateCount={confirmDialogState.candidateCount}
      onConfirm={confirmDialogState.onConfirm}
      onCancel={confirmDialogState.onCancel}
    />
    <TimeTracker
      activeTimer={activeTimer}
      timeEntries={timeEntries}
      gapSuggestions={gapSuggestions}
      projects={projects}
      insightsSummary={insightsSummary}
      timesheetWeek={timesheetWeek}
      initialTab={initialTab}
      onTabChange={(tab) => {
        setSearchParams({ view: tab }, { replace: true })
      }}
      onTimerStart={(projectId, taskId) => {
        startMutation.mutate({ projectId: projectId ?? null, taskId: taskId ?? null })
      }}
      onTimerStop={() => {
        stopMutation.mutate()
      }}
      onTimerUpdate={(patch) => {
        updateTimerMutation.mutate({
          description: patch.description,
          projectId: patch.project?.id ?? null,
          taskId: patch.task?.id ?? null,
          isBillable: patch.isBillable,
        })
      }}
      onEntryCreate={(entry) => {
        createEntryMutation.mutate({
          startedAt: entry.startedAt,
          endedAt: entry.endedAt,
          description: entry.description,
          projectId: entry.project?.id ?? null,
          taskId: entry.task?.id ?? null,
          isBillable: entry.isBillable,
          hourlyRate: entry.hourlyRate,
        })
      }}
      onEntryUpdate={(id, patch) => {
        updateEntryMutation.mutate({
          id,
          body: {
            startedAt: patch.startedAt,
            endedAt: patch.endedAt,
            description: patch.description,
            projectId: patch.project?.id ?? null,
            taskId: patch.task?.id ?? null,
            isBillable: patch.isBillable,
            hourlyRate: patch.hourlyRate,
          },
        })
      }}
      onEntryDelete={(id) => {
        deleteEntryMutation.mutate(id)
      }}
      onGapDismiss={(gapId) => {
        dismissMutation.mutate(gapId)
      }}
      onGapLog={(gapId, entry) => {
        void gapId
        createEntryMutation.mutate({
          startedAt: entry.startedAt,
          endedAt: entry.endedAt,
          description: entry.description,
          projectId: entry.project?.id ?? null,
          taskId: entry.task?.id ?? null,
          isBillable: entry.isBillable,
          hourlyRate: entry.hourlyRate,
        })
      }}
      onTimesheetCellUpdate={(rowIndex, dayIndex, hours) => {
        const row = timesheetWeek.rows[rowIndex]
        if (!row) return
        const dayDate = new Date(timesheetWeek.weekStarting)
        dayDate.setDate(dayDate.getDate() + dayIndex)
        const y = dayDate.getFullYear()
        const mo = String(dayDate.getMonth() + 1).padStart(2, '0')
        const d = String(dayDate.getDate()).padStart(2, '0')
        updateCellMutation.mutate({
          projectId: row.project.id,
          taskId: row.task?.id ?? null,
          localDate: `${y}-${mo}-${d}`,
          timeZone: tz,
          hoursValue: hours,
        })
      }}
    />
    </>
  )
}
