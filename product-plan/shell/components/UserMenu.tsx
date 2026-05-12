import { useState } from 'react'
import { LogOut, ChevronUp } from 'lucide-react'
import type { ShellUser } from './AppShell'

interface UserMenuProps {
  user?: ShellUser
  onLogout?: () => void
}

export function UserMenu({ user, onLogout }: UserMenuProps) {
  const [open, setOpen] = useState(false)

  const initials = user?.name
    ? user.name
        .split(' ')
        .map((n) => n[0])
        .join('')
        .toUpperCase()
        .slice(0, 2)
    : 'U'

  return (
    <div className="relative">
      {/* Invisible backdrop to close on outside click */}
      {open && (
        <div
          className="fixed inset-0 z-10"
          onClick={() => setOpen(false)}
        />
      )}

      {/* Dropdown (opens upward) */}
      {open && (
        <div className="absolute bottom-full left-0 right-0 mb-1 z-20 bg-white dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl shadow-xl shadow-slate-900/10 overflow-hidden">
          <div className="px-3.5 py-3 border-b border-slate-100 dark:border-slate-700">
            <p className="text-xs font-semibold text-slate-900 dark:text-slate-100 truncate">
              {user?.name ?? 'Guest'}
            </p>
            {user?.email && (
              <p className="text-xs text-slate-500 dark:text-slate-400 truncate mt-0.5">
                {user.email}
              </p>
            )}
          </div>
          <button
            onClick={() => {
              onLogout?.()
              setOpen(false)
            }}
            className="w-full flex items-center gap-2.5 px-3.5 py-2.5 text-sm font-medium text-red-600 dark:text-red-400 hover:bg-red-50 dark:hover:bg-red-500/10 transition-colors"
          >
            <LogOut className="w-4 h-4 shrink-0" strokeWidth={1.75} />
            Sign out
          </button>
        </div>
      )}

      {/* Trigger */}
      <button
        onClick={() => setOpen(!open)}
        className="w-full flex items-center gap-3 px-3 py-2.5 rounded-lg hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors duration-150"
      >
        {user?.avatarUrl ? (
          <img
            src={user.avatarUrl}
            alt={user.name}
            className="w-7 h-7 rounded-full object-cover ring-2 ring-violet-200 dark:ring-violet-800 shrink-0"
          />
        ) : (
          <div className="w-7 h-7 rounded-full bg-violet-100 dark:bg-violet-900/60 flex items-center justify-center shrink-0 ring-2 ring-violet-200 dark:ring-violet-800">
            <span className="text-[11px] font-bold text-violet-700 dark:text-violet-300">
              {initials}
            </span>
          </div>
        )}

        <div className="flex-1 min-w-0 text-left">
          <p className="text-sm font-medium text-slate-900 dark:text-slate-100 truncate leading-none">
            {user?.name ?? 'Guest'}
          </p>
          {user?.email && (
            <p className="text-[11px] text-slate-500 dark:text-slate-400 truncate mt-0.5">
              {user.email}
            </p>
          )}
        </div>

        <ChevronUp
          className={[
            'w-4 h-4 shrink-0 text-slate-400 transition-transform duration-200',
            open ? 'rotate-180' : '',
          ].join(' ')}
          strokeWidth={1.75}
        />
      </button>
    </div>
  )
}
