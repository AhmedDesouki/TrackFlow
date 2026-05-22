import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen, fireEvent } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router-dom'
import type { ActiveTimer } from '../../../../../product-plan/sections/dashboard/types'

vi.mock('../../../../../product-plan/sections/dashboard/components', () => ({
  Dashboard: ({
    activeTimer,
    onTimerStart,
    onTimerStop,
    onLogTime,
    onCreateInvoice,
    onViewProject,
    activeProjects,
  }: {
    activeTimer: ActiveTimer | null
    onTimerStart?: () => void
    onTimerStop?: () => void
    onLogTime?: () => void
    onCreateInvoice?: () => void
    onViewProject?: (id: string) => void
    activeProjects?: Array<{ id: string }>
  }) => (
    <div data-testid="dashboard">
      <button
        data-testid="qa-timer"
        onClick={activeTimer ? onTimerStop : onTimerStart}
      >
        {activeTimer ? 'Timer running…' : 'Start timer'}
      </button>
      <button data-testid="qa-log" onClick={onLogTime}>Log time</button>
      <button data-testid="qa-invoice" onClick={onCreateInvoice}>Create invoice</button>
      <button
        data-testid="qa-projects"
        onClick={() => onViewProject?.(activeProjects?.[0]?.id ?? '')}
      >
        View projects
      </button>
    </div>
  ),
}))

const mockNavigate = vi.fn()
vi.mock('react-router-dom', async () => {
  const actual = await vi.importActual<typeof import('react-router-dom')>('react-router-dom')
  return { ...actual, useNavigate: () => mockNavigate }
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

const mockStopMutate = vi.fn()
vi.mock('../../../hooks/useTimeTracker', () => ({
  useTimerMutations: () => ({ stopMutation: { mutate: mockStopMutate } }),
}))

const idlePayload = {
  activeTimer: null,
  daySummary: {},
  weekSummary: {},
  activeProjects: [{ id: 'proj-1' }],
  recentActivity: [],
}

function stubActiveTimer(): ActiveTimer {
  return {
    id: 'timer-1',
    projectId: 'proj-1',
    projectName: 'Acme',
    clientName: 'Corp',
    description: '',
    startedAt: new Date(Date.now() - 60_000).toISOString(),
    elapsedSeconds: 60,
    billable: false,
    hourlyRate: 0,
  }
}

async function renderPage() {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  const { DashboardPage } = await import('../../../pages/dashboard/DashboardPage')
  return render(
    <QueryClientProvider client={qc}>
      <MemoryRouter>
        <DashboardPage />
      </MemoryRouter>
    </QueryClientProvider>,
  )
}

beforeEach(() => {
  mockNavigate.mockReset()
  mockStopMutate.mockReset()
  vi.spyOn(window, 'alert').mockImplementation(() => {})
  mockUseDashboard.mockReturnValue({ isLoading: false, isError: false, data: idlePayload })
})

describe('DashboardPage — Quick Actions', () => {
  it('renders all four quick-action buttons', async () => {
    await renderPage()
    expect(screen.getByTestId('qa-timer')).toBeTruthy()
    expect(screen.getByTestId('qa-log')).toBeTruthy()
    expect(screen.getByTestId('qa-invoice')).toBeTruthy()
    expect(screen.getByTestId('qa-projects')).toBeTruthy()
  })

  it('"Start timer" navigates to /time-tracker', async () => {
    await renderPage()
    expect(screen.getByTestId('qa-timer').textContent).toBe('Start timer')
    fireEvent.click(screen.getByTestId('qa-timer'))
    expect(mockNavigate).toHaveBeenCalledWith('/time-tracker')
  })

  it('"Log time" navigates to /time-tracker', async () => {
    await renderPage()
    fireEvent.click(screen.getByTestId('qa-log'))
    expect(mockNavigate).toHaveBeenCalledWith('/time-tracker')
  })

  it('"Create invoice" shows deferred-action alert', async () => {
    await renderPage()
    fireEvent.click(screen.getByTestId('qa-invoice'))
    expect(window.alert).toHaveBeenCalledWith('Invoicing ships in Spec 005')
  })

  it('"View projects" navigates to /projects with projectId', async () => {
    await renderPage()
    fireEvent.click(screen.getByTestId('qa-projects'))
    expect(mockNavigate).toHaveBeenCalledWith('/projects?projectId=proj-1')
  })

  it('"Timer running…" variant: label changes and click calls stopMutation', async () => {
    mockUseDashboard.mockReturnValue({
      isLoading: false,
      isError: false,
      data: { ...idlePayload, activeTimer: stubActiveTimer() },
    })
    await renderPage()
    const btn = screen.getByTestId('qa-timer')
    expect(btn.textContent).toBe('Timer running…')
    fireEvent.click(btn)
    expect(mockStopMutate).toHaveBeenCalledWith(undefined)
    expect(mockNavigate).not.toHaveBeenCalled()
  })
})
