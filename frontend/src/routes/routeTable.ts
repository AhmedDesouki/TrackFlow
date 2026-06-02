export interface NavItemBase { label: string; href: string }

export const NAV_ITEMS_BASE: ReadonlyArray<NavItemBase> = [
  { label: 'Dashboard',           href: '/dashboard'     },
  { label: 'Time Tracker',        href: '/time-tracker'  },
  { label: 'Projects & Clients',  href: '/projects'      },
  { label: 'Reports & Invoices',  href: '/reports'       },
  { label: 'Team Management',     href: '/team'          },
  { label: 'Notifications',       href: '/notifications' },
]

export function deriveActiveItem(pathname: string): NavItemBase | undefined {
  return NAV_ITEMS_BASE.find(
    item => pathname === item.href || pathname.startsWith(item.href + '/')
  )
}
