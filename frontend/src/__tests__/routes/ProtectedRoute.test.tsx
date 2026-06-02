import { describe, it, expect, beforeEach } from 'vitest'
import { render, screen } from '@testing-library/react'
import { MemoryRouter, Routes, Route, useLocation } from 'react-router-dom'
import { AuthProvider } from '../../auth/AuthContext'
import { ProtectedRoute } from '../../routes/ProtectedRoute'
import { writeSession } from '../../auth/sessionStorage'
import type { Session } from '../../auth/sessionStorage'

const futureDate = new Date(Date.now() + 3600 * 1000)

const validSession: Session = {
  accessToken: 'test-token',
  tokenType: 'Bearer',
  userId: 'user-id',
  email: 'test@example.com',
  expiresAt: futureDate,
}

function LocationProbe() {
  const loc = useLocation()
  return <div data-testid="location">{loc.pathname}{loc.search}</div>
}

beforeEach(() => {
  localStorage.clear()
})

describe('ProtectedRoute', () => {
  it('(a) redirects to /login?returnTo=%2Fdashboard when no session', () => {
    render(
      <MemoryRouter initialEntries={['/dashboard']}>
        <AuthProvider>
          <Routes>
            <Route path="/login" element={<LocationProbe />} />
            <Route
              path="/dashboard"
              element={
                <ProtectedRoute>
                  <div data-testid="protected">ok</div>
                </ProtectedRoute>
              }
            />
          </Routes>
        </AuthProvider>
      </MemoryRouter>
    )
    const loc = screen.getByTestId('location')
    expect(loc.textContent).toBe('/login?returnTo=%2Fdashboard')
  })

  it('(b) renders children when session is present', () => {
    writeSession(validSession)
    render(
      <MemoryRouter initialEntries={['/dashboard']}>
        <AuthProvider>
          <Routes>
            <Route
              path="/dashboard"
              element={
                <ProtectedRoute>
                  <div data-testid="protected">ok</div>
                </ProtectedRoute>
              }
            />
          </Routes>
        </AuthProvider>
      </MemoryRouter>
    )
    expect(screen.getByTestId('protected')).toBeInTheDocument()
  })
})
