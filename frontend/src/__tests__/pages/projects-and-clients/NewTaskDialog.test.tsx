import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen, fireEvent } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'

const mockMutate = vi.fn()
vi.mock('../../../hooks/useTaskMutations', () => ({
  useCreateTask: () => ({
    mutate: mockMutate,
    isPending: false,
  }),
}))

vi.mock('../../../auth/AuthContext', () => ({
  useAuth: () => ({
    session: {
      accessToken: 'tok', userId: 'uid', email: 'u@e.com',
      tokenType: 'Bearer', expiresAt: new Date(Date.now() + 3600_000),
    },
  }),
}))

const baseProject = {
  id: 'p1', clientId: 'c1', name: 'Alpha', description: '',
  status: 'active' as const,
  budget: { type: 'time' as const, amount: 10 },
  hourlyRate: 0, loggedHours: 0, loggedAmount: 0, billableHours: 0,
  startDate: '2026-01-01', deadline: '2026-12-31',
  teamMembers: ['Alice', 'Bob'],
  tasks: [],
  health: { burnPercent: 0, isOverBudget: false, daysUntilDeadline: 365 },
  colorAccent: 'violet',
}

async function renderDialog(isOpen = true, project = baseProject) {
  const onClose = vi.fn()
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  const { NewTaskDialog } = await import('../../../pages/projects-and-clients/NewTaskDialog')
  const utils = render(
    <QueryClientProvider client={qc}>
      <NewTaskDialog isOpen={isOpen} project={project} onClose={onClose} />
    </QueryClientProvider>,
  )
  return { ...utils, onClose }
}

beforeEach(() => {
  mockMutate.mockReset()
})

describe('NewTaskDialog', () => {
  it('does not render when closed', async () => {
    await renderDialog(false)
    expect(screen.queryByRole('dialog')).toBeNull()
  })

  it('shows name error when submitted empty', async () => {
    await renderDialog()
    fireEvent.click(screen.getByRole('button', { name: /create task/i }))
    expect(await screen.findByText(/name is required/i)).toBeTruthy()
    expect(mockMutate).not.toHaveBeenCalled()
  })

  it('shows estimatedHours error when negative', async () => {
    const user = userEvent.setup()
    await renderDialog()
    await user.type(screen.getByLabelText(/name/i), 'T1')
    const hoursInput = screen.getByLabelText(/estimated hours/i)
    await user.clear(hoursInput)
    await user.type(hoursInput, '-1')
    fireEvent.click(screen.getByRole('button', { name: /create task/i }))
    expect(await screen.findByText(/estimated hours must be 0 or more/i)).toBeTruthy()
    expect(mockMutate).not.toHaveBeenCalled()
  })

  it('calls mutation with valid data on submit', async () => {
    const user = userEvent.setup()
    await renderDialog()
    await user.type(screen.getByLabelText(/name/i), 'MyTask')
    mockMutate.mockImplementation((_req: unknown, opts: { onSuccess?: (r: unknown) => void }) => {
      opts?.onSuccess?.({ kind: 'ok', value: {} })
    })
    fireEvent.click(screen.getByRole('button', { name: /create task/i }))
    expect(mockMutate).toHaveBeenCalledWith(
      expect.objectContaining({ name: 'MyTask', type: 'category' }),
      expect.any(Object),
    )
  })

  it('renders assignee dropdown with team members', async () => {
    await renderDialog()
    const select = screen.getByLabelText(/assignee/i)
    expect(select).toBeTruthy()
    expect(screen.getByText('Alice')).toBeTruthy()
    expect(screen.getByText('Bob')).toBeTruthy()
    expect(screen.getByText('(unassigned)')).toBeTruthy()
  })

  it('does not render assignee dropdown when team has no members', async () => {
    await renderDialog(true, { ...baseProject, teamMembers: [] })
    expect(screen.queryByLabelText(/assignee/i)).toBeNull()
  })
})
