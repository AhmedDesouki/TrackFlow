import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen } from '@testing-library/react'
import { MemoryRouter, Routes, Route } from 'react-router-dom'
import { AuthProvider } from '../../auth/AuthContext'
import { ShellLayout } from '../../shell/ShellLayout'
import { writeSession } from '../../auth/sessionStorage'
import type { Session } from '../../auth/sessionStorage'
import type { NavigationItem } from '../../../../product-plan/shell/components'

const futureDate = new Date(Date.now() + 3600 * 1000)
const session: Session = {
  accessToken: 'tok',
  tokenType: 'Bearer',
  userId: 'uid',
  email: 'test@example.com',
  expiresAt: futureDate,
}

let capturedItems: NavigationItem[] = []

vi.mock('../../../../product-plan/shell/components', () => ({
  AppShell: ({ navigationItems, children }: { navigationItems: NavigationItem[]; children: React.ReactNode }) => {
    capturedItems = navigationItems
    return <div data-testid="shell">{children}</div>
  },
}))

beforeEach(() => {
  localStorage.clear()
  capturedItems = []
  writeSession(session)
})

function renderAt(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <AuthProvider>
        <Routes>
          <Route path="*" element={<ShellLayout />} />
        </Routes>
      </AuthProvider>
    </MemoryRouter>
  )
}

describe('ShellLayout active nav', () => {
  it('(a) at /dashboard, Dashboard item is active', () => {
    renderAt('/dashboard')
    const active = capturedItems.filter(i => i.isActive)
    expect(active).toHaveLength(1)
    expect(active[0].label).toBe('Dashboard')
  })

  it('(b) at /projects, only Projects & Clients is active', () => {
    renderAt('/projects')
    const active = capturedItems.filter(i => i.isActive)
    expect(active).toHaveLength(1)
    expect(active[0].label).toBe('Projects & Clients')
  })

  it('(c) at /projects/123, Projects & Clients still active (prefix match)', () => {
    renderAt('/projects/123')
    const active = capturedItems.filter(i => i.isActive)
    expect(active).toHaveLength(1)
    expect(active[0].label).toBe('Projects & Clients')
  })

  it('(d) at /wat, no nav item is active', () => {
    renderAt('/wat')
    const active = capturedItems.filter(i => i.isActive)
    expect(active).toHaveLength(0)
  })
})
