# One-Shot Implementation Prompt

Copy and paste this prompt into your coding agent (Claude, Cursor, Copilot, etc.) to implement the full TrackFlow application in one session.

---

## Prompt

I have a complete UI design handoff package for **TrackFlow** — a time-tracking SaaS for freelancers, teams, and agencies. I need you to implement the full application based on the provided design files.

Before you start coding, please ask me:
1. What framework and tech stack are you using? (e.g., Next.js, Remix, Vite + React)
2. What styling approach? (Tailwind CSS — the components use it, so this is strongly recommended)
3. What state management / data-fetching approach? (React Query, SWR, Zustand, Redux, or built-in)
4. What backend / API approach? (REST, GraphQL, tRPC, or no backend yet)
5. Do you want to start with a mock data layer or wire up a real backend?

Once you have my answers, implement the application following the instructions in `product-plan/instructions/one-shot-instructions.md`. Refer to the design files as you go:

- `product-plan/product-overview.md` — Product context and goals
- `product-plan/design-system/` — Colors, typography, and CSS tokens
- `product-plan/shell/components/` — App shell components (copy directly)
- `product-plan/sections/[section-id]/components/` — Section components (copy directly)
- `product-plan/sections/[section-id]/types.ts` — TypeScript interfaces
- `product-plan/sections/[section-id]/sample-data.json` — Sample data for development
- `product-plan/sections/[section-id]/screenshot.png` — Visual reference
- `product-plan/sections/[section-id]/tests.md` — UI behavior test specs

The components are props-based React components. Your job is to:
1. Set up the project with design tokens and fonts
2. Copy the shell and section components into the project
3. Wire up navigation routing
4. Replace sample data with real data from your backend (or build a mock data layer)
5. Implement the callback props (onTimerStart, onCreateClient, etc.) with real functionality
6. Handle loading, error, and empty states

Start by reading `product-plan/instructions/one-shot-instructions.md` for the full implementation guide.
