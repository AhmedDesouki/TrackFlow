# TrackFlow — UI Design Handoff Package

This package contains everything needed to implement TrackFlow's UI in a real codebase.

## What's Included

```
product-plan/
├── product-overview.md          # Product summary and implementation sequence
├── prompts/                     # Ready-to-use prompts for coding agents
│   ├── one-shot-prompt.md       # Full implementation in one session
│   └── section-prompt.md        # Template for section-by-section implementation
├── instructions/                # Detailed implementation guides
│   ├── one-shot-instructions.md # All milestones combined
│   └── incremental/             # Milestone-by-milestone
│       ├── 01-shell.md
│       ├── 02-time-tracker.md
│       ├── 03-projects-and-clients.md
│       ├── 04-dashboard.md
│       ├── 05-reports-and-invoices.md
│       └── 06-team-management.md
├── design-system/               # Design tokens
│   ├── tokens.css               # CSS custom properties
│   ├── tailwind-colors.md       # Tailwind color configuration
│   └── fonts.md                 # Google Fonts setup
├── data-shapes/                 # TypeScript interfaces for all sections
│   ├── README.md
│   └── overview.ts
├── shell/                       # Application shell components
│   ├── README.md
│   └── components/
│       ├── AppShell.tsx
│       ├── MainNav.tsx
│       ├── UserMenu.tsx
│       └── index.ts
└── sections/                    # One folder per section
    ├── time-tracker/
    ├── projects-and-clients/
    ├── dashboard/
    ├── reports-and-invoices/
    └── team-management/
```

Each section folder contains:
- `README.md` — Feature overview and design intent
- `tests.md` — UI behavior test specs
- `types.ts` — TypeScript interfaces
- `sample-data.json` — Test data
- `components/` — Ready-to-use React components
- `screenshot.png` — Visual reference (where captured)

## Quick Start

**Full implementation in one go:**
Copy the prompt from `prompts/one-shot-prompt.md` into your coding agent.

**Section by section:**
1. Start with `prompts/section-prompt.md` and fill in `[SECTION]`
2. Provide `product-overview.md` alongside the section prompt
3. Work through milestones in order (shell first, then sections)

## Tech Requirements

- React 18+
- TypeScript
- Tailwind CSS v4
- lucide-react (for icons)
- Space Grotesk, Inter, JetBrains Mono (Google Fonts)
