import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { RegisterPage } from '../../pages/auth/RegisterPage'
import { AuthProvider } from '../../auth/AuthContext'

const mockNavigate = vi.fn()
vi.mock('react-router-dom', async () => {
  const actual = await vi.importActual<typeof import('react-router-dom')>('react-router-dom')
  return {
    ...actual,
    useNavigate: () => mockNavigate,
  }
})

function renderPage() {
  return render(
    <MemoryRouter initialEntries={['/register']}>
      <AuthProvider>
        <RegisterPage />
      </AuthProvider>
    </MemoryRouter>
  )
}

beforeEach(() => {
  localStorage.clear()
  mockNavigate.mockClear()
  vi.restoreAllMocks()
})

describe('RegisterPage', () => {
  it('(a) renders email/password fields and shows policy bullets on non-empty password', async () => {
    const user = userEvent.setup()
    renderPage()
    expect(screen.getByLabelText(/email/i)).toBeInTheDocument()
    expect(screen.getByLabelText(/password/i)).toBeInTheDocument()
    await user.type(screen.getByLabelText(/password/i), 'abc')
    expect(screen.getByText(/at least 10 characters/i)).toBeInTheDocument()
  })

  it('(b) submit button disabled when password fails policy', async () => {
    const user = userEvent.setup()
    renderPage()
    await user.type(screen.getByLabelText(/email/i), 'test@example.com')
    await user.type(screen.getByLabelText(/password/i), 'weak')
    expect(screen.getByRole('button', { name: /create account/i })).toBeDisabled()
  })

  it('(c) on successful submit navigates to /dashboard', async () => {
    const user = userEvent.setup()
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue({
      ok: true,
      status: 201,
      json: async () => ({
        accessToken: 'tok',
        tokenType: 'Bearer',
        userId: 'uid',
        email: 'new@example.com',
        expiresAt: new Date(Date.now() + 3600000).toISOString(),
      }),
    } as unknown as Response))

    renderPage()
    await user.type(screen.getByLabelText(/email/i), 'new@example.com')
    await user.type(screen.getByLabelText(/password/i), 'ValidPass1')
    await user.click(screen.getByRole('button', { name: /create account/i }))

    await waitFor(() => {
      expect(mockNavigate).toHaveBeenCalledWith('/dashboard', { replace: true })
    })
  })

  it('(d) on 409 shows duplicate account alert', async () => {
    const user = userEvent.setup()
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue({
      ok: false,
      status: 409,
      json: async () => ({ errors: {} }),
    } as unknown as Response))

    renderPage()
    await user.type(screen.getByLabelText(/email/i), 'existing@example.com')
    await user.type(screen.getByLabelText(/password/i), 'ValidPass1')
    await user.click(screen.getByRole('button', { name: /create account/i }))

    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent('An account with that email already exists. Try signing in instead.')
    })
  })

  it('(e) on transport error shows "We couldn\'t reach TrackFlow" alert', async () => {
    const user = userEvent.setup()
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new Error('offline')))

    renderPage()
    await user.type(screen.getByLabelText(/email/i), 'test@example.com')
    await user.type(screen.getByLabelText(/password/i), 'ValidPass1')
    await user.click(screen.getByRole('button', { name: /create account/i }))

    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent("We couldn't reach TrackFlow. Please try again.")
    })
  })
})
