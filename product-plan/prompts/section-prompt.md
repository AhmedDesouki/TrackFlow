# Section-by-Section Prompt Template

Use this template to implement TrackFlow one milestone at a time. Replace `[SECTION_NAME]` and `[SECTION_ID]` with the specific section you're implementing.

---

## Prompt Template

I'm implementing **TrackFlow** incrementally. I've already completed: [list what's done, e.g., "the shell and time tracker"].

Now I need to implement **[SECTION_NAME]**.

Please read the implementation guide at `product-plan/instructions/incremental/[NN]-[SECTION_ID].md` for full details. Here's a quick summary of what you're building:

- **Section:** [SECTION_NAME]
- **Components location:** `product-plan/sections/[SECTION_ID]/components/`
- **Types:** `product-plan/sections/[SECTION_ID]/types.ts`
- **Sample data:** `product-plan/sections/[SECTION_ID]/sample-data.json`
- **Tests:** `product-plan/sections/[SECTION_ID]/tests.md`
- **Visual reference:** `product-plan/sections/[SECTION_ID]/screenshot.png`

Before you start, ask me:
1. What route/URL should this section live at?
2. Should I wire up real data now, or start with the sample data?
3. Are there any existing services or hooks I should integrate with?

Then:
1. Copy the components from `product-plan/sections/[SECTION_ID]/components/` into the project
2. Add the route in the app router
3. Wire the component props to real data and callbacks
4. Implement the callback handlers (the business logic behind each action)
5. Handle loading, error, and empty states
6. Run the UI behavior tests from `tests.md`

---

## Section Order

Implement in this order (each builds on the previous):

1. **Shell** — `product-plan/instructions/incremental/01-shell.md`
2. **Time Tracker** — `product-plan/instructions/incremental/02-time-tracker.md`
3. **Projects & Clients** — `product-plan/instructions/incremental/03-projects-and-clients.md`
4. **Dashboard** — `product-plan/instructions/incremental/04-dashboard.md`
5. **Reports & Invoices** — `product-plan/instructions/incremental/05-reports-and-invoices.md`
6. **Team Management** — `product-plan/instructions/incremental/06-team-management.md`
