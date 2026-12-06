# API Foundry web UI

React 19 + TypeScript front of API Foundry. It ships as the custom element `<microcks-foundry>` and as a standalone shell.

## Layout

Clean architecture, MVVM: View (TSX, no logic) → ViewModel hook → use case → port ← adapter.

```text
src/
  element/   custom element: shadow root, React root, attributes lang/theme/base/host, `session` property
  shell/     standalone page: language and light/dark pickers, OIDC login (Authorization Code + PKCE, by hand)
  app/       App.tsx (composition root), labels loading, element styles
  screens/   overview/, generate/, review/, preview/, context/, navigation/: View, use…ViewModel, Screen each
  usecases/  one module per Svelte lib module (overview, review, preview, labels…; plain TS, no React, no fetch)
  ports/     FoundryApi.ts (what the UI asks of Foundry)
  adapters/  httpFoundryApi.ts, session.ts (bearer token, Microcks' window.keycloak)
  theme/     foundry-theme.css (Paper and Deep Ink tokens, copied from the Svelte front)
```

Every screen of the Svelte front now exists (Overview, Generate, Review, Preview, Workflows, Traffic, Audit, Sources, Context, Settings, Administration), with a navigation between them (standalone: grouped sidebar; inside Microcks: a row of tabs; `#generate` opens Generate). The Generate screen (`screens/generate/`, #253) ports `Generate.svelte`: what each result needs, the protocols, a contract from a file or from Microcks (with the API ownership rule), Gherkin scenarios checked one by one, techniques, the pipeline command, « Regenerate AI » (`#regenerate-ai`) and the contract consolidated from traffic; a proposal it creates opens on the Review. The Overview exists with its coverage zones: zone 6 (contract vs traffic, `GET /api/traffic/coverage`) and
zone 7 (coverage by operation and technique of the proposal named by `?proposal=<id>`, `GET /api/proposals/{id}/coverage`).

The Review screen (`screens/review/`, #264) ports `Review.svelte`: the proposal's examples with technique, origins, trace and confidence, the filters by technique, accept, reject (with a reason) and correct (each keystroke checked against the contract, `POST …/items/validation`), « Regenerate AI » (`#review-regenerate-ai`, only for the proposal Generate created while nothing is decided), the automatic acceptance and merge lines, the withdrawal of an automatic acceptance and Approve / Download. A review link `?proposal=<id>#<operation item>` opens it; the Review entry of the navigation is disabled without a proposal and counts what waits for a decision. Zone 6 opens the Preview (« Open preview » `#preview-open`, « Open PR » `#pull-request-open`, enabled once an example is accepted and `GET /api/team-folder` names a repository).

The Preview screen (`screens/preview/`, #268) ports `Preview.svelte`: the files that would leave with their diff, why each change was made, the pull request title and description (saved with `PUT …/pull-request-description`), the checks, Approve / Download, and « Open PR on <forge> » (`POST …/pull-request`) onto the repository and base branch picked; a late answer of another proposal is dropped and an edit not saved is saved before opening.

The Audit screen (`screens/audit/`, #274, `#audit` standalone, under « Check ») ports `Audit.svelte`: the audited contracts with their tallies, source and common-API note, the findings of the selected one with its SARIF download (`a[data-download]`), « Run audit » and the correction preview. The preview is the reusable `AuditCorrection` component (`screens/correction/`, with its field-level differences): the pull request it opens disables Back and the inputs while it runs and always shows its answer; Traffic will reuse it. The count beside the navigation entry is read once at mount.

The Traffic screen (`screens/divergences/`, #275, `#divergences` standalone, under « Check », with its divergences counted beside the entry) ports `Divergences.svelte`: the field-level divergences with their filters, finding, impact, level and follow-up, the detail of an operation (differences, declared contract, observed traffic and traces), « Who is right? » (`FollowUp`: the decision is journaled, then the update of the contract opens in the reusable `AuditCorrection` preview, or the Microcks test is proposed, or the rule is ignored; the inputs and Back are disabled while a decision is sent), the coverage of each contract by its traffic with « Propose the addition » (`ContractCoverage`), the secondary sources and the unmatched traffic with « Add mapping ». Each zone is read alone and a failure leaves the others shown.

The Sources screen (`screens/sources/`, #272, `#sources` standalone, under « Configure ») ports `Sources.svelte` with its `SourceContracts` and `PathPatterns` zones (each its own ViewModel): contracts with primary and secondary source, path patterns confirmed or corrected (focus follows the correction), the traffic listener, a HAR import posted as it is, the candidates by ownership (« Open candidates » opens a proposal on the Review), the Collector configuration and the repositories; an import answered after another file was chosen shows no report.

The Context screen (`screens/context/`, #271) ports `Context.svelte` (`#context` opens it standalone, under « Configure »): the algorithms and audit rules of the team (read only), its dictionaries edited as the pull request they would open (flags of the no-secret check), its memory and the values seen in its traffic (promote by pull request, discard for good), skills and agents with the refused files, the AI engines and the confidence threshold; an edit is previewed (`POST /api/team-folder/…/preview`) then opened onto the repository and base branch picked, and a preview is dropped when the text or slider it came from moves. Its Administration link opens the Administration screen.

The Settings screen (`screens/settings/`, #273, `#settings` standalone, under « Configure ») ports `Settings.svelte`: how the space follows its divergences up (mode, overrides, update, rules; read only), its outputs, the pull request language and the retention (« Save » previews only what changed as the pull request on `.foundry/config.yaml`, `POST /api/team-folder/settings/preview`, then opens it onto the repository and base branch picked), and the Microcks of the instance, asked on its own (`GET /api/microcks/connection`) so that an unreachable one is a status, never a refusal; a preview is dropped when the language or the retention moves.

The Workflows screen (`screens/workflows/`, #276, `#workflows` standalone, under « Build ») ports `Workflows.svelte`: Arazzo workflows built from Gherkin scenarios and the contract, from the correlated traffic (header and `trace_id` fallback) or completed from an existing Arazzo document (`POST /api/workflows/{scenarios,traffic,arazzo-examples}`), their steps and flags, the preview with its checks, the links deduced from traffic proposed to the contract, and downloads as previewed (`…/file`, `…/contract`, POSTs of the same uploads, saved with `saveText`); the uploads of a preview are kept with it, so a download never sends files picked since, only one question runs at a time (ways, files and correlation are disabled meanwhile), and the new examples of an Arazzo open on the Review.

The Administration screen (`screens/admin/`, #277, `#admin` opens it alone without the navigation, otherwise under « Administration » standalone and from the Context's Administration link) ports `Admin.svelte`, read only and for administrators: the AI providers the instance enables with their model, endpoint, spaces and where their secret comes from (never the secret), the data rules, the calls of the last thirty days per provider and the latest calls (`GET /api/admin/ai-providers`, `GET /api/admin/ai-usage`, each read alone so that one refusal leaves the other zones shown); an answer is dropped when the API changed or the screen was left.

## Commands

Node 26 (as in CI). `.npmrc` sets `legacy-peer-deps` (npm 11 fails on vitest 5's peer set otherwise).

| Goal | Command |
| --- | --- |
| Install | `npm install` |
| Dev server (proxies `/api` to `FOUNDRY_API`, default `http://localhost:8080`) | `npm run dev` |
| Type check | `npm run typecheck` |
| Tests | `npm test` |
| Build | `npm run build` → `dist/` (shell) and `dist/component/microcks-foundry.js` (element) |
| Visual diff against `origin/main` (Docker required) | `npm run visual` (options: `-- --base <ref> --only overview,review`; exit 1 when a capture differs, 2 when the run fails) |

## How it mounts

- Standalone: `index.html` loads `src/shell/main.ts`, which defines the element, owns the pickers (`foundry.language`,
  `foundry.theme` in localStorage) and sets `lang`, `theme` and `session` on it. For single sign-on, add
  `<meta name="foundry-oidc-authority" content="...">` (and optionally `foundry-oidc-client-id`, default
  `microcks-foundry`); without it, Foundry's cookie session applies.
- Inside Microcks: load `dist/component/microcks-foundry.js` and add `<microcks-foundry host="microcks">`. It follows
  the page's `<html lang>`, takes the token from `window.keycloak`, or from a `session` function property.
- Brand tokens (`--foundry-*`, DESIGN.md) come from the page (`src/shell/brand.css`); the element falls back to Paper.

## End-to-end tests (Playwright)

`npm run build && npm run e2e` (Docker required, Chromium from `~/Library/Caches/ms-playwright`; otherwise
`npx playwright install chromium`).

- `e2e/foundry-api.yaml` is the OpenAPI 3.1 contract of the Foundry endpoints the Overview and Generate read, with fictitious
  examples. Its `/api/messages` example is generated from `src/Foundry.Infrastructure/Resources/i18n/messages.properties` (English):
  `node e2e/messages-example.mjs`.
- `e2e/global-setup.ts` starts one Microcks uber container (`quay.io/microcks/microcks-uber:1.16.0-native`) that
  imports the contract, then `vite preview` of `dist/` with `/api` proxied to the mock (`FOUNDRY_API_MOCK`, read by
  `vite.config.ts`). Containers are stopped when the run ends.
- `e2e/overview.spec.ts`: the standalone page, language and theme switches, and the captures
  `e2e-captures/standalone-light.png` and `standalone-dark.png` (1440 px wide, device scale factor 2).
- `e2e/login.spec.ts`: Authorization Code with PKCE (S256) against Keycloak (image `quay.io/keycloak/keycloak:26.2.5`, or the one named by `KEYCLOAK_IMAGE`,
  `start-dev`, in-memory database, tmpfs `/tmp`, realm `e2e/keycloak-realm.json` with the public client
  `microcks-foundry`). It serves a copy of `dist/` whose `index.html` carries `<meta name="foundry-oidc-authority">`
  with a second `vite preview` on port 4174, signs in, and checks that `/api/*` calls carry the bearer token and that
  `code` and `state` leave the address; a refused sign-in (`?error=access_denied`) sets `data-login-error` and does not
  redirect again. Rewriting the page with `page.route` does not work: Chromium refuses a fulfilled page's calls to
  Keycloak on localhost (local network access).
- `e2e/generate.spec.ts`: the Generate screen (navigation, ownership filter, « Regenerate AI », uploads, scenarios, contract from traffic) and the captures `e2e-captures/generate-light.png` and `generate-dark.png`. The mock dispatches `GET /api/microcks/apis/{name}/{version}` per API (URI_PARTS); every other endpoint has one example, served whatever the request.
- `e2e/review.spec.ts`: the Review screen (navigation count, filters, accept, reject, correct with its check, « Regenerate AI ») and the captures `e2e-captures/review-light.png` and `review-dark.png`. Each decision endpoint has one example, the proposal it leaves (accept: the first example accepted; reject: the second; correct: the first corrected); the JSON bodies sent are checked in the browser.
- `e2e/preview.spec.ts`: the Preview screen (from Review zone 6, files and diff, checks, description saved, pull request opened with its PUT then POST, blocked without an accepted example, approval, back) and the captures `e2e-captures/preview-light.png` and `preview-dark.png`. The mock dispatches `GET /api/proposals/{id}` (prop-0042 nothing accepted, prop-0043 one accepted); the preview and description answer both ids from two identical examples.
- `e2e/context.spec.ts`: the Context screen (zones read, dictionary preview and opening with its flag, threshold, promotion and discard of learned and observed values) and the captures `e2e-captures/context-light.png` and `context-dark.png`. Every endpoint has one example; the dictionary path parameter is dispatched on `currencies.yaml`, the discards answer the list one value shorter.
- `e2e/audit.spec.ts`: the Audit screen (navigation count, contracts table, findings, SARIF download, run, correction preview, differences, pull request, Back) and the captures `e2e-captures/audit-light.png` and `audit-dark.png`. Every endpoint has one example; the findings and the correction are always the Payments ones.
- `e2e/sources.spec.ts`: the Sources screen (contracts, listener, Collector, repositories, candidates filter and opening, HAR import, path patterns confirmed and corrected with their focus) and the captures `e2e-captures/sources-light.png` and `sources-dark.png`. Every endpoint has one example; `POST /api/traffic/candidates` answers prop-0042 so that the Review opens.
- `e2e/settings.spec.ts`: the Settings screen (navigation, divergence handling, outputs, language, retention, Microcks, nothing changed, preview and opening of the changed settings with their JSON bodies, only the changed setting sent, preview dropped when an input moves) and the captures `e2e-captures/settings-light.png` and `settings-dark.png`. Every endpoint has one example. Generate keeps its own `#microcks-status` in the page, so the spec scopes the Microcks ids under `#settings`.
- `e2e/microcks.spec.ts`: `<microcks-foundry host="microcks">` inside the Microcks v2 web UI (a SvelteKit app), captured
  to `e2e-captures/microcks-integrated.png` (light) and `microcks-integrated-dark.png`. It skips unless
  `MICROCKS_V2_UI` is set to the folder of that app (`web-ui/app` of a Microcks checkout, only read and run) and the
  local image `microcks-uber:v2-arazzo` (its backend, no UI) exists. The spec starts the image (tmpfs `/tmp`), runs
  the app's `vite dev` on a free port with `MICROCKS_API_URL` pointing at it, adds a « Foundry » entry to its
  `nav.sidenav`, and mounts the element in `main#main`. The v2 UI wears `<html data-theme="light|dark">` (saved in
  localStorage `microcks-theme`) and `<html lang>`; the element follows both. Example:
  `MICROCKS_V2_UI=~/src/microcks/web-ui/app npm run e2e`.
- `e2e-captures/`, `test-results/` and `playwright-report/` are gitignored: never commit screenshots.
- `e2e/traffic.spec.ts`: the Traffic screen (navigation count, filters, detail, the three choices of « Who is right? » with the bodies and addresses sent, the coverage, the mapping) and the captures `e2e-captures/traffic-light.png` and `traffic-dark.png`. One example per endpoint: the decision, the test proposal and the contract update answer whichever divergence is asked.
- `e2e/workflows.spec.ts`: the Workflows screen (navigation, build from Gherkin, steps and flags, preview, downloads, links proposed to the contract, refusal of a changed document, journeys from traffic, completion of an Arazzo and its review, inputs disabled while it runs) and the captures `e2e-captures/workflows-light.png` and `workflows-dark.png`. Every endpoint has one example; multipart bodies are not reported by Playwright, so forms are checked in the adapter tests.
- `e2e/admin.spec.ts`: the Administration screen (navigation entry, the Context link and its link back, `#admin` alone without navigation, providers, data rules, usage with the unreadable journal, latest calls, no key shown) and the captures `e2e-captures/admin-light.png` and `admin-dark.png`. Every endpoint has one example: the instance enables OpenAI only, so Copilot CLI is « Not configured ».

## Visual diff

`npm run visual` builds the standalone page of `origin/main` (or `--base <ref>`) and of the working tree, serves both behind
the mock of the e2e run, and compares every screen pixel by pixel in Paper and Deep ink, 1280 and 1440 pixels wide
(`VIEWS` in `scripts/visual-diff.mjs` lists the screens and the clicks that open a state). A refactoring of the
components must report every capture identical. It writes `.visual/report.md`, the working tree's captures in
`.visual/head/` (for the pull request) and `.visual/diff/` (changed pixels in red). Where Playwright's own Chromium is
missing, `CHROMIUM_PATH` names another Chrome binary.
