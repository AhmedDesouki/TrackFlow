import { getJson, postJson, patchJson, deleteRequest, type ApiResult } from './client'
import type {
  ActiveTimer,
  TimeEntry,
  ProjectOption,
  InsightsSummary,
  GapSuggestion,
  TimesheetWeek,
} from '../../../product-plan/sections/time-tracker/types'

// ─── Timer ────────────────────────────────────────────────────────────────────

export function getActiveTimer(token: string): Promise<ApiResult<ActiveTimer | null>> {
  return getJson<ActiveTimer | null>('/api/v1/timer', token)
}

export interface StartTimerBody {
  projectId?: string | null
  taskId?: string | null
  description?: string
  isBillable?: boolean
}

export function startTimer(token: string, body: StartTimerBody = {}): Promise<ApiResult<ActiveTimer>> {
  return postJson<ActiveTimer>('/api/v1/timer/start', body, token)
}

export function stopTimer(token: string): Promise<ApiResult<TimeEntry>> {
  return postJson<TimeEntry>('/api/v1/timer/stop', {}, token)
}

export interface UpdateTimerBody {
  description?: string
  projectId?: string | null
  taskId?: string | null
  isBillable?: boolean
  hourlyRate?: number | null
}

export function updateTimer(token: string, body: UpdateTimerBody): Promise<ApiResult<ActiveTimer>> {
  return patchJson<ActiveTimer>('/api/v1/timer', body, token)
}

// ─── Time Entries ─────────────────────────────────────────────────────────────

export function listTimeEntries(token: string, localDate: string, timeZone: string): Promise<ApiResult<TimeEntry[]>> {
  const params = new URLSearchParams({ localDate, timeZone })
  return getJson<TimeEntry[]>(`/api/v1/time-entries?${params}`, token)
}

export interface CreateTimeEntryBody {
  startedAt: string
  endedAt: string
  description?: string
  projectId?: string | null
  taskId?: string | null
  isBillable: boolean
  hourlyRate?: number | null
}

export function createTimeEntry(token: string, body: CreateTimeEntryBody): Promise<ApiResult<TimeEntry>> {
  return postJson<TimeEntry>('/api/v1/time-entries', body, token)
}

export interface UpdateTimeEntryBody {
  startedAt?: string
  endedAt?: string
  description?: string
  projectId?: string | null
  taskId?: string | null
  isBillable?: boolean
  hourlyRate?: number | null
}

export function updateTimeEntry(token: string, id: string, body: UpdateTimeEntryBody): Promise<ApiResult<TimeEntry>> {
  return patchJson<TimeEntry>(`/api/v1/time-entries/${id}`, body, token)
}

export function deleteTimeEntry(token: string, id: string): Promise<ApiResult<void>> {
  return deleteRequest(`/api/v1/time-entries/${id}`, token)
}

// ─── Projects ─────────────────────────────────────────────────────────────────

export function listProjects(token: string, includeInactive = false): Promise<ApiResult<ProjectOption[]>> {
  // includeInactive=true exposes archived projects so they remain selectable in the timer picker
  const qs = includeInactive ? '?includeInactive=true' : ''
  return getJson<ProjectOption[]>(`/api/v1/projects${qs}`, token)
}

export interface CreateProjectBody { name: string; color: string; defaultHourlyRate?: number | null }
export interface UpdateProjectBody { name?: string; color?: string; defaultHourlyRate?: number | null }

export function createProject(token: string, body: CreateProjectBody): Promise<ApiResult<ProjectOption>> {
  return postJson<ProjectOption>('/api/v1/projects', body, token)
}

export function updateProject(token: string, id: string, body: UpdateProjectBody): Promise<ApiResult<ProjectOption>> {
  return patchJson<ProjectOption>(`/api/v1/projects/${id}`, body, token)
}

export function deleteProject(token: string, id: string): Promise<ApiResult<void>> {
  return deleteRequest(`/api/v1/projects/${id}`, token)
}

// ─── Tasks ────────────────────────────────────────────────────────────────────

export interface CreateTaskBody { name: string; isBillable: boolean }
export interface UpdateTaskBody { name?: string; isBillable?: boolean }

export function createTask(token: string, projectId: string, body: CreateTaskBody): Promise<ApiResult<{ id: string; name: string; isBillable: boolean }>> {
  return postJson(`/api/v1/projects/${projectId}/tasks`, body, token)
}

export function updateTask(token: string, id: string, body: UpdateTaskBody): Promise<ApiResult<{ id: string; name: string; isBillable: boolean }>> {
  return patchJson(`/api/v1/tasks/${id}`, body, token)
}

export function deleteTask(token: string, id: string): Promise<ApiResult<void>> {
  return deleteRequest(`/api/v1/tasks/${id}`, token)
}

// ─── Insights ─────────────────────────────────────────────────────────────────

export function getInsightsToday(token: string, timeZone: string): Promise<ApiResult<InsightsSummary>> {
  const params = new URLSearchParams({ timeZone })
  return getJson<InsightsSummary>(`/api/v1/insights/today?${params}`, token)
}

// ─── Gaps ─────────────────────────────────────────────────────────────────────

export function getGapsToday(token: string, timeZone: string): Promise<ApiResult<GapSuggestion[]>> {
  const params = new URLSearchParams({ timeZone })
  return getJson<GapSuggestion[]>(`/api/v1/gaps/today?${params}`, token)
}

export function dismissGap(token: string, gapKey: string, timeZone: string): Promise<ApiResult<void>> {
  const params = new URLSearchParams({ timeZone })
  return postJson<void>(`/api/v1/gaps/${gapKey}/dismiss?${params}`, {}, token)
}

// ─── Timesheet ────────────────────────────────────────────────────────────────

export function getTimesheetWeek(token: string, weekStarting: string, timeZone: string): Promise<ApiResult<TimesheetWeek>> {
  const params = new URLSearchParams({ weekStarting, timeZone })
  return getJson<TimesheetWeek>(`/api/v1/timesheet?${params}`, token)
}

export interface UpdateTimesheetCellBody {
  projectId: string
  taskId?: string | null
  localDate: string
  timeZone: string
  hoursValue: number
  confirmedReplacementCount?: number
}

export function updateTimesheetCell(
  token: string,
  body: UpdateTimesheetCellBody,
): Promise<ApiResult<{ newEntryId: string | null; hoursValue: number; replacedEntryIds: string[] }>> {
  return patchJson('/api/v1/timesheet/cell', body, token)
}
