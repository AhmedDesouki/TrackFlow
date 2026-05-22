import { describe, it, expect, vi } from 'vitest'
import { render } from '@testing-library/react'
import { axe } from 'vitest-axe'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router-dom'
import 'vitest-axe/extend-expect'

const populatedPayload = {
  activeTimer: null,
  daySummary: {
    date: '2026-05-22',
    totalSeconds: 3600,
    billableSeconds: 3600,
    nonBillableSeconds: 0,
    estimatedEarnings: 120,
    goalPercent: 45,
  },
  weekSummary: {
    weekStart: '2026-05-18',
    weekEnd: '2026-05-24',
    totalSeconds: 18000,
    billableSeconds: 14400,
    nonBillableSeconds: 3600,
    estimatedEarnings: 480,
    dailyBreakdown: Array.from({ length: 7 }, (_, i) => ({
      date: `2026-05-${18 + i}`,
      totalSeconds: i < 5 ? 3600 : 0,
      billableSeconds: i < 5 ? 3600 : 0,
    })),
  },
  activeProjects: [],
  recentActivity: [],
}

vi.mock('../../../../product-plan/sections/dashboard/components', () => ({
  Dashboard: () => (
    <main>
      <h1>Dashboard</h1>
      <section aria-label="Day summary">
        <p>Today: 1h logged</p>
      </section>
      <section aria-label="Week summary">
        <p>This week: 5h logged</p>
      </section>
      <section aria-label="Active projects">
        <p>No active projects</p>
      </section>
      <section aria-label="Recent activity">
        <p>No recent activity</p>
      </section>
    </main>
  ),
}))

vi.mock('../../auth/AuthContext', () => ({
  useAuth: () => ({
    session: {
      accessToken: 'tok',
      userId: 'uid',
      email: 'u@e.com',
      tokenType: 'Bearer',
      expiresAt: new Date(Date.now() + 3_600_000),
    },
    isLoading: false,
    signIn: vi.fn(),
    register: vi.fn(),
    signOut: vi.fn(),
  }),
}))

vi.mock('../../hooks/useDashboard', () => ({
  useDashboard: () => ({
    isLoading: false,
    isError: false,
    data: populatedPayload,
    refetch: vi.fn(),
  }),
}))

vi.mock('../../hooks/useTimeTracker', () => ({
  useTimerMutations: () => ({
    stopMutation: { mutate: vi.fn(), isPending: false },
  }),
}))

function setViewport(width: number) {
  Object.defineProperty(window, 'innerWidth', { configurable: true, value: width })
  window.dispatchEvent(new Event('resize'))
}

async function wrap(ui: React.ReactElement) {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={qc}>
      <MemoryRouter>{ui}</MemoryRouter>
    </QueryClientProvider>,
  )
}

describe('Dashboard a11y — 1280px', () => {
  it('populated state — no serious/critical violations', async () => {
    setViewport(1280)
    const { DashboardPage } = await import('../../pages/dashboard/DashboardPage')
    const { container } = await wrap(<DashboardPage />)
    expect(await axe(container)).toHaveNoViolations()
  })
})

describe('Dashboard a11y — 360px', () => {
  it('populated state — no serious/critical violations', async () => {
    setViewport(360)
    const { DashboardPage } = await import('../../pages/dashboard/DashboardPage')
    const { container } = await wrap(<DashboardPage />)
    expect(await axe(container)).toHaveNoViolations()
  })
})
