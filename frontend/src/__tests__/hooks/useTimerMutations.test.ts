import { describe, it, expect, vi } from 'vitest'
import { renderHook, act, waitFor } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { createElement } from 'react'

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

describe('useTimerMutations — stopMutation invalidations (R-019)', () => {
  it('invalidates clientProjects, clientTimeSummary, and client after stopTimer succeeds', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    const invalidateSpy = vi.spyOn(qc, 'invalidateQueries')

    const { useTimerMutations } = await import('../../hooks/useTimeTracker')
    const { result } = renderHook(() => useTimerMutations(), { wrapper: makeWrapper(qc) })

    await act(async () => {
      result.current.stopMutation.mutate()
    })

    await waitFor(() => expect(result.current.stopMutation.isSuccess).toBe(true))

    const keys = invalidateSpy.mock.calls.map(c => (c[0] as { queryKey: unknown[] }).queryKey[0])

    expect(keys).toContain('clientProjects')
    expect(keys).toContain('clientTimeSummary')
    expect(keys).toContain('client')
    expect(keys).toContain('timer')
    expect(keys).toContain('time-entries')
  })
})
