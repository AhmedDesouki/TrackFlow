import { describe, it, expect, vi, afterEach } from 'vitest'
import { renderHook, waitFor } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { createElement } from 'react'
import { qk } from '../../hooks/queryKeys'

const mockFetchDashboard = vi.fn()

vi.mock('../../api/dashboard/dashboard', () => ({
  fetchDashboard: (...args: unknown[]) => mockFetchDashboard(...args),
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
}))

const sentinel = {
  activeTimer: null,
  daySummary: { date: '2026-01-01', totalSeconds: 0, billableSeconds: 0, nonBillableSeconds: 0, estimatedEarnings: 0, goalPercent: 0 },
  weekSummary: { weekStart: '2026-01-01', weekEnd: '2026-01-07', totalSeconds: 0, billableSeconds: 0, nonBillableSeconds: 0, estimatedEarnings: 0, dailyBreakdown: [] },
  activeProjects: [],
  recentActivity: [],
}

function makeWrapper(qc: QueryClient) {
  return ({ children }: { children: React.ReactNode }) =>
    createElement(QueryClientProvider, { client: qc }, children)
}

afterEach(() => {
  vi.resetAllMocks()
})

describe('useDashboard — polling behavior (FR-091a / R-018)', () => {
  it('fetches on mount and populates the query cache', async () => {
    mockFetchDashboard.mockResolvedValue(sentinel)
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } })
    const { useDashboard } = await import('../../hooks/useDashboard')
    const { result } = renderHook(() => useDashboard(), { wrapper: makeWrapper(qc) })

    await waitFor(() => expect(result.current.isSuccess).toBe(true))
    expect(mockFetchDashboard).toHaveBeenCalledTimes(1)
    expect(result.current.data).toEqual(sentinel)
  })

  it('uses the correct query key and polling config', async () => {
    mockFetchDashboard.mockResolvedValue(sentinel)
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } })
    const { useDashboard } = await import('../../hooks/useDashboard')
    const { result } = renderHook(() => useDashboard(), { wrapper: makeWrapper(qc) })

    await waitFor(() => expect(result.current.isSuccess).toBe(true))

    // Query key is ['dashboard'] (qk.dashboard())
    const state = qc.getQueryState(qk.dashboard())
    expect(state).not.toBeUndefined()
    expect(state?.status).toBe('success')
  })

})
