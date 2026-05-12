import { useState } from 'react'
import { Menu } from 'lucide-react'
import { MainNav } from './MainNav'

export interface NavigationItem {
  label: string
  href: string
  isActive?: boolean
  badge?: number
}

export interface ShellUser {
  name: string
  email?: string
  avatarUrl?: string
}

interface AppShellProps {
  children: React.ReactNode
  navigationItems: NavigationItem[]
  user?: ShellUser
  onNavigate?: (href: string) => void
  onLogout?: () => void
}

export function AppShell({ children, navigationItems, user, onNavigate, onLogout }: AppShellProps) {
  const [sidebarOpen, setSidebarOpen] = useState(false)

  const handleNavigate = (href: string) => {
    onNavigate?.(href)
    setSidebarOpen(false)
  }

  return (
    <div
      className="flex h-screen overflow-hidden bg-slate-50 dark:bg-slate-950"
      style={{ fontFamily: 'Inter, sans-serif' }}
    >
      {/* Mobile backdrop */}
      {sidebarOpen && (
        <div
          className="fixed inset-0 z-20 bg-slate-900/60 backdrop-blur-sm lg:hidden"
          onClick={() => setSidebarOpen(false)}
        />
      )}

      {/* Sidebar */}
      <aside
        className={[
          'fixed inset-y-0 left-0 z-30 w-64',
          'transform transition-transform duration-300 ease-in-out',
          'lg:relative lg:translate-x-0 lg:z-auto lg:shrink-0',
          sidebarOpen ? 'translate-x-0' : '-translate-x-full',
        ].join(' ')}
      >
        <MainNav
          items={navigationItems}
          user={user}
          onNavigate={handleNavigate}
          onLogout={onLogout}
        />
      </aside>

      {/* Main content column */}
      <div className="flex flex-col flex-1 min-w-0 overflow-hidden">
        {/* Mobile top bar */}
        <header className="lg:hidden flex items-center h-14 px-4 gap-3 border-b border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900 shrink-0">
          <button
            onClick={() => setSidebarOpen(true)}
            className="p-2 rounded-lg text-slate-500 hover:text-slate-800 dark:hover:text-slate-200 hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors"
            aria-label="Open navigation"
          >
            <Menu className="w-5 h-5" strokeWidth={1.75} />
          </button>
          <span
            className="text-lg font-bold text-violet-600 dark:text-violet-400"
            style={{ fontFamily: "'Space Grotesk', sans-serif" }}
          >
            TrackFlow
          </span>
        </header>

        {/* Scrollable content area */}
        <main className="flex-1 overflow-y-auto">
          {children}
        </main>
      </div>
    </div>
  )
}
