# Docker Compose sample: rules for agents

## Stack

- Build Foundry with Native AOT inside the .NET SDK image, on the host's architecture (`TARGETARCH`); Native AOT does not cross-compile.
- Use the production image of `deploy/Dockerfile` (targets `api` and `cli`); pin every image tag in `compose.yaml` only.
- Bind ports to 127.0.0.1; use 8088, 14317 and 14318 because 8080, 4317 and 4318 are often taken.
- Health-check `webui` on Foundry's readiness: the chiseled image has no curl.
- Seed Microcks from `microcks-seed` (the SDK image has curl): `microcks/openai-ai-engine.yaml` and `contracts/*.yaml`.
- Run Microcks without authentication, so Foundry needs no service account.
- Write the page's OIDC meta tags when `webui` starts.

## Sign-in

- Sign the page in with the public client `microcks-foundry` (Authorization Code with PKCE).
- Use the client `foundry-smoke` (direct grant) only in `smoke.sh`; never enable direct grant on the page's client.
- Keep `KC_HOSTNAME=http://localhost:8180` and `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true`: tokens say `localhost:8180`, Foundry reads keys at `http://keycloak:8080`.
- Map teams from the `groups` claim: `nadia` → `payments-team`, `karim` → `claims-team`, `ada` → `foundry-admins`.

## Files

- Mount `team-spaces/<team>/.foundry/` read only at `foundry.team-spaces.directory`.
- Keep team traffic tokens, an OTLP session and a HAR file in `traffic/`.
- Keep `uploads/pastry-ai-gap.yaml` as the contract whose price the AI fills.
- Keep the decision journal on the volume `foundry-decisions`.

## Smoke test

- Print one row per route with a verdict: `OK`, `501-EXPECTED` (adapter not built, `src/Foundry.Infrastructure/Pending/`), `KNOWN-GAP`, `PROBE-FAILED` or `KO`.
- Mark the three AI rows `KNOWN-GAP` when the AI engine is not called; `EXPECT_AI=1` turns them into `KO`.
- Ask every gap again (`regenerateAi`) and compare AI counts before and after, so a rerun on old volumes still tests this run.
- Exit 1 on any `KO` or `PROBE-FAILED`.

## Web page walk

- Run `ui-walk/walk.mjs <captures-directory> <contract-file>` (Playwright, installed Chromium via `CHROMIUM`, `FOUNDRY_WEB` for another address); it exits 1 when a screen fails.
