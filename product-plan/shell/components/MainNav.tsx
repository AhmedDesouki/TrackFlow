import { LayoutDashboard, Timer, FolderKanban, FileBarChart2, Users2, Bell } from 'lucide-react'
import type { ElementType } from 'react'
import { UserMenu } from './UserMenu'
import type { NavigationItem, ShellUser } from './AppShell'

const ICONS: Record<string, ElementType> = {
  '/dashboard': LayoutDashboard,
  '/time-tracker': Timer,
  '/projects': FolderKanban,
  '/reports': FileBarChart2,
  '/team': Users2,
}

interface MainNavProps {
  items: NavigationItem[]
  user?: ShellUser
  onNavigate?: (href: string) => void
  onLogout?: () => void
}

export function MainNav({ items, user, onNavigate, onLogout }: MainNavProps) {
  return (
    <nav
      className="flex flex-col h-full bg-white dark:bg-slate-900 border-r border-slate-200 dark:border-slate-800"
      style={{ fontFamily: 'Inter, sans-serif' }}
    >
      {/* Logo */}
      <div className="flex items-center h-16 px-5 border-b border-slate-200 dark:border-slate-800 shrink-0">
        <div className="flex items-center gap-2.5">
          <div className="w-8 h-8 rounded-lg bg-violet-600 flex items-center justify-center shrink-0">
            <Timer className="w-4 h-4 text-white" strokeWidth={2.25} />
          </div>
          <span
            className="text-[17px] font-bold tracking-tight text-slate-900 dark:text-white"
            style={{ fontFamily: "'Space Grotesk', sans-serif" }}
          >
            TrackFlow
          </span>
        </div>
      </div>

      {/* Navigation items */}
      <div className="flex-1 overflow-y-auto px-3 py-4">
        <p className="px-3 mb-2 text-[11px] font-semibold uppercase tracking-widest text-slate-400 dark:text-slate-500">
          Navigation
        </p>
        <div className="space-y-0.5">
          {items.map((item) => {
            const Icon = ICONS[item.href] ?? LayoutDashboard
            return (
              <button
                key={item.href}
                onClick={() => onNavigate?.(item.href)}
                className={[
                  'w-full flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm transition-colors duration-150',
                  item.isActive
                    ? 'bg-violet-50 dark:bg-violet-500/10 text-violet-700 dark:text-violet-300 font-semibold'
                    : 'font-medium text-slate-600 dark:text-slate-400 hover:bg-slate-100 dark:hover:bg-slate-800 hover:text-slate-900 dark:hover:text-slate-100',
                ].join(' ')}
              >
                <Icon
                  className={[
                    'w-[18px] h-[18px] shrink-0',
                    item.isActive ? 'text-violet-600 dark:text-violet-400' : '',
                  ].join(' ')}
                  strokeWidth={item.isActive ? 2.25 : 1.75}
                />
                <span className="flex-1 text-left">{item.label}</span>
                {item.badge != null && item.badge > 0 && (
                  <span className="text-xs font-semibold bg-amber-100 dark:bg-amber-500/20 text-amber-700 dark:text-amber-300 rounded-full px-1.5 py-0.5 leading-none">
                    {item.badge}
                  </span>
                )}
              </button>
            )
          })}
        </div>
      </div>

      {/* Bottom: Notifications + User Menu */}
      <div className="px-3 pb-3 shrink-0">
        <div className="border-t border-slate-200 dark:border-slate-800 pt-3 space-y-0.5">
          <button
            onClick={() => onNavigate?.('/notifications')}
            className="w-full flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium text-slate-600 dark:text-slate-400 hover:bg-slate-100 dark:hover:bg-slate-800 hover:text-slate-900 dark:hover:text-slate-100 transition-colors duration-150"
          >
            <Bell className="w-[18px] h-[18px] shrink-0" strokeWidth={1.75} />
            <span className="flex-1 text-left">Notifications</span>
            <span className="text-xs font-semibold bg-amber-100 dark:bg-amber-500/20 text-amber-700 dark:text-amber-300 rounded-full px-1.5 py-0.5 leading-none">
              3
            </span>
          </button>

          <UserMenu user={user} onLogout={onLogout} />
        </div>
      </div>
    </nav>
  )
}
