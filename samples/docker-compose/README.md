# Try API Foundry with Docker Compose

Runs API Foundry with Keycloak (sign-in), Microcks (contracts and an AI simulation) and the web page, on a laptop.
It is a sample, not a deployment.

```bash
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml up -d --build --wait   # from the repository root
bash samples/docker-compose/smoke.sh                                                            # checks every route
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml down -v                 # stop and forget
```

| What | Where |
| --- | --- |
| Web page, served by Foundry | http://localhost:8084 |
| Foundry API | http://localhost:8088 (OTLP HTTP 14318, gRPC 14317) |
| Keycloak | http://localhost:8180 (admin/admin) |
| Microcks | http://localhost:8585 |

Sign in as `nadia` (team `payments-team`), `karim` (another team) or `ada` (administrator, `#admin`). The password is
`<name>-password`. Foundry signs you in itself and keeps only a session cookie in the browser; the page never sees a
token. Its keys are made at the first `up`, in the volume `browser-session`.

Generate with the command line:

```bash
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml --profile cli run --rm --user "$(id -u):$(id -g)" foundry-cli \
  generate --contract /contracts/order-api-1.3.yaml --team-space /team --output-directory /out   # in samples/docker-compose/out
```

## Demo: discover what the contract does not say

Greenhouse, a small plant-care API, sends its HTTP traces to an OpenTelemetry Collector, which exports them to Foundry.
Its contract `contracts/greenhouse-api-1.0.yaml` is out of date on purpose.

```bash
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml --profile demo up -d --build
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml --profile demo run --rm demo-traffic   # plays the session again
```

Sign in as `nadia`, then open **Contract vs traffic**: a new operation (waterings), a new field (`moisture`), a status
outside the enum (`flowering`), a missing species and an undocumented 404. **Review** asks who is right.

Without a contract: start Greenhouse under another name, `GREENHOUSE_SERVICE_NAME=greenhouse-lab`, before the `up` above.
Its flow is listed as unmatched: confirm its path patterns in **Sources**, then **Generate › Contract from traffic**
builds the contract from what was observed.

Greenhouse publishes on port 8090; `GREENHOUSE_PORT=<port>` before the `up` when it is taken.

## API Foundry MCP (profile `mcp`)

The MCP server of the portal, built on reShapr's gateway and control plane ([ADR-001](../../docs/adr/adr-001-api-foundry-mcp-on-reshapr.md)),
with its own PostgreSQL and a job that applies its configuration (`deploy/mcp/configuration`). Agents connect at
`http://localhost:7777/mcp/api-foundry/catalogue` and find two tools: `search_apis`, the search of the catalogue of the
portal, with the rights of the person who connected them, and `get_team_context`, the context of the team space they
connected the agent for.

```bash
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml --profile mcp up -d --build --wait
bash samples/docker-compose/mcp/check.sh   # the agent and the person, with curl
```

`check.sh` plays an agent of karim: refused without a token and with a token for the Foundry API, then connected; its
first `search_apis` asks karim to connect to the Foundry API in a browser page, which it fills as karim on Keycloak;
the search then answers with karim's rights. Until Foundry issues agent tokens (#694), Keycloak's client
`foundry-mcp-check` stands in for it, its tokens for the public address with the scope `api_foundry.catalogue`
(given by `mcp-keycloak-scope`). `check.sh` needs the Foundry API (`foundry-api`) up to answer the search.

## Step by step

[walkthroughs/](walkthroughs/README.md) plays four cases, each with a guide and a script that pauses between steps:
examples from a Gherkin feature, a contract from traffic, an existing contract completed, and Arazzo workflows
discovered in the traffic of an insurance service (profile `insurance`, the underwriting service and its advisors).

```bash
bash samples/docker-compose/walkthroughs/1-examples-from-a-feature/play.sh
```

No forge is simulated, so pull requests cannot be opened. Details for contributors and agents: [AGENTS.md](AGENTS.md).
