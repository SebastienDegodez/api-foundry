# Web UI rules for agents

## Architecture

- Follow MVVM in clean architecture: View (TSX) → ViewModel hook `use…ViewModel` → use case (`src/<feature>/application/`, or `src/shared/application/` when several features' screens use it) → the feature's port `<Feature>Gateway` (`src/<feature>/application/`, only the methods it calls) ← HTTP adapter `httpFoundryApi` (`src/shared/infrastructure/`), which serves every gateway; `src/app/` builds it and hands it to each feature. The data of the API, the labels, the diff helpers and the pure functions on that data that several features' use cases call (a repository as an option, the path of a picked file, the sources of a contract) are the shared kernel, `src/shared/kernel/`: every layer of every feature may read it, and it reads nothing else. A feature's use cases never reach `src/shared/application/`.
- Never import a feature from another: put what several features use in `src/shared/`, and join two features' screens in `src/app/` (`AuditWithCorrection`).
- Keep `npm run lint` free of errors: `eslint/clean-architecture.js`, copied from the Skraft skill clean-architecture-react, guards these boundaries. The rules still broken are warnings in the files `eslint.config.js` lists; a file leaves its list once fixed, never joins it.
- Keep the View free of logic and business rules.
- Write use cases in plain TypeScript, without React and without `fetch`.
- Put one feature per folder in `src/<feature>/`: its screen in `ui/` (View, ViewModel and Screen side by side), its use cases in `application/`.
- Put each screen's zones in the order of its mock-up (`docs/ui/*.png`, PRD §19).
- Read each zone on its own: a failing zone leaves the others shown.
- Drop an answer that arrives after the screen, the proposal or the input it was asked for has changed.
- Put the custom element in `src/element/`, the standalone page in `src/shell/`, the composition root in `src/app/App/App.tsx`.
- Keep a style beside its component when no other component uses it; share only tokens (`src/theme/`).
- In an `@scope … to (…)`, name the element that ends the scope (`.finding`), never its children (`.finding > *`): SonarQube reads that `*` as an invalid prelude and fails the pull request.
- Follow the React rules of vercel-labs/agent-skills.

## Text and look

- Never write user-facing text in code: labels are keys `ui.*` served by `GET /api/messages`.
- Write a refusal again from `ui.refusal.<reason>` and its parameters, so a language switch rewrites it.
- Make every text and field pass WCAG AA (4.5:1) in light and dark.
- Give an action button the classes of the primitive `src/shared/buttons.css` (`primary` or `secondary`, plus `small` in a row): 40 px at 14 px, 30 px at 13 px, a legible disabled state. A screen's sheet writes only what differs (a secondary contour, a margin), never a copy of the primitive.
- Read brand tokens `--foundry-*` from the page; the element falls back to the Paper theme.

## Tests

- Put a Vitest test beside each file; use `src/testing/fakeFoundryApi.ts` as the double of every gateway.
- Write a failing test before changing behaviour.
- Put Playwright journeys in `e2e/<screen>.spec.ts`, against Microcks mocking `e2e/foundry-api.yaml`.
- Import `test` and `expect` of a journey from `e2e/a11ylint.ts`, never from `@playwright/test`: each test ends with the RGAA check of the page it leaves (`@a11ylint/core`), whose findings fail the test and go to `a11ylint-report/audit.md`. Accept a finding only in its `KNOWN` list, with its reason.
- In a new test, find elements by role and accessible name (`getByRole`, `getByLabel`, `getByText`), never by CSS or test id; when no query fits, fix the markup.
- Give each mocked endpoint one example, unless the spec needs a dispatch (say so in the contract).
- The journeys run under the `Content-Security-Policy` Foundry serves the page with (`tests/Resources/reference/web-page/`): a style written in the markup, or anything of another site (a script, an image, a call), is refused there. Go through Foundry rather than widen the policy.
- Regenerate the `/api/messages` example with `node e2e/messages-example.mjs` after a label change.
- Check multipart bodies in the adapter tests: Playwright does not report them.
- Capture each screen light and dark into `e2e-captures/`; never commit a screenshot (`e2e-captures/`, `test-results/`, `playwright-report/` are ignored).
- Before merging a change meant to leave the screens as they are (a refactoring), run `npm run visual`: every capture must be identical to `origin/main` (Paper and Deep ink, 1280 and 1440 px). It writes `.visual/report.md`, the new captures in `.visual/head/` and the changed pixels in `.visual/diff/`; `scripts/visual-diff.mjs` lists the views and `CHROMIUM_PATH` names another Chrome binary.
- Run `e2e/microcks.spec.ts` only with `MICROCKS_V2_UI` set to a Microcks v2 `web-ui/app` folder and the local image `microcks-uber:v2-arazzo`; it skips otherwise.
- Keep `.npmrc`'s `legacy-peer-deps`: npm refuses vitest's peer set without it.
