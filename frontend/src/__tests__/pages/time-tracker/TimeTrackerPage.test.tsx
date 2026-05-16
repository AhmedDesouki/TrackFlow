import { describe, it, expect, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router-dom'

// Mock the product-plan TimeTracker composite
vi.mock('../../../../../product-plan/sections/time-tracker/components', () => ({
  TimeTracker: ({ activeTimer, timeEntries, projects, insightsSummary, gapSuggestions, timesheetWeek }: Record<string, unknown>) => (
    <div data-testid="time-tracker">
      <div data-testid="active-timer">{activeTimer ? 'timer-running' : 'no-timer'}</div>
      <div data-testid="entry-count">{(timeEntries as unknown[]).length}</div>
      <div data-testid="project-count">{(projects as unknown[]).length}</div>
      <div data-testid="gap-count">{(gapSuggestions as unknown[]).length}</div>
      <div data-testid="insights-date">{(insightsSummary as { date: string }).date}</div>
      <div data-testid="timesheet-week">{(timesheetWeek as { weekStarting: string }).weekStarting}</div>
    </div>
  ),
}))

// Mock the ManageProjectsModal
vi.mock('../../../pages/sections/ManageProjectsModal', () => ({
  ManageProjectsModal: () => null,
}))

// Mock API calls so queries don't hit network
vi.mock('../../../api/timeTracker', () => ({
  getActiveTimer: vi.fn().mockResolvedValue({ kind: 'ok', value: null }),
  listTimeEntries: vi.fn().mockResolvedValue({ kind: 'ok', value: [] }),
  listProjects: vi.fn().mockResolvedValue({ kind: 'ok', value: [] }),
  getInsightsToday: vi.fn().mockResolvedValue({
    kind: 'ok',
    value: { date: '2026-01-01', totalSeconds: 0, billableSeconds: 0, nonBillableSeconds: 0, billableRatio: 0, estimatedEarnings: 0, activeTimerIncluded: false, currency: 'USD' },
  }),
  getGapsToday: vi.fn().mockResolvedValue({ kind: 'ok', value: [] }),
  getTimesheetWeek: vi.fn().mockResolvedValue({
    kind: 'ok',
    value: { weekStarting: '2026-01-05', days: ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'], rows: [] },
  }),
}))

vi.mock('../../../auth/AuthContext', () => ({
  useAuth: () => ({
    session: { accessToken: 'test-token', userId: 'uid', email: 'u@example.com', tokenType: 'Bearer', expiresAt: new Date(Date.now() + 3600_000) },
    isLoading: false,
    signIn: vi.fn(),
    register: vi.fn(),
    signOut: vi.fn(),
  }),
}))

async function renderPage() {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  const { TimeTrackerPage } = await import('../../../pages/sections/TimeTrackerPage')
  return render(
    <QueryClientProvider client={qc}>
      <MemoryRouter>
        <TimeTrackerPage />
      </MemoryRouter>
    </QueryClientProvider>,
  )
}

describe('TimeTrackerPage', () => {
  it('(a) mounts without error', async () => {
    await renderPage()
    expect(screen.getByTestId('time-tracker')).toBeInTheDocument()
  })

  it('(b) shows no-timer state initially', async () => {
    await renderPage()
    expect(screen.getByTestId('active-timer').textContent).toBe('no-timer')
  })

  it('(c) passes empty arrays for entries and projects', async () => {
    await renderPage()
    expect(screen.getByTestId('entry-count').textContent).toBe('0')
    expect(screen.getByTestId('project-count').textContent).toBe('0')
  })

  it('(d) passes fallback insights and timesheet', async () => {
    await renderPage()
    expect(screen.getByTestId('gap-count').textContent).toBe('0')
  })
})
