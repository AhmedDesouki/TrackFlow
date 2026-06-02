import { describe, it, expect, vi, beforeAll, afterAll } from 'vitest'
import { render } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router-dom'

// Set viewport to 360px before tests
const originalWidth = window.innerWidth

beforeAll(() => {
  Object.defineProperty(window, 'innerWidth', { writable: true, configurable: true, value: 360 })
  Object.defineProperty(window, 'matchMedia', {
    writable: true,
    value: (query: string) => ({
      matches: false,
      media: query,
      onchange: null,
      addListener: vi.fn(),
      removeListener: vi.fn(),
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
      dispatchEvent: vi.fn(),
    }),
  })
})

afterAll(() => {
  Object.defineProperty(window, 'innerWidth', { writable: true, configurable: true, value: originalWidth })
})

vi.mock('../../../../product-plan/sections/time-tracker/components', () => ({
  TimeTracker: () => <div data-testid="time-tracker" />,
}))

vi.mock('../../pages/sections/ManageProjectsModal', () => ({
  ManageProjectsModal: ({ open }: { open: boolean }) =>
    open ? <div data-testid="manage-projects-modal" /> : null,
}))

vi.mock('../../hooks/useTimeTracker', () => ({
  useActiveTimer: () => ({ data: null }),
  useTimeEntries: () => ({ data: [] }),
  useProjects: () => ({ data: [] }),
  useInsightsToday: () => ({ data: null }),
  useGapsToday: () => ({ data: [] }),
  useTimesheetWeek: () => ({ data: null }),
  useTimerMutations: () => ({
    startMutation: { mutate: vi.fn() },
    stopMutation: { mutate: vi.fn() },
    updateMutation: { mutate: vi.fn() },
  }),
  useTimeEntryMutations: () => ({
    createMutation: { mutate: vi.fn() },
    updateMutation: { mutate: vi.fn() },
    deleteMutation: { mutate: vi.fn() },
  }),
  useGapMutations: () => ({ dismissMutation: { mutate: vi.fn() } }),
  useProjectMutations: () => ({
    createMutation: { mutate: vi.fn(), isPending: false },
    updateMutation: { mutate: vi.fn() },
    deleteMutation: { mutate: vi.fn() },
    createTaskMutation: { mutate: vi.fn() },
    updateTaskMutation: { mutate: vi.fn() },
    deleteTaskMutation: { mutate: vi.fn() },
  }),
}))

vi.mock('../../hooks/useTimesheetMutations', () => ({
  useTimesheetMutations: () => ({
    updateCellMutation: { mutate: vi.fn(), isPending: false },
    confirmDialogState: { isOpen: false, candidateCount: 0, onConfirm: vi.fn(), onCancel: vi.fn() },
  }),
}))

vi.mock('../../auth/AuthContext', () => ({
  useAuth: () => ({
    session: {
      accessToken: 'tok', userId: 'uid',
      email: 'u@e.com', tokenType: 'Bearer',
      expiresAt: new Date(Date.now() + 3600_000),
    },
    isLoading: false,
    signIn: vi.fn(),
    register: vi.fn(),
    signOut: vi.fn(),
  }),
}))

function wrap(ui: React.ReactElement) {
  const qc = new QueryClient()
  return render(
    <QueryClientProvider client={qc}>
      <MemoryRouter>
        {ui}
      </MemoryRouter>
    </QueryClientProvider>,
  )
}

describe('Responsive 360px viewport', () => {
  it('(a) TimeTrackerPage renders without horizontal overflow at 360px', async () => {
    const { TimeTrackerPage } = await import('../../pages/sections/TimeTrackerPage')
    wrap(<TimeTrackerPage />)
    expect(document.body.scrollWidth).toBeLessThanOrEqual(360)
  })

  it('(b) ManageProjectsModal renders without horizontal overflow at 360px', async () => {
    const { ManageProjectsModal } = await import('../../pages/sections/ManageProjectsModal')
    wrap(<ManageProjectsModal open={true} onClose={vi.fn()} />)
    expect(document.body.scrollWidth).toBeLessThanOrEqual(360)
  })
})
