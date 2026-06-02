import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render } from '@testing-library/react'
import { axe } from 'vitest-axe'
import { MemoryRouter, Routes, Route } from 'react-router-dom'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { AuthProvider } from '../../auth/AuthContext'
import { ShellLayout } from '../../shell/ShellLayout'
import { DashboardPage } from '../../pages/dashboard/DashboardPage'
import { TimeTrackerStub } from '../../pages/sections/TimeTrackerStub'
import { ProjectsAndClientsPage } from '../../pages/projects-and-clients/ProjectsAndClientsPage'
import { ReportsStub } from '../../pages/sections/ReportsStub'
import { TeamStub } from '../../pages/sections/TeamStub'
import { NotificationsStub } from '../../pages/sections/NotificationsStub'
import { NotFoundStub } from '../../pages/NotFoundStub'
import { writeSession } from '../../auth/sessionStorage'
import type { Session } from '../../auth/sessionStorage'
import type { NavigationItem } from '../../../../product-plan/shell/components'

vi.mock('../../../../product-plan/sections/projects-and-clients/components', () => ({
  ProjectsAndClients: () => <div data-testid="projects-and-clients" />,
}))

vi.mock('../../../../product-plan/sections/dashboard/components', () => ({
  Dashboard: () => (
    <main>
      <h1>Dashboard</h1>
    </main>
  ),
}))

vi.mock('../../hooks/useTimeTracker', () => ({
  useTimerMutations: () => ({
    stopMutation: { mutate: vi.fn(), isPending: false },
  }),
}))

vi.mock('../../hooks/useDashboard', () => ({
  useDashboard: () => ({
    isLoading: false,
    isError: false,
    data: {
      activeTimer: null,
      daySummary: { date: '2026-01-01', totalSeconds: 0, billableSeconds: 0, nonBillableSeconds: 0, estimatedEarnings: 0, goalPercent: 0 },
      weekSummary: { weekStart: '2026-01-01', weekEnd: '2026-01-07', totalSeconds: 0, billableSeconds: 0, nonBillableSeconds: 0, estimatedEarnings: 0, dailyBreakdown: [] },
      activeProjects: [],
      recentActivity: [],
    },
    refetch: vi.fn(),
  }),
}))

vi.mock('../../hooks/useClients', () => ({
  useClients: () => ({ data: undefined }),
}))

vi.mock('../../hooks/useUserPreferences', () => ({
  useUserPreferences: () => ({ data: undefined }),
  useUpdateUserPreferences: () => ({ mutate: vi.fn() }),
}))

vi.mock('../../hooks/useClientMutations', () => ({
  useCreateClient: () => ({ mutate: vi.fn(), isPending: false }),
  useUpdateClient: () => ({ mutate: vi.fn() }),
}))

vi.mock('../../hooks/useClientProjects', () => ({
  useClientProjects: () => ({ data: undefined }),
}))

vi.mock('../../hooks/useProjectMutations', () => ({
  useCreateProject: () => ({ mutate: vi.fn(), isPending: false }),
  useUpdateProject: () => ({ mutate: vi.fn() }),
}))

vi.mock('../../hooks/useTaskMutations', () => ({
  useCreateTask: () => ({ mutate: vi.fn(), isPending: false }),
  useUpdateTask: () => ({ mutate: vi.fn() }),
  useDeleteTask: () => ({ mutate: vi.fn() }),
}))

vi.mock('../../hooks/useClientTimeSummary', () => ({
  useClientTimeSummary: () => ({ data: undefined }),
}))

vi.mock('../../../../product-plan/shell/components', () => ({
  AppShell: ({ children }: { navigationItems: NavigationItem[]; children: React.ReactNode }) => (
    <div lang="en" data-testid="shell">{children}</div>
  ),
}))

const axeOptions = {
  runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'] },
} as const

const futureDate = new Date(Date.now() + 3600 * 1000)
const session: Session = {
  accessToken: 'tok',
  tokenType: 'Bearer',
  userId: 'uid',
  email: 'test@example.com',
  expiresAt: futureDate,
}

beforeEach(() => {
  localStorage.clear()
  writeSession(session)
})

function renderInShell(path: string, Element: React.ComponentType) {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={qc}>
      <MemoryRouter initialEntries={[path]}>
        <AuthProvider>
          <Routes>
            <Route element={<ShellLayout />}>
              <Route path={path} element={<Element />} />
            </Route>
          </Routes>
        </AuthProvider>
      </MemoryRouter>
    </QueryClientProvider>
  )
}

describe('Authenticated shell screens — WCAG 2.1 AA', () => {
  it('DashboardPage in shell has no violations', async () => {
    const { container } = renderInShell('/dashboard', DashboardPage)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })

  it('TimeTrackerStub in shell has no violations', async () => {
    const { container } = renderInShell('/time-tracker', TimeTrackerStub)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })

  it('ProjectsAndClientsPage in shell has no violations', async () => {
    const { container } = renderInShell('/projects', ProjectsAndClientsPage)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })

  it('ReportsStub in shell has no violations', async () => {
    const { container } = renderInShell('/reports', ReportsStub)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })

  it('TeamStub in shell has no violations', async () => {
    const { container } = renderInShell('/team', TeamStub)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })

  it('NotificationsStub in shell has no violations', async () => {
    const { container } = renderInShell('/notifications', NotificationsStub)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })

  it('NotFoundStub in shell has no violations', async () => {
    const { container } = renderInShell('/wat', NotFoundStub)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })
})
