# Tailwind Color Configuration

TrackFlow uses **Tailwind CSS v4** built-in colors. No custom color configuration is needed.

## Color Palette

| Role      | Tailwind Color | Usage |
|-----------|---------------|-------|
| Primary   | `violet`      | Buttons, active nav, links, progress bars |
| Secondary | `amber`       | Warnings, billing badges, notification counts |
| Neutral   | `slate`       | Backgrounds, borders, body text, cards |

## Key Utility Classes

### Primary (Violet)
```
bg-violet-600         — primary buttons
bg-violet-50          — active nav background (light)
bg-violet-500/10      — tinted icon backgrounds
text-violet-700       — active nav text (light)
text-violet-400       — active nav text (dark)
border-violet-600     — active tab indicator
ring-violet-200       — avatar rings (light)
```

### Secondary (Amber)
```
bg-amber-100          — notification badge background
text-amber-700        — notification badge text
bg-amber-50           — billable indicator background
text-amber-600        — idle status, warning text
```

### Neutral (Slate)
```
bg-slate-50  / dark:bg-slate-950   — page background
bg-white     / dark:bg-slate-900   — card background
bg-slate-100 / dark:bg-slate-800   — subtle backgrounds
border-slate-200 / dark:border-slate-800 — card borders
text-slate-900 / dark:text-white   — primary text
text-slate-500 / dark:text-slate-400    — secondary text
text-slate-400 / dark:text-slate-500    — placeholder text
```

## Dark Mode

All components support dark mode via Tailwind's `dark:` variant. Dark mode is activated by adding the `dark` class to the `<html>` element.

```html
<html class="dark">
```

Or use `prefers-color-scheme` media query with Tailwind's media strategy.
