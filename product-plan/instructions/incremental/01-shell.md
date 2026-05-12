# Milestone 1: Shell

> **Provide alongside:** `product-plan/product-overview.md`
> **Prerequisites:** None

---

## About This Handoff

**What you're receiving:**
- Finished UI designs (React components with full styling)
- Product requirements and user flow specifications
- Design system tokens (colors, typography)
- Sample data showing the shape of data components expect
- Test specs focused on user-facing behavior

**Your job:**
- Integrate these components into your application
- Wire up callback props to your routing and business logic
- Replace sample data with real data from your backend
- Implement loading, error, and empty states

The components are props-based — they accept data and fire callbacks. How you architect the backend, data layer, and business logic is up to you.

---

## Goal

Set up the design tokens and application shell — the persistent navigation chrome that wraps all sections.

## Design System

Configure your styling system with these tokens:

- See `product-plan/design-system/tokens.css` for CSS custom properties
- See `product-plan/design-system/tailwind-colors.md` for Tailwind color roles and utility classes
- See `product-plan/design-system/fonts.md` for Google Fonts setup

**Color palette:**
- Primary: `violet` (buttons, links, active states, accents)
- Secondary: `amber` (warnings, highlights)
- Neutral: `slate` (backgrounds, borders, text)

**Typography:**
- Headings/UI: Space Grotesk
- Body: Inter
- Numbers/Mono: JetBrains Mono

Add the Google Fonts import from `product-plan/design-system/fonts.md` to your app's entry HTML.

## Application Shell

Copy the shell components from `product-plan/shell/components/` to your project:

- `AppShell.tsx` — Main layout wrapper (fixed sidebar + content area)
- `MainNav.tsx` — Left navigation with icon links
- `UserMenu.tsx` — User avatar and menu at the bottom of the sidebar
- `index.ts` — Barrel export

**Shell layout:**
- Fixed `w-64` left sidebar, full-height
- Content area fills remaining width with `overflow-y-auto`
- Dark background on sidebar (`slate-950`), light content area

**Wire Up Navigation:**

Connect the navigation items to your router:

| Label | Route |
|-------|-------|
| Dashboard | `/dashboard` |
| Time Tracker | `/time-tracker` |
| Projects | `/projects` |
| Reports | `/reports` |
| Team | `/team` |
| Notifications | `/notifications` |

**User Menu:**

The user menu expects:
- User name (string)
- Avatar URL (optional string)
- Logout callback (`onLogout: () => void`)

## Files to Reference

- `product-plan/design-system/` — Design tokens
- `product-plan/shell/README.md` — Shell design intent and nav structure
- `product-plan/shell/components/` — Shell React components

## Done When

- [ ] Design tokens (colors, fonts) are configured
- [ ] Shell renders with the left sidebar navigation
- [ ] Navigation links route to the correct pages
- [ ] User menu shows user name and avatar
- [ ] Clicking logout fires the logout handler
- [ ] Responsive on mobile (sidebar collapses or slides in)
