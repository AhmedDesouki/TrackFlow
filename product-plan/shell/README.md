# Application Shell

## Overview

TrackFlow uses a fixed left sidebar (256px / `w-64`) with a scrollable main content area to the right. The sidebar provides persistent access to all five product sections, a notifications item with an unread count badge, and a user menu anchored at the bottom.

On mobile and tablet, the sidebar collapses into a slide-in overlay triggered by a hamburger button in a top bar.

## Navigation Structure

| Label             | Route          | Notes |
|------------------|----------------|-------|
| Dashboard         | `/dashboard`   | Default home view |
| Time Tracker      | `/time-tracker`|       |
| Projects & Clients| `/projects`    |       |
| Reports & Invoices| `/reports`     |       |
| Team Management   | `/team`        |       |
| Notifications     | `/notifications`| Secondary; shown with unread count badge |

## Design Details

- **Logo:** Violet-600 rounded square icon with a Timer icon + "TrackFlow" in Space Grotesk bold
- **Active nav item:** `bg-violet-50` / `dark:bg-violet-500/10`, `text-violet-700` / `dark:text-violet-300`, semibold weight, violet icon
- **Hover:** `bg-slate-100` / `dark:bg-slate-800`, `text-slate-900` / `dark:text-slate-100`
- **Notification badge:** Amber background with count
- **User menu:** Bottom of sidebar; shows avatar (initials fallback with violet ring), name, and email. Click opens upward popover with "Sign out" action in red.

## Responsive Behavior

- **Desktop (lg+):** Sidebar always visible and static. Content fills remaining width.
- **Tablet + Mobile:** Sidebar hidden; hamburger button in top bar opens it as a full-height slide-in overlay with dark backdrop.

## Components

- `AppShell` — Root layout wrapper; manages sidebar open/close state
- `MainNav` — Sidebar navigation with logo, nav items, notifications, and user menu
- `UserMenu` — Avatar button + upward dropdown with sign out action

## Wiring Up

```tsx
import { AppShell } from './shell/components'

const navItems = [
  { label: 'Dashboard',          href: '/dashboard',    isActive: true },
  { label: 'Time Tracker',       href: '/time-tracker'  },
  { label: 'Projects & Clients', href: '/projects'      },
  { label: 'Reports & Invoices', href: '/reports'       },
  { label: 'Team Management',    href: '/team'          },
]

function App() {
  return (
    <AppShell
      navigationItems={navItems}
      user={{ name: 'Jane Doe', email: 'jane@example.com' }}
      onNavigate={(href) => router.push(href)}
      onLogout={() => signOut()}
    >
      <YourPageContent />
    </AppShell>
  )
}
```
