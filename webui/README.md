# API Foundry web UI

The React front of API Foundry. It ships as the custom element `<microcks-foundry>` and as a standalone page.

## Run it

Use the Node version CI uses (`node-version` in `.github/workflows/ci.yml`).

| Goal | Command |
| --- | --- |
| Install | `npm install` |
| Dev server (`/api` and `/bff` go to `FOUNDRY_API`, default `http://localhost:8080`) | `npm run dev` |
| Type check, lint (the clean-architecture guard of `eslint/`), tests | `npm run typecheck`, `npm run lint`, `npm test` |
| Build | `npm run build` → `dist/` (page) and `dist/component/microcks-foundry.js` (element) |
| End-to-end tests (Docker needed) | `npm run build && npm run e2e` |
| Pixel diff of every screen against `origin/main` (Docker needed) | `npm run visual` |

## Use it

- Standalone: served by Foundry, which signs people in on the server and gives the browser a cookie, never a token
  ([settings](../docs/architecture/deployment.md)). The tags `foundry-oidc-authority` and `foundry-oidc-client-id` are no
  longer read: set `FOUNDRY_BFF_CLIENT_ID` and its key in their place.
- Inside Microcks: load `dist/component/microcks-foundry.js` and add `<microcks-foundry host="microcks">`. It follows
  the page's language and theme and takes the Microcks sign-in.

Rules for contributors and agents: [AGENTS.md](AGENTS.md).
