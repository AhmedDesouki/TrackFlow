import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen, fireEvent } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router-dom'
import type { ActiveTimer } from '../../../../../product-plan/sections/dashboard/types'

// Mock the heavy Dashboard section component with a lightweight test double
vi.mock('../../../../../product-plan/sections/dashboard/components', () => ({
  Dashboard: ({
    activeTimer,
    onTimerStart,
    onTimerStop,
  }: {
    activeTimer: ActiveTimer | null
    onTimerStart?: () => void
    onTimerStop?: () => void
  }) => (
    <div data-testid="dashboard">
      {activeTimer ? (
        <>
          <span data-testid="live-indicator">Live</span>
          <span data-testid="project-name">{activeTimer.projectName}</span>
          <span data-testid="client-name">{activeTimer.clientName}</span>
          {activeTimer.billable && (
            <span data-testid="rate-badge">${activeTimer.hourlyRate}/hr</span>
          )}
          <span data-testid="elapsed">{activeTimer.elapsedSeconds}</span>
          <button data-testid="stop-btn" onClick={onTimerStop}>Stop</button>
        </>
      ) : (
        <>
          <span data-testid="idle-label">No active timer</span>
          <button data-testid="start-btn" onClick={onTimerStart}>Start timer</button>
        </>
      )}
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

const mockRefetch = vi.fn()
const mockUseDashboard = vi.fn()
vi.mock('../../../hooks/useDashboard', () => ({
  useDashboard: (...args: unknown[]) => mockUseDashboard(...args),
}))

const mockStopMutate = vi.fn()
vi.mock('../../../hooks/useTimeTracker', () => ({
  useTimerMutations: () => ({ stopMutation: { mutate: mockStopMutate } }),
}))

function stubActiveTimer(overrides: Partial<ActiveTimer> = {}): ActiveTimer {
  return {
    id: 'timer-1',
    projectId: 'proj-1',
    projectName: 'Acme Website',
    clientName: 'Acme Corp',
    description: 'Coding',
    startedAt: new Date(Date.now() - 60_000).toISOString(),
    elapsedSeconds: 60,
    billable: false,
    hourlyRate: 0,
    ...overrides,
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
  mockRefetch.mockReset()
})

describe('DashboardPage — Timer Card', () => {
  it('shows loading placeholder with aria-busy', async () => {
    mockUseDashboard.mockReturnValue({ isLoading: true, isError: false, data: undefined })
    await renderPage()
    const busy = document.querySelector('[aria-busy="true"]')
    expect(busy).not.toBeNull()
  })

  it('shows error state and Retry calls refetch', async () => {
    mockUseDashboard.mockReturnValue({ isLoading: false, isError: true, data: undefined, refetch: mockRefetch })
    await renderPage()
    expect(screen.getByRole('alert')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: /retry/i }))
    expect(mockRefetch).toHaveBeenCalledOnce()
  })

  it('shows idle state when activeTimer is null', async () => {
    mockUseDashboard.mockReturnValue({
      isLoading: false, isError: false,
      data: { activeTimer: null, daySummary: {}, weekSummary: {}, activeProjects: [], recentActivity: [] },
    })
    await renderPage()
    expect(screen.getByTestId('idle-label')).toBeTruthy()
    expect(screen.getByTestId('start-btn')).toBeTruthy()
  })

  it('navigates to /time-tracker when Start is clicked', async () => {
    mockUseDashboard.mockReturnValue({
      isLoading: false, isError: false,
      data: { activeTimer: null, daySummary: {}, weekSummary: {}, activeProjects: [], recentActivity: [] },
    })
    await renderPage()
    fireEvent.click(screen.getByTestId('start-btn'))
    expect(mockNavigate).toHaveBeenCalledWith('/time-tracker')
  })

  it('shows Live indicator, projectName, and clientName when timer is active', async () => {
    const timer = stubActiveTimer({ projectName: 'Acme Website', clientName: 'Acme Corp' })
    mockUseDashboard.mockReturnValue({
      isLoading: false, isError: false,
      data: { activeTimer: timer, daySummary: {}, weekSummary: {}, activeProjects: [], recentActivity: [] },
    })
    await renderPage()
    expect(screen.getByTestId('live-indicator')).toBeTruthy()
    expect(screen.getByTestId('project-name').textContent).toBe('Acme Website')
    expect(screen.getByTestId('client-name').textContent).toBe('Acme Corp')
  })

  it('shows billable rate badge when billable is true', async () => {
    const timer = stubActiveTimer({ billable: true, hourlyRate: 95 })
    mockUseDashboard.mockReturnValue({
      isLoading: false, isError: false,
      data: { activeTimer: timer, daySummary: {}, weekSummary: {}, activeProjects: [], recentActivity: [] },
    })
    await renderPage()
    expect(screen.getByTestId('rate-badge').textContent).toBe('$95/hr')
  })

  it('invokes stopMutation.mutate when Stop is clicked', async () => {
    const timer = stubActiveTimer()
    mockUseDashboard.mockReturnValue({
      isLoading: false, isError: false,
      data: { activeTimer: timer, daySummary: {}, weekSummary: {}, activeProjects: [], recentActivity: [] },
    })
    await renderPage()
    fireEvent.click(screen.getByTestId('stop-btn'))
    expect(mockStopMutate).toHaveBeenCalledWith(undefined)
  })
})
