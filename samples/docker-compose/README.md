# Foundry on .NET, with Keycloak, Microcks and the web page

One `docker compose` project that runs the .NET Foundry (Native AOT) the way a team would: sign-in by Keycloak,
contracts and an AI simulation in Microcks, the web page in front. It is a sample for a laptop, not a deployment.

```bash
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml up -d --build --wait   # from the repository root
bash samples/docker-compose/smoke.sh                                                            # curl + jq
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml down -v                 # stop and forget
```

The first build compiles Foundry.Api and Foundry.Cli with Native AOT inside the .NET SDK image (about 1.5 minutes on an
8-CPU Apple silicon Mac), then builds the web page with Node 22 (`webui/Dockerfile` of this sample; CI uses Node 26). `TARGETARCH` picks `linux-arm64` or `linux-x64`: the
build runs on the architecture of the host (Native AOT does not cross-compile).

| Service | Image | URL | What it is |
| --- | --- | --- | --- |
| `webui` | nginx + `webui/` build | http://localhost:8084 | The web page; `/api` and `/q` go to `foundry-api`; the OIDC meta tags are written at start; its health check is Foundry's readiness (the chiseled image has no curl) |
| `foundry-api` | `deploy/Dockerfile` (target `api`, chiseled, the production image) | http://localhost:8088, OTLP http://localhost:14318, gRPC `localhost:14317` | Foundry.Api |
| `keycloak` | Keycloak (tag in `compose.yaml`) | http://localhost:8180 (admin/admin) | Realm `foundry`, imported from `keycloak/foundry-realm.json` |
| `microcks` | Microcks uber, JVM (tag in `compose.yaml`) | http://localhost:8585 | No authentication, so Foundry needs no service account |
| `microcks-seed` | the SDK image (it has curl) | | Imports `microcks/openai-ai-engine.yaml` (the OpenAI-compatible simulation) and `contracts/*.yaml`; its health check is the readiness of Microcks, whose image ships no shell |
| `foundry-cli` | `deploy/Dockerfile` (target `cli`), profile `cli` | | `foundry generate`, see below |

Ports are bound to 127.0.0.1 only. Host ports 4317, 4318 and 8080 are often taken, hence 14317, 14318, 8088.

## Demo users (password `<name>-password`)

| User | Group (claim `groups`) | Role |
| --- | --- | --- |
| `nadia` | `payments-team` | member of the team space `payments-team` (AI: `openai`, traffic token in `traffic/tokens.properties`) |
| `karim` | `claims-team` | member of another team space (used for refusals) |
| `ada` | `foundry-admins` | administrator, member of no team space (open `http://localhost:8084/#admin`) |

The web page signs in with the public client `microcks-foundry` (Authorization Code with PKCE). `smoke.sh` uses the
dedicated client `foundry-smoke` (direct grant); never enable it on the page's client. Keycloak runs with
`KC_HOSTNAME=http://localhost:8180` and `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true`: tokens say `iss=http://localhost:8180/...`
while Foundry reads the keys at `http://keycloak:8080`.

## Files

`team-spaces/<team>/.foundry/` is the team folder mounted at `foundry.team-spaces.directory`; `traffic/` holds the team
tokens, an OTLP session and a HAR file; `contracts/` are imported in Microcks (Order API 1.3 is the sample contract);
`uploads/pastry-ai-gap.yaml` is a contract with a price the AI is asked to fill; the decision journal lives on the volume
`foundry-decisions`.

## Smoke test

`smoke.sh` prints a table route, status, verdict: `OK`, `501-EXPECTED` (an adapter not delivered yet answers 501), `KNOWN-GAP` (the three AI rows when the AI engine is not called: no value of kind `ai`, no new Microcks invocation of the LLM simulation, no new call in the AI usage journal; with `EXPECT_AI=1` they are `KO` instead), `PROBE-FAILED` (a metric the script cannot read, counted as a failure), `KO` (exit code 1). The AI generation asks every gap again (`regenerateAi`) and the AI rows compare counts before and after it, so a rerun on a stack whose volumes already hold outputs and calls still tests this run.

## `foundry generate`

```bash
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml --profile cli run --rm foundry-cli \
  generate --contract /contracts/order-api-1.3.yaml --team-space /team --output-directory /out   # on Linux prefix UID=$(id -u) GID=$(id -g); writes samples/docker-compose/out/
```

On the Mac: `dotnet publish src/Foundry.Cli -c Release -r osx-arm64 -o /tmp/foundry-cli`, then
`/tmp/foundry-cli/foundry generate --contract "microcks:Order API:1.3" --microcks-url http://localhost:8585 --team-space samples/docker-compose/team-spaces/payments-team`.

## Web page walk

`ui-walk/walk.mjs` (Playwright, `npm i playwright-core`, an installed Chromium) signs in as `nadia`, visits each screen
and, as `ada`, the Administration. Usage: `node walk.mjs <captures-directory> <contract-file>`; set `CHROMIUM` to an installed browser (Playwright resolves its own otherwise), `FOUNDRY_WEB` for another page address; the exit code is 1 when a screen fails


## Known limits

- The adapters not built yet answer 501 (`src/Foundry.Infrastructure/Pending/`): recording team memory, journaling a
  first launch, correcting an example in review and judging an edited value against the contract.
- `team-spaces/` is mounted read only: the Settings save (a pull request on the team folder) needs a forge anyway.
- No forge (GitHub, Azure DevOps) is simulated: pull requests cannot be opened.
- Plain HTTP and development settings (`start-dev`, demo passwords) everywhere.
