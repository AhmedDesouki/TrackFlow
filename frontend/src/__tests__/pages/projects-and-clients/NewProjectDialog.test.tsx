import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen, fireEvent } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'

const mockMutate = vi.fn()
vi.mock('../../../hooks/useProjectMutations', () => ({
  useCreateProject: () => ({
    mutate: mockMutate,
    isPending: false,
  }),
}))

vi.mock('../../../auth/AuthContext', () => ({
  useAuth: () => ({
    session: { accessToken: 'tok', userId: 'uid', email: 'u@e.com', tokenType: 'Bearer', expiresAt: new Date(Date.now() + 3600_000) },
  }),
}))

async function renderDialog(isOpen = true) {
  const onClose = vi.fn()
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  const { NewProjectDialog } = await import('../../../pages/projects-and-clients/NewProjectDialog')
  const utils = render(
    <QueryClientProvider client={qc}>
      <NewProjectDialog isOpen={isOpen} clientId="client-1" onClose={onClose} />
    </QueryClientProvider>,
  )
  return { ...utils, onClose }
}

beforeEach(() => {
  mockMutate.mockReset()
})

describe('NewProjectDialog', () => {
  it('does not render when closed', async () => {
    await renderDialog(false)
    expect(screen.queryByRole('dialog')).toBeNull()
  })

  it('shows budget amount error when amount is 0', async () => {
    const user = userEvent.setup()
    await renderDialog()
    // Fill required fields but leave budget amount at 0 (empty)
    await user.type(screen.getByLabelText(/name/i), 'MyProject')
    const deadlineInput = screen.getByLabelText(/deadline/i)
    await user.type(deadlineInput, '2026-12-31')
    fireEvent.click(screen.getByRole('button', { name: /create project/i }))
    expect(await screen.findByText(/budget.amount must be greater than zero/i)).toBeTruthy()
    expect(mockMutate).not.toHaveBeenCalled()
  })

  it('shows deadline error when deadline is before start date', async () => {
    const user = userEvent.setup()
    await renderDialog()
    await user.type(screen.getByLabelText(/name/i), 'MyProject')
    // Set budget amount
    const budgetInput = screen.getByLabelText(/budget amount/i)
    await user.clear(budgetInput)
    await user.type(budgetInput, '10')
    // Set start date to a future date and deadline before it
    const startInput = screen.getByLabelText(/start date/i)
    await user.clear(startInput)
    await user.type(startInput, '2026-06-01')
    const deadlineInput = screen.getByLabelText(/deadline/i)
    await user.type(deadlineInput, '2026-05-01')
    fireEvent.click(screen.getByRole('button', { name: /create project/i }))
    expect(await screen.findByText(/deadline must be on or after/i)).toBeTruthy()
    expect(mockMutate).not.toHaveBeenCalled()
  })

  it('calls mutation with valid data on submit', async () => {
    const user = userEvent.setup()
    await renderDialog()
    await user.type(screen.getByLabelText(/name/i), 'Alpha Project')
    const budgetInput = screen.getByLabelText(/budget amount/i)
    await user.clear(budgetInput)
    await user.type(budgetInput, '8')
    const deadlineInput = screen.getByLabelText(/deadline/i)
    await user.type(deadlineInput, '2026-12-31')
    mockMutate.mockImplementation((_req: unknown, opts: { onSuccess?: (r: unknown) => void }) => {
      opts?.onSuccess?.({ kind: 'ok', value: {} })
    })
    fireEvent.click(screen.getByRole('button', { name: /create project/i }))
    expect(mockMutate).toHaveBeenCalledWith(
      expect.objectContaining({ name: 'Alpha Project', budget: expect.objectContaining({ amount: 8 }) }),
      expect.any(Object),
    )
  })

  it('has no colorAccent field in the dialog form', async () => {
    await renderDialog()
    expect(screen.queryByLabelText(/color/i)).toBeNull()
    expect(screen.queryByLabelText(/accent/i)).toBeNull()
  })
})
