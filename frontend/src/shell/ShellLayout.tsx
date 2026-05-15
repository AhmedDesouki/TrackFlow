import { useLocation, useNavigate, Outlet } from 'react-router-dom'
import { AppShell, type NavigationItem } from '../../../product-plan/shell/components'
import { NAV_ITEMS_BASE, deriveActiveItem } from '../routes/routeTable'
import { useAuth } from '../auth/AuthContext'

export function ShellLayout() {
  const { pathname } = useLocation()
  const navigate = useNavigate()
  const { session, signOut } = useAuth()
  const active = deriveActiveItem(pathname)
  const items: NavigationItem[] = NAV_ITEMS_BASE
    .filter(i => i.href !== '/notifications')
    .map(i => ({ ...i, isActive: i === active }))
  const name = session ? session.email.split('@')[0] : 'User'
  return (
    <AppShell
      navigationItems={items}
      user={{ name, email: session?.email }}
      onNavigate={(href) => navigate(href)}
      onLogout={() => { signOut(); navigate('/login') }} // FR-016 / FR-021
    >
      <Outlet />
    </AppShell>
  )
}
