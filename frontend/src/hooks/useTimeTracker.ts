import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '../auth/AuthContext'
import { qk } from './queryKeys'
import {
  getActiveTimer,
  listTimeEntries,
  listProjects,
  getInsightsToday,
  getGapsToday,
  getTimesheetWeek,
  startTimer,
  stopTimer,
  updateTimer,
  createTimeEntry,
  updateTimeEntry,
  deleteTimeEntry,
  createProject,
  updateProject,
  deleteProject,
  createTask,
  updateTask,
  deleteTask,
  dismissGap,
  type StartTimerBody,
  type UpdateTimerBody,
  type CreateTimeEntryBody,
  type UpdateTimeEntryBody,
  type CreateProjectBody,
  type UpdateProjectBody,
  type CreateTaskBody,
  type UpdateTaskBody,
} from '../api/timeTracker'
import { detectTimeZone, todayLocalDate, currentMondayLocalDate } from '../lib/timezone'

const tz = detectTimeZone()

export function useActiveTimer() {
  const { session } = useAuth()
  return useQuery({
    queryKey: ['timer'],
    queryFn: () => getActiveTimer(session!.accessToken),
    enabled: !!session,
    refetchInterval: 30_000,
    select: (res) => (res.kind === 'ok' ? res.value : null),
  })
}

export function useTimeEntries(localDate?: string) {
  const { session } = useAuth()
  const date = localDate ?? todayLocalDate()
  return useQuery({
    queryKey: ['time-entries', date, tz],
    queryFn: () => listTimeEntries(session!.accessToken, date, tz),
    enabled: !!session,
    select: (res) => (res.kind === 'ok' ? res.value : []),
  })
}

export function useProjects(includeInactive = false) {
  const { session } = useAuth()
  return useQuery({
    queryKey: ['projects', includeInactive],
    queryFn: () => listProjects(session!.accessToken, includeInactive),
    enabled: !!session,
    staleTime: 60_000,
    select: (res) => (res.kind === 'ok' ? res.value : []),
  })
}

export function useInsightsToday() {
  const { session } = useAuth()
  return useQuery({
    queryKey: ['insights', 'today', tz],
    queryFn: () => getInsightsToday(session!.accessToken, tz),
    enabled: !!session,
    refetchInterval: 60_000,
    select: (res) => (res.kind === 'ok' ? res.value : null),
  })
}

export function useGapsToday() {
  const { session } = useAuth()
  return useQuery({
    queryKey: ['gaps', 'today', tz],
    queryFn: () => getGapsToday(session!.accessToken, tz),
    enabled: !!session,
    refetchInterval: 60_000,
    select: (res) => (res.kind === 'ok' ? res.value : []),
  })
}

export function useTimesheetWeek(weekStarting?: string) {
  const { session } = useAuth()
  const week = weekStarting ?? currentMondayLocalDate()
  return useQuery({
    queryKey: ['timesheet', week, tz],
    queryFn: () => getTimesheetWeek(session!.accessToken, week, tz),
    enabled: !!session,
    select: (res) => (res.kind === 'ok' ? res.value : null),
  })
}

export function useTimerMutations() {
  const { session } = useAuth()
  const qc = useQueryClient()
  const token = session!.accessToken

  const startMutation = useMutation({
    mutationFn: (body: StartTimerBody) => startTimer(token, body),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['timer'] })
      void qc.invalidateQueries({ queryKey: qk.dashboard() })
    },
  })

  const stopMutation = useMutation({
    mutationFn: () => stopTimer(token),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['timer'] })
      void qc.invalidateQueries({ queryKey: ['time-entries'] })
      void qc.invalidateQueries({ queryKey: ['insights'] })
      void qc.invalidateQueries({ queryKey: ['clientTimeSummary'] })
      void qc.invalidateQueries({ queryKey: ['clientProjects'] })
      void qc.invalidateQueries({ queryKey: ['client'] })
      void qc.invalidateQueries({ queryKey: qk.dashboard() })
    },
  })

  const updateMutation = useMutation({
    mutationFn: (body: UpdateTimerBody) => updateTimer(token, body),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['timer'] })
      void qc.invalidateQueries({ queryKey: qk.dashboard() })
    },
  })

  return { startMutation, stopMutation, updateMutation }
}

