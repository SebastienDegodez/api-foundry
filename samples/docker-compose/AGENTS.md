# Docker Compose sample: rules for agents

## Stack

- Build Foundry with Native AOT inside the .NET SDK image, on the host's architecture (`TARGETARCH`); Native AOT does not cross-compile.
- Use the production image of `deploy/Dockerfile` (targets `api` and `cli`); pin every image tag in `compose.yaml` only.
- Bind ports to 127.0.0.1; use 8088, 14317, 14318 and 19090 (gRPC mocks) because 8080, 4317, 4318 and 9090 are often taken.
- Health-check `foundry-ready` (a curl container) on Foundry's readiness: the chiseled image has no curl.
- Import into Microcks with its CLI, from `microcks-import` (`import --watch`, so a changed contract is imported again): `microcks/openai-ai-engine.yaml`, `contracts/*.yaml`, `contracts/*.graphql` and `contracts/*.proto`, then `microcks/*.examples.yaml` as secondary files.
- Name a GraphQL schema on its first line (`# microcksId: Claims graph : 1.0.0`), and write its examples in `microcks/<schema>.examples.yaml`: it can hold none.
- Write a `.proto` file as proto3, on several lines, with a package that ends with the version (`acme.claims.v1`), and its examples in a file beside the ones of GraphQL.
- Run Microcks without authentication, so Foundry needs no service account.
- Serve the web page from Foundry itself (`FOUNDRY_WEBUI_DIRECTORY=/app/webui`, port 8084): no web server beside it.

## Sign-in

- Sign the page in through Foundry with the confidential client `foundry-bff` (`private_key_jwt`, PKCE); its redirect is
  `http://localhost:8084/bff/callback`. `browser-session/keys.sh` makes the client key and the cookie key once in the volume
  `browser-session`; `browser-session/client.sh` gives the public half to Keycloak at each up.
- Keep `microcks-foundry` as the audience of bearer tokens (scripts, CLI, MCP).
- Use the client `foundry-smoke` (direct grant) only in `smoke.sh` and the checks of `walkthroughs/`; never enable
  direct grant on the page's client.
- Keep `KC_HOSTNAME=http://localhost:8180` and `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true`: tokens say `localhost:8180`, Foundry reads keys at `http://keycloak:8080`.
- Map teams from the `groups` claim: `nadia` → `payments-team`, `karim` → `claims-team`, `ada` → `foundry-admins`.

## Files

- Mount `team-spaces/<team>/.foundry/` read only at `foundry.team-spaces.directory`.
- Keep team traffic tokens, an OTLP session and a HAR file in `traffic/`.
- Keep `uploads/pastry-ai-gap.yaml` as the contract whose price the AI fills, under a title Microcks does not hold: Karim and Nadia, of two teams, both bring it.
- Keep the decision journal on the volume `foundry-decisions`.

## Smoke test

- Print one row per route with a verdict: `OK`, `501-EXPECTED` (adapter not built, `src/Foundry.Infrastructure/Pending/`), `KNOWN-GAP`, `PROBE-FAILED` or `KO`.
- Mark the three AI rows `KNOWN-GAP` when the AI engine is not called; `EXPECT_AI=1` turns them into `KO`.
- Ask every gap again (`regenerateAi`) and compare AI counts before and after, so a rerun on old volumes still tests this run.
- Exit 1 on any `KO` or `PROBE-FAILED`.

## Web page walk

- Run `ui-walk/walk.mjs <captures-directory> <contract-file>` (Playwright, installed Chromium via `CHROMIUM`, `FOUNDRY_WEB` for another address); it exits 1 when a screen fails.

## OpenTelemetry demo (profile `demo`)

- Keep `greenhouse/` out of Foundry's build: no project in `Foundry.slnx`, no tests; its own `Directory.Build.props` and
  `Directory.Packages.props` stop the repository's from applying. Only its Dockerfile builds it.
- Write the bodies and content types on the server span after OpenTelemetry's names (`http.request.body.content`,
  `http.response.body.content`, `http.request.header.content-type`): ASP.NET Core's instrumentation records neither.
- Name the service with `OTEL_SERVICE_NAME`: `greenhouse-api` binds the flow to the contract `Greenhouse API` by name; any other
  name leaves the flow unmatched.
- Keep `contracts/greenhouse-api-1.0.yaml` behind the service: no waterings, no `moisture`, no `flowering`, no 404, a
  required species. These gaps are the demo.
- Keep in mind that `microcks-import` and the kind sample import every `.yaml`, `.graphql` and `.proto` file of `contracts/`: Greenhouse API is in
  Microcks without the profile too. `smoke.sh` picks its contracts by name, so it does not depend on their number.
