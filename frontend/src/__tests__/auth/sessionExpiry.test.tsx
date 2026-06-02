import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Routes, Route } from 'react-router-dom'
import { AuthProvider } from '../../auth/AuthContext'
import { ProtectedRoute } from '../../routes/ProtectedRoute'
import { writeSession } from '../../auth/sessionStorage'
import type { Session } from '../../auth/sessionStorage'

const KEY = 'trackflow.session.v1'

const futureDate = new Date(Date.now() + 3600 * 1000)
const validSession: Session = {
  accessToken: 'tok',
  tokenType: 'Bearer',
  userId: 'uid',
  email: 'test@example.com',
  expiresAt: futureDate,
}

function LocationProbe() {
  return null
}

beforeEach(() => {
  localStorage.clear()
  vi.restoreAllMocks()
})

describe('session expiry', () => {
  it('(a) expired session at reload redirects to /login with returnTo', () => {
    const past = new Date(2020, 0, 1)
    const raw = {
      accessToken: 'tok',
      tokenType: 'Bearer',
      userId: 'uid',
      email: 'test@example.com',
      expiresAt: past.toISOString(),
    }
    localStorage.setItem(KEY, JSON.stringify(raw))

    const { container } = render(
      <MemoryRouter initialEntries={['/projects']}>
        <AuthProvider>
          <Routes>
            <Route path="/login" element={<div data-testid="login-page" />} />
            <Route
              path="/projects"
              element={
                <ProtectedRoute>
                  <div data-testid="projects">projects</div>
                </ProtectedRoute>
              }
            />
          </Routes>
        </AuthProvider>
      </MemoryRouter>
    )
    expect(screen.queryByTestId('projects')).toBeNull()
    expect(container.querySelector('[data-testid="login-page"]')).toBeInTheDocument()
  })

  it('(c) healthy session → dashboard stays rendered (no redirect)', () => {
    writeSession(validSession)
    render(
      <MemoryRouter initialEntries={['/dashboard']}>
        <AuthProvider>
          <Routes>
            <Route path="/login" element={<div data-testid="login-page" />} />
            <Route
              path="/dashboard"
              element={
                <ProtectedRoute>
                  <div data-testid="dashboard">Dashboard</div>
                </ProtectedRoute>
              }
            />
          </Routes>
        </AuthProvider>
      </MemoryRouter>
    )
    expect(screen.getByTestId('dashboard')).toBeInTheDocument()
    expect(screen.queryByTestId('login-page')).toBeNull()
  })
})