export function useTimeEntryMutations() {
  const { session } = useAuth()
  const qc = useQueryClient()
  const token = session!.accessToken

  const createMutation = useMutation({
    mutationFn: (body: CreateTimeEntryBody) => createTimeEntry(token, body),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['time-entries'] })
      void qc.invalidateQueries({ queryKey: ['insights'] })
      void qc.invalidateQueries({ queryKey: ['clientTimeSummary'] })
      void qc.invalidateQueries({ queryKey: qk.dashboard() })
    },
  })

  const updateMutation = useMutation({
    mutationFn: ({ id, body }: { id: string; body: UpdateTimeEntryBody }) => updateTimeEntry(token, id, body),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['time-entries'] })
      void qc.invalidateQueries({ queryKey: ['insights'] })
      void qc.invalidateQueries({ queryKey: ['clientTimeSummary'] })
      void qc.invalidateQueries({ queryKey: qk.dashboard() })
    },
  })

  const deleteMutation = useMutation({
    mutationFn: (id: string) => deleteTimeEntry(token, id),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['time-entries'] })
      void qc.invalidateQueries({ queryKey: ['insights'] })
      void qc.invalidateQueries({ queryKey: ['gaps'] })
      void qc.invalidateQueries({ queryKey: ['clientTimeSummary'] })
      void qc.invalidateQueries({ queryKey: qk.dashboard() })
    },
  })

  return { createMutation, updateMutation, deleteMutation }
}

export function useProjectMutations() {
  const { session } = useAuth()
  const qc = useQueryClient()
  const token = session!.accessToken

  const createMutation = useMutation({
    mutationFn: (body: CreateProjectBody) => createProject(token, body),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['projects'] })
      void qc.invalidateQueries({ queryKey: ['clientProjects'] })
      void qc.invalidateQueries({ queryKey: ['client'] })
    },
  })

  const updateMutation = useMutation({
    mutationFn: ({ id, body }: { id: string; body: UpdateProjectBody }) => updateProject(token, id, body),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['projects'] })
      void qc.invalidateQueries({ queryKey: ['clientProjects'] })
      void qc.invalidateQueries({ queryKey: ['client'] })
    },
  })

  const deleteMutation = useMutation({
    mutationFn: (id: string) => deleteProject(token, id),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['projects'] })
      void qc.invalidateQueries({ queryKey: ['timer'] })
      void qc.invalidateQueries({ queryKey: ['clientProjects'] })
      void qc.invalidateQueries({ queryKey: ['client'] })
    },
  })

  const createTaskMutation = useMutation({
    mutationFn: ({ projectId, body }: { projectId: string; body: CreateTaskBody }) => createTask(token, projectId, body),
    onSuccess: () => { void qc.invalidateQueries({ queryKey: ['projects'] }) },
  })

  const updateTaskMutation = useMutation({
    mutationFn: ({ id, body }: { id: string; body: UpdateTaskBody }) => updateTask(token, id, body),
    onSuccess: () => { void qc.invalidateQueries({ queryKey: ['projects'] }) },
  })

  const deleteTaskMutation = useMutation({
    mutationFn: (id: string) => deleteTask(token, id),
    onSuccess: () => { void qc.invalidateQueries({ queryKey: ['projects'] }) },
  })

  return { createMutation, updateMutation, deleteMutation, createTaskMutation, updateTaskMutation, deleteTaskMutation }
}

export function useGapMutations() {
  const { session } = useAuth()
  const qc = useQueryClient()
  const token = session!.accessToken

  const dismissMutation = useMutation({
    mutationFn: (gapKey: string) => dismissGap(token, gapKey, tz),
    onSuccess: () => { void qc.invalidateQueries({ queryKey: ['gaps'] }) },
  })

  return { dismissMutation }
}

export { useTimesheetMutations } from './useTimesheetMutations'