- Keep its `servers` host different from the service's host (`greenhouse`), so that the host binds no flow.
- Export from the Collector with `otlp_http` to `foundry-api:4318`, the `payments-team` token in `x-foundry-token`.
- Keep `greenhouse/traffic.sh` deterministic: the same calls in the same order on each run.
- Keep `traffic/claims-graph-session.otlp.json` on the schema of `contracts/claims-graph-1.0.0.graphql`, with a normal case, a `null`, an error and a call without the body of its request:
  `graphql-sample.feature`, `smoke.sh` and walkthrough 1.4 count its candidates. `graphql-traffic` sends it straight to Foundry with the `claims-team` token: the Collector exports for `payments-team` alone.

## Insurance demo (profile `insurance`)

- Keep `underwriting/` out of Foundry's build, as `greenhouse/`: its own `Directory.Build.props` and
  `Directory.Packages.props`, only its Dockerfile builds it.
- Keep it a simplified implementation of `contracts/underwriting-cases-1.0.0.yaml`: cases in memory, the companies of
  `Cases.cs`, no AI. A read advances a case, so polling reaches the next stage without timers.
- Name the service `underwriting-cases` (binds to the contract `Underwriting cases`); export OTLP straight to
  `foundry-api:4318` with the `claims-team` token of `traffic/tokens.properties`.
- Tag `x-correlation-id` on the request only: the contract declares no such response header, and echoing it would be a
  divergence.
- Keep `underwriting/advisor.sh` deterministic, and the contract's named examples telling one coherent case (UW-1002):
  the workflow steps take them.

## API Foundry MCP (profile `mcp`)

- Build the gateway from `deploy/mcp/Dockerfile`; run reShapr's control plane image as is, pinned by digest, never
  published on a port, and never reShapr's web interface.
- Reach the gateway only through `mcp` (nginx, port 7777): it routes `/mcp/api-foundry/` (rewritten to the gateway's
  `/mcp/api_foundry/`, and back in the challenge and the resource metadata), `/.well-known/oauth-protected-resource/`
  and `/elicitation/`, and drops the `X-Reshapr-*` headers. Keep `RESHAPR_GATEWAY_FQDNS` equal to its public address.
  It asks Foundry which agent calls (`auth_request`) and writes `X-Foundry-Agent` over what the agent sent: never forward the agent's own.
  The tests of `tests/Foundry.IntegrationTest/Mcp/` run this `mcp/nginx.conf`, the address of Foundry apart.
- Change the configuration in `deploy/mcp/configuration/` (`api-foundry-mcp.json`, one file per tool, such as `search-apis.json`);
  `mcp-configure` applies it through the control plane's API at each start (`configure.py`, idempotent, standard
  library only), each `{{NAME}}` of it from the variable `MCP_NAME` of the job.
- Keep the elicitation's client secret in the gateway's environment (`${env:...}` in the plan), never in the plan.
- Use the client `foundry-mcp-check` (direct grant) only in `mcp/check.sh`; `mcp-keycloak-scope` gives it the scope
  `api_foundry.catalogue` (a realm import that declares client scopes would drop Keycloak's built-in ones).

## Walkthroughs

- Keep three journeys, in this order: OpenTelemetry up to Arazzo and the examples of a GraphQL API, API examples without then with AI, documentation of the
  APIs. One folder per journey, one folder per small piece in it: `README.md`, `README.fr.md` and a `play.sh` sourcing
  `lib.sh`.
- Write a step once, in the guides, as a section `## N. Title`: each `step` of `play.sh` prints the next section in the
  language of the person. Keep both guides on the same steps and the same buttons.
- Put in bold only a name shown by the page, whole and on one line, as it reads in the language of the guide.
  `python3 samples/docker-compose/check-guides.py` compares them with the texts of the page.
- Check each step through the API with `ok`/`ko`; `AUTO=1` takes the page's decisions through the API and must pass on
  a stack that already ran the piece (decisions persist on `foundry-decisions`).
- Restart `foundry-api` before a traffic piece (`fresh_traffic`): its traffic lives in memory.
- Keep `GREENHOUSE_SERVICE_NAME` exported in a piece that starts Greenhouse, and start it with `--no-deps`, or a compose
  call starts it again under its default name.
- Run `demo.sh 1`, `2` and `3` in order with `AUTO=1` on one stack after changing a script, a contract or a service: the
  workflow `Samples` does it on a pull request that changes the sample, or by hand; never on a schedule.
- Keep `delivered-examples/underwriting-cases.jsonl` on the named examples of `contracts/underwriting-cases-1.0.0.yaml`:
  it stands in for a merged pull request, and `seed.sh` writes it only when `claims-team` has no journal.
- Give each contract added to `contracts/` a team space in `delivered-examples/api-assignments.jsonl` (`samples/kind`
  assigns the same ones through the API): an API without owner shows no detail and nobody changes it. `OpenAI-compatible
  API` has none on purpose, to show that card.
- Run `foundry client generate` from `foundry-client` (profile `client`): the
  command line refuses to send a token over http to anything but localhost, hence the network of `foundry-api`.
