# Migration lessons

What the migration to .NET and React taught, so that the next screen or module does not learn it again.
One line per lesson, newest last.

| Where | Lesson |
| --- | --- |
| `webui/` | npm 11 crashes (`reading 'edgesOut'`) on vitest 5.1's peer set; `webui/.npmrc` sets `legacy-peer-deps=true`. |
| `webui/` | `@types/react-dom` 19.3 needs `@types/react` 19.3, not 19.2. |
| `webui/` | jsdom has no constructable stylesheets: the element falls back to a `<style>` tag in its shadow root. |
| `scripts/migration/` | Node 22 reads `node --test <directory>` as a module: pass the quoted glob `"scripts/migration/*.test.mjs"`. |
| `scripts/migration/` | `svelte2react` keeps each Svelte statement it cannot translate as a `TODO port` comment; top-level `const f = () =>` helpers are not extracted yet. |
