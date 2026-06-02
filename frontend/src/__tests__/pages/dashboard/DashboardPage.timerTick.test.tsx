import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest'
import { render, screen, act } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router-dom'
import type { ActiveTimer } from '../../../../../product-plan/sections/dashboard/types'

// Expose elapsed seconds via a testable attribute so we can assert tick behavior
vi.mock('../../../../../product-plan/sections/dashboard/components', () => ({
  Dashboard: ({ activeTimer }: { activeTimer: ActiveTimer | null }) => (
    <div data-testid="dashboard" data-elapsed={activeTimer?.elapsedSeconds ?? 'none'} />
  ),
}))

vi.mock('react-router-dom', async () => {
  const actual = await vi.importActual<typeof import('react-router-dom')>('react-router-dom')
  return { ...actual, useNavigate: () => vi.fn() }
})

vi.mock('../../../auth/AuthContext', () => ({
  useAuth: () => ({
    session: { accessToken: 'tok', userId: 'uid', email: 'u@e.com', tokenType: 'Bearer', expiresAt: new Date(Date.now() + 3_600_000) },
  }),
}))

const mockUseDashboard = vi.fn()
vi.mock('../../../hooks/useDashboard', () => ({
  useDashboard: (...args: unknown[]) => mockUseDashboard(...args),
}))

vi.mock('../../../hooks/useTimeTracker', () => ({
  useTimerMutations: () => ({ stopMutation: { mutate: vi.fn() } }),
}))

beforeEach(() => {
  vi.useFakeTimers()
})

afterEach(() => {
  vi.useRealTimers()
})

describe('DashboardPage — 1-Hz tick', () => {
  it('increments elapsedSeconds every second via client-side tick', async () => {
    const startedAt = new Date(Date.now() - 60_000).toISOString()
    const timer: ActiveTimer = {
      id: 'timer-1',
      projectId: 'proj-1',
      projectName: 'Proj',
      clientName: 'Client',
      description: 'work',
      startedAt,
      elapsedSeconds: 60,
      billable: false,
      hourlyRate: 0,
    }
    mockUseDashboard.mockReturnValue({
      isLoading: false, isError: false,
      data: { activeTimer: timer, daySummary: {}, weekSummary: {}, activeProjects: [], recentActivity: [] },
    })

    const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } })
    const { DashboardPage } = await import('../../../pages/dashboard/DashboardPage')
    render(
      <QueryClientProvider client={qc}>
        <MemoryRouter>
          <DashboardPage />
        </MemoryRouter>
      </QueryClientProvider>,
    )

    const dashboard = screen.getByTestId('dashboard')
    const initialElapsed = Number(dashboard.getAttribute('data-elapsed'))
    expect(initialElapsed).toBe(60)

    await act(async () => {
      vi.advanceTimersByTime(1000)
    })

    const updatedElapsed = Number(screen.getByTestId('dashboard').getAttribute('data-elapsed'))
    expect(updatedElapsed).toBeGreaterThan(initialElapsed)
  })
})
