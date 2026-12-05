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
| `webui/e2e` | `node e2e/messages-example.mjs` rewrites the labels of `foundry-api.yaml` even with `--help`. Microcks answers a query or path parameter only if it carries an example (else 400); a multipart body that uploads files is empty in Playwright's `postData()`, so check forms in adapter unit tests. |
| `scripts/migration/` | `svelte2react --lib` copies API paths and `FormData` builders into use cases: move them to the HTTP adapter by hand (and their test cases to the adapter test); the screen skeleton's ViewModel is only worth its state list. |
| `scripts/migration/` | `svelte2react` now converts the View markup (`svelte-markup.mjs`), so the generated View takes `{ viewModel: vm }` and reads `vm.<name>`; it parses as TSX for every screen but the names the ViewModel lacks (use cases, imports, helpers) are listed in the View header, and each `{@const}`, `{#await}`, `bind:this` and `bind:` on an each variable still needs a hand port. |
| `webui/e2e` | Microcks answers 404 (no body) when the example of a path parameter is not named like the example of the answer (`examples: {pending: …}` on both), and 400 « response … does not exist » when a query parameter is declared with an example of another name: leave a filter such as `?proposal=` undeclared, Microcks then serves the one example whatever the query. An `examples:` key written one level too shallow still parses as YAML and silently drops the example. |
| `scripts/migration/` | For Review (1 000 lines of Svelte) `svelte2react` saved the lib tests (copied whole, 5 type fixes each) and the View's markup (kept about 60 %: ids, classes, `ui.*` keys, structure); the ViewModel was only a list of `TODO port` stubs, and the View's inline logic (`itemKey(item) === …`, `onDecide('accept', item)`, `{@const}`) had to become ViewModel rows by hand. Port a lib module with `any` first, then tighten with `tsc`: parameters as the narrowest structural type keep the Svelte test fixtures valid. |
| `webui/e2e` | A YAML alias (`value: *anchor`) in an OpenAPI example reaches Microcks as the scalar "anchor": copy the example. A path parameter with an example is dispatched on it (an id the contract does not name answers 404, even with a single example), so name every id a spec uses. |
| `webui/` | Form controls do not inherit `color`: a Svelte rule set that never set it looked right in light and unreadable in Deep Ink; give `input, textarea` `color: var(--ink)` when porting. |
