import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen, fireEvent } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'

const mockMutate = vi.fn()
vi.mock('../../../hooks/useClientMutations', () => ({
  useCreateClient: () => ({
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
  const { NewClientDialog } = await import('../../../pages/projects-and-clients/NewClientDialog')
  const utils = render(
    <QueryClientProvider client={qc}>
      <NewClientDialog isOpen={isOpen} onClose={onClose} />
    </QueryClientProvider>,
  )
  return { ...utils, onClose }
}

beforeEach(() => {
  mockMutate.mockReset()
})

describe('NewClientDialog', () => {
  it('does not render when closed', async () => {
    await renderDialog(false)
    expect(screen.queryByRole('dialog')).toBeNull()
  })

  it('shows empty name error and does not call mutate', async () => {
    await renderDialog()
    fireEvent.click(screen.getByRole('button', { name: /create client/i }))
    expect(await screen.findByText('Name is required.')).toBeTruthy()
    expect(mockMutate).not.toHaveBeenCalled()
  })

  it('calls mutate with valid data', async () => {
    const user = userEvent.setup()
    await renderDialog()
    await user.type(screen.getByLabelText(/name/i), 'Acme Corp')
    await user.type(screen.getByLabelText(/industry/i), 'Technology')
    await user.type(screen.getByLabelText(/email/i), 'a@acme.com')
    mockMutate.mockImplementation((_req, opts: { onSuccess?: (r: unknown) => void }) => {
      opts?.onSuccess?.({ kind: 'ok', value: {} })
    })
    fireEvent.click(screen.getByRole('button', { name: /create client/i }))
    expect(mockMutate).toHaveBeenCalledWith(
      expect.objectContaining({ name: 'Acme Corp', industry: 'Technology', email: 'a@acme.com' }),
      expect.any(Object),
    )
  })

  it('shows already-exists error on 409 response', async () => {
    const user = userEvent.setup()
    await renderDialog()
    await user.type(screen.getByLabelText(/name/i), 'Dup')
    await user.type(screen.getByLabelText(/industry/i), 'Tech')
    await user.type(screen.getByLabelText(/email/i), 'x@x.com')
    mockMutate.mockImplementation((_req, opts: { onSuccess?: (r: unknown) => void }) => {
      opts?.onSuccess?.({ kind: 'validation', status: 409, errors: { name: ['Already exists'] }, problem: null })
    })
    fireEvent.click(screen.getByRole('button', { name: /create client/i }))
    expect(await screen.findByText('Already exists')).toBeTruthy()
  })

  it('closes on ESC key', async () => {
    const { onClose } = await renderDialog()
    fireEvent.keyDown(window, { key: 'Escape' })
    expect(onClose).toHaveBeenCalled()
  })
})
