# Typography Setup

TrackFlow uses three Google Fonts. Add these to your HTML `<head>` or CSS.

## Google Fonts Import

Add to your `<head>`:

```html
<link rel="preconnect" href="https://fonts.googleapis.com">
<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
<link href="https://fonts.googleapis.com/css2?family=Space+Grotesk:wght@400;500;600;700&family=Inter:wght@400;500;600;700&family=JetBrains+Mono:wght@400;500;600;700&display=swap" rel="stylesheet">
```

Or via CSS `@import`:

```css
@import url('https://fonts.googleapis.com/css2?family=Space+Grotesk:wght@400;500;600;700&family=Inter:wght@400;500;600;700&family=JetBrains+Mono:wght@400;500;600;700&display=swap');
```

## Font Usage

| Font           | Variable          | Usage |
|----------------|------------------|-------|
| Space Grotesk  | `--font-heading` | Section titles, card headings, large values, logo, stat numbers |
| Inter          | `--font-body`    | Body text, labels, nav items, descriptions, all UI text |
| JetBrains Mono | `--font-mono`    | Time values (HH:MM:SS), hours, dollar amounts, dates, tabular data |

## Applying Fonts

The shell applies `Inter` globally via `fontFamily: 'Inter, sans-serif'` on the root container.
Override with inline styles where needed:

```tsx
// Heading font
style={{ fontFamily: "'Space Grotesk', sans-serif" }}

// Mono font (time/numbers)
style={{ fontFamily: "'JetBrains Mono', monospace" }}
```

Use the `tabular-nums` Tailwind utility class on all numeric displays to prevent layout shift.

## Body Default

Set Inter as the default body font in your global CSS:

```css
body {
  font-family: 'Inter', sans-serif;
}
```
