import { describe, it, expect, vi } from 'vitest'
import { renderHook, act, waitFor } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { createElement } from 'react'
import { qk } from '../../hooks/queryKeys'

vi.mock('../../api/timeTracker', () => ({
  stopTimer: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  startTimer: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  updateTimer: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  getActiveTimer: vi.fn().mockResolvedValue({ kind: 'ok', value: null }),
  listTimeEntries: vi.fn().mockResolvedValue({ kind: 'ok', value: [] }),
  listProjects: vi.fn().mockResolvedValue({ kind: 'ok', value: [] }),
  getInsightsToday: vi.fn().mockResolvedValue({ kind: 'ok', value: null }),
  getGapsToday: vi.fn().mockResolvedValue({ kind: 'ok', value: [] }),
  getTimesheetWeek: vi.fn().mockResolvedValue({ kind: 'ok', value: null }),
  createTimeEntry: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  updateTimeEntry: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  deleteTimeEntry: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  createProject: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  updateProject: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  deleteProject: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  createTask: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  updateTask: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  deleteTask: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  dismissGap: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
}))

vi.mock('../../api/projectsAndClients/projects', () => ({
  createProject: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  updateProject: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
}))

vi.mock('../../api/projectsAndClients/tasks', () => ({
  createTask: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
  updateTask: vi.fn().mockResolvedValue({ kind: 'ok', value: {} }),
}))

vi.mock('../../auth/AuthContext', () => ({
  useAuth: () => ({
    session: {
      accessToken: 'tok', userId: 'uid', email: 'u@e.com',
      tokenType: 'Bearer', expiresAt: new Date(Date.now() + 3600_000),
    },
  }),
}))

vi.mock('../../lib/timezone', () => ({
  detectTimeZone: () => 'UTC',
  todayLocalDate: () => '2026-01-01',
  currentMondayLocalDate: () => '2026-01-01',
}))

function makeWrapper(qc: QueryClient) {
  return ({ children }: { children: React.ReactNode }) =>
    createElement(QueryClientProvider, { client: qc }, children)
}

function containsDashboardKey(invalidateSpy: ReturnType<typeof vi.spyOn>) {
  return invalidateSpy.mock.calls.some((c) => {
    const key = (c[0] as { queryKey: unknown[] }).queryKey
    return JSON.stringify(key) === JSON.stringify(qk.dashboard())
  })
}

