# Migration lessons: M7 React, visual fidelity

What comparing the React page with the Svelte one pixel by pixel taught, so that the next port does not learn it again.
One line per lesson, newest last. The other files are listed in [README.md](README.md).

| Where | Lesson |
| --- | --- |
| `webui/src/**/*.css` | Merging every Svelte `<style>` into one global sheet loses Svelte's scoping: a `.card h3` of one screen restyles another, and a rule trimmed as a duplicate was not one. Each component keeps its own sheet beside it, wrapped in `@scope (<its root>) to (<the roots of its children>)` by `scripts/migration/svelte-styles.mjs`; `element/theme.ts` gathers them (`import.meta.glob`), the page frame (`app/App.css`) first. `@scope` never matches its own root: a rule naming the root also needs its `:scope` form, which the script writes. |
| `webui/src/**/*View.tsx` | JSX drops the line break between two inline siblings that Svelte keeps as a space: `<button>Accept</button>` then `<button>Edit</button>` on the next line touch in React. Write `{' '}` before the second (and before a `{cond ? <span…> : null}` that follows an inline element). Svelte trims the whitespace at the start and end of an `{#if}` block, so none goes inside it. Comparing the text nodes of both DOMs (whitespace between two inline elements) finds every case the screenshots show. |
| `webui/` | The page frame (logo, team space, search, connections, the « Working without Microcks » banner, the first launch) lived in `MicrocksFoundry.svelte`, not in a screen, and was not ported with the screens: check the root component as a screen of its own. |
