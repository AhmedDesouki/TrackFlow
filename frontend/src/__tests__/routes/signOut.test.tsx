import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Routes, Route } from 'react-router-dom'
import { AuthProvider } from '../../auth/AuthContext'
import { ShellLayout } from '../../shell/ShellLayout'
import { writeSession } from '../../auth/sessionStorage'
import type { Session } from '../../auth/sessionStorage'
import type { NavigationItem } from '../../../../product-plan/shell/components'

const KEY = 'trackflow.session.v1'
const futureDate = new Date(Date.now() + 3600 * 1000)
const session: Session = {
  accessToken: 'tok',
  tokenType: 'Bearer',
  userId: 'uid',
  email: 'test@example.com',
  expiresAt: futureDate,
}

let onLogoutCallback: (() => void) | undefined

vi.mock('../../../../product-plan/shell/components', () => ({
  AppShell: ({ children, onLogout }: { navigationItems: NavigationItem[]; children: React.ReactNode; onLogout?: () => void }) => {
    onLogoutCallback = onLogout
    return (
      <div>
        <button onClick={() => onLogout?.()}>Sign out</button>
        {children}
      </div>
    )
  },
}))

const mockNavigate = vi.fn()
vi.mock('react-router-dom', async () => {
  const actual = await vi.importActual<typeof import('react-router-dom')>('react-router-dom')
  return {
    ...actual,
    useNavigate: () => mockNavigate,
  }
})

beforeEach(() => {
  localStorage.clear()
  mockNavigate.mockClear()
  onLogoutCallback = undefined
  writeSession(session)
})

describe('sign-out', () => {
  it('clears localStorage and navigates to /login', async () => {
    const user = userEvent.setup()
    render(
      <MemoryRouter initialEntries={['/dashboard']}>
        <AuthProvider>
          <Routes>
            <Route path="*" element={<ShellLayout />} />
          </Routes>
        </AuthProvider>
      </MemoryRouter>
    )

    expect(localStorage.getItem(KEY)).not.toBeNull()
    await user.click(screen.getByRole('button', { name: /sign out/i }))

    expect(localStorage.getItem(KEY)).toBeNull()
    expect(mockNavigate).toHaveBeenCalledWith('/login')
  })
})