describe('dashboard invalidation — R-019', () => {
  it('useTimerMutations.startMutation invalidates dashboard', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    const spy = vi.spyOn(qc, 'invalidateQueries')
    const { useTimerMutations } = await import('../../hooks/useTimeTracker')
    const { result } = renderHook(() => useTimerMutations(), { wrapper: makeWrapper(qc) })
    await act(async () => { result.current.startMutation.mutate({}) })
    await waitFor(() => expect(result.current.startMutation.isSuccess).toBe(true))
    expect(containsDashboardKey(spy)).toBe(true)
  })

  it('useTimerMutations.stopMutation invalidates dashboard', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    const spy = vi.spyOn(qc, 'invalidateQueries')
    const { useTimerMutations } = await import('../../hooks/useTimeTracker')
    const { result } = renderHook(() => useTimerMutations(), { wrapper: makeWrapper(qc) })
    await act(async () => { result.current.stopMutation.mutate() })
    await waitFor(() => expect(result.current.stopMutation.isSuccess).toBe(true))
    expect(containsDashboardKey(spy)).toBe(true)
  })

  it('useTimerMutations.updateMutation invalidates dashboard', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    const spy = vi.spyOn(qc, 'invalidateQueries')
    const { useTimerMutations } = await import('../../hooks/useTimeTracker')
    const { result } = renderHook(() => useTimerMutations(), { wrapper: makeWrapper(qc) })
    await act(async () => { result.current.updateMutation.mutate({}) })
    await waitFor(() => expect(result.current.updateMutation.isSuccess).toBe(true))
    expect(containsDashboardKey(spy)).toBe(true)
  })

  it('useTimeEntryMutations.createMutation invalidates dashboard', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    const spy = vi.spyOn(qc, 'invalidateQueries')
    const { useTimeEntryMutations } = await import('../../hooks/useTimeTracker')
    const { result } = renderHook(() => useTimeEntryMutations(), { wrapper: makeWrapper(qc) })
    await act(async () => { result.current.createMutation.mutate({ date: '2026-01-01', startTime: '09:00', endTime: '10:00', tz: 'UTC' }) })
    await waitFor(() => expect(result.current.createMutation.isSuccess).toBe(true))
    expect(containsDashboardKey(spy)).toBe(true)
  })

  it('useTimeEntryMutations.updateMutation invalidates dashboard', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    const spy = vi.spyOn(qc, 'invalidateQueries')
    const { useTimeEntryMutations } = await import('../../hooks/useTimeTracker')
    const { result } = renderHook(() => useTimeEntryMutations(), { wrapper: makeWrapper(qc) })
    await act(async () => { result.current.updateMutation.mutate({ id: 'e1', body: {} }) })
    await waitFor(() => expect(result.current.updateMutation.isSuccess).toBe(true))
    expect(containsDashboardKey(spy)).toBe(true)
  })

  it('useTimeEntryMutations.deleteMutation invalidates dashboard', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    const spy = vi.spyOn(qc, 'invalidateQueries')
    const { useTimeEntryMutations } = await import('../../hooks/useTimeTracker')
    const { result } = renderHook(() => useTimeEntryMutations(), { wrapper: makeWrapper(qc) })
    await act(async () => { result.current.deleteMutation.mutate('e1') })
    await waitFor(() => expect(result.current.deleteMutation.isSuccess).toBe(true))
    expect(containsDashboardKey(spy)).toBe(true)
  })

  it('useCreateProject invalidates dashboard', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    const spy = vi.spyOn(qc, 'invalidateQueries')
    const { useCreateProject } = await import('../../hooks/useProjectMutations')
    const { result } = renderHook(() => useCreateProject('client-1'), { wrapper: makeWrapper(qc) })
    await act(async () => { result.current.mutate({ name: 'P', budget: { type: 'time', amount: 40 }, hourlyRate: 0, startDate: '2026-01-01', deadline: '2026-12-31' }) })
    await waitFor(() => expect(result.current.isSuccess).toBe(true))
    expect(containsDashboardKey(spy)).toBe(true)
  })

  it('useUpdateProject invalidates dashboard', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    const spy = vi.spyOn(qc, 'invalidateQueries')
    const { useUpdateProject } = await import('../../hooks/useProjectMutations')
    const { result } = renderHook(() => useUpdateProject('client-1'), { wrapper: makeWrapper(qc) })
    await act(async () => { result.current.mutate({ projectId: 'p1', patch: { name: 'Updated' } }) })
    await waitFor(() => expect(result.current.isSuccess).toBe(true))
    expect(containsDashboardKey(spy)).toBe(true)
  })

  it('useCreateTask invalidates dashboard', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    const spy = vi.spyOn(qc, 'invalidateQueries')
    const { useCreateTask } = await import('../../hooks/useTaskMutations')
    const { result } = renderHook(() => useCreateTask('client-1', 'project-1'), { wrapper: makeWrapper(qc) })
    await act(async () => { result.current.mutate({ name: 'T', type: 'category' }) })
    await waitFor(() => expect(result.current.isSuccess).toBe(true))
    expect(containsDashboardKey(spy)).toBe(true)
  })

  it('useUpdateTask invalidates dashboard', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    const spy = vi.spyOn(qc, 'invalidateQueries')
    const { useUpdateTask } = await import('../../hooks/useTaskMutations')
    const { result } = renderHook(() => useUpdateTask('client-1'), { wrapper: makeWrapper(qc) })
    await act(async () => { result.current.mutate({ taskId: 't1', patch: { status: 'in-progress' } }) })
    await waitFor(() => expect(result.current.isSuccess).toBe(true))
    expect(containsDashboardKey(spy)).toBe(true)
  })
})
