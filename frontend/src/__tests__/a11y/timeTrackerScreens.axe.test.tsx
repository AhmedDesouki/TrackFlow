import { describe, it, expect, vi } from 'vitest'
import { render } from '@testing-library/react'
import { axe } from 'vitest-axe'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import 'vitest-axe/extend-expect'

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
    session: { accessToken: 'tok', userId: 'uid', email: 'u@e.com', tokenType: 'Bearer', expiresAt: new Date(Date.now() + 3600_000) },
    isLoading: false,
    signIn: vi.fn(),
    register: vi.fn(),
    signOut: vi.fn(),
  }),
}))

function wrap(ui: React.ReactElement) {
  const qc = new QueryClient()
  return render(<QueryClientProvider client={qc}>{ui}</QueryClientProvider>)
}

describe('Time Tracker a11y', () => {
  it('(a) ManageProjectsModal open — no violations', async () => {
    const { ManageProjectsModal } = await import('../../pages/sections/ManageProjectsModal')
    const { container } = wrap(<ManageProjectsModal open={true} onClose={vi.fn()} />)
    const results = await axe(container)
    expect(results).toHaveNoViolations()
  })

  it('(b) ManageProjectsModal with projects — no violations', async () => {
    const { ManageProjectsModal } = await import('../../pages/sections/ManageProjectsModal')
    const { container } = wrap(<ManageProjectsModal open={true} onClose={vi.fn()} />)
    const results = await axe(container)
    expect(results).toHaveNoViolations()
  })

  it('(c) ConfirmCellReplaceDialog open with N=3 — no violations', async () => {
    const { ConfirmCellReplaceDialog } = await import('../../pages/time-tracker/ConfirmCellReplaceDialog')
    const { container } = wrap(
      <ConfirmCellReplaceDialog
        isOpen={true}
        candidateCount={3}
        onConfirm={vi.fn()}
        onCancel={vi.fn()}
      />,
    )
    const results = await axe(container)
    expect(results).toHaveNoViolations()
  })
})
