import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { SignInPage } from '../../pages/auth/SignInPage'
import { AuthProvider } from '../../auth/AuthContext'
import { writeSession } from '../../auth/sessionStorage'
import type { Session } from '../../auth/sessionStorage'

const mockNavigate = vi.fn()
vi.mock('react-router-dom', async () => {
  const actual = await vi.importActual<typeof import('react-router-dom')>('react-router-dom')
  return {
    ...actual,
    useNavigate: () => mockNavigate,
  }
})

function renderPage(searchStr = '') {
  return render(
    <MemoryRouter initialEntries={[`/login${searchStr}`]}>
      <AuthProvider>
        <SignInPage />
      </AuthProvider>
    </MemoryRouter>
  )
}

beforeEach(() => {
  localStorage.clear()
  mockNavigate.mockClear()
  vi.restoreAllMocks()
})

describe('SignInPage', () => {
  it('(a) renders email/password fields and submit button', () => {
    renderPage()
    expect(screen.getByLabelText(/email/i)).toBeInTheDocument()
    expect(screen.getByLabelText(/password/i)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /sign in/i })).toBeInTheDocument()
  })

  it('(b) successful credentials call signIn and navigate to /dashboard', async () => {
    const user = userEvent.setup()
    const futureDate = new Date(Date.now() + 3600 * 1000)
    const fakeSession: Session = {
      accessToken: 'tok',
      tokenType: 'Bearer',
      userId: 'uid',
      email: 'test@example.com',
      expiresAt: futureDate,
    }
    const mockFetch = vi.fn().mockResolvedValue({
      ok: true,
      json: async () => ({
        accessToken: fakeSession.accessToken,
        tokenType: 'Bearer',
        userId: fakeSession.userId,
        email: fakeSession.email,
        expiresAt: fakeSession.expiresAt.toISOString(),
      }),
    } as unknown as Response)
    vi.stubGlobal('fetch', mockFetch)

    renderPage()
    await user.type(screen.getByLabelText(/email/i), 'test@example.com')
    await user.type(screen.getByLabelText(/password/i), 'password123')
    await user.click(screen.getByRole('button', { name: /sign in/i }))

    await waitFor(() => {
      expect(mockNavigate).toHaveBeenCalledWith('/dashboard', { replace: true })
    })
  })

  it('(c) on 401, shows "Incorrect email or password." alert', async () => {
    const user = userEvent.setup()
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue({
      ok: false,
      status: 401,
      json: async () => ({}),
    } as unknown as Response))

    renderPage()
    await user.type(screen.getByLabelText(/email/i), 'bad@example.com')
    await user.type(screen.getByLabelText(/password/i), 'wrong')
    await user.click(screen.getByRole('button', { name: /sign in/i }))

    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent('Incorrect email or password.')
    })
  })

  it('(d) on fetch throw, shows transport error and re-enables submit', async () => {
    const user = userEvent.setup()
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new Error('Network offline')))

    renderPage()
    await user.type(screen.getByLabelText(/email/i), 'test@example.com')
    await user.type(screen.getByLabelText(/password/i), 'password123')
    await user.click(screen.getByRole('button', { name: /sign in/i }))

    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent("We couldn't reach TrackFlow. Please try again.")
    })
    expect(screen.getByRole('button', { name: /sign in/i })).not.toBeDisabled()
  })

  it('(e) submit button is disabled while submission is pending', async () => {
    const user = userEvent.setup()
    let resolveFetch!: (v: unknown) => void
    vi.stubGlobal('fetch', vi.fn().mockImplementation(() => new Promise(r => { resolveFetch = r })))

    renderPage()
    await user.type(screen.getByLabelText(/email/i), 'test@example.com')
    await user.type(screen.getByLabelText(/password/i), 'password123')
    await user.click(screen.getByRole('button', { name: /sign in/i }))

    expect(screen.getByRole('button', { name: /signing in/i })).toBeDisabled()

    // cleanup
    resolveFetch({ ok: false, status: 500, json: async () => ({}) })
  })
})
