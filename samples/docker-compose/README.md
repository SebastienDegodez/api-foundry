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
| Microcks | http://localhost:8585 (mocks of the gRPC services: `localhost:19090`) |

Sign in as `nadia` (team `payments-team`), `karim` (another team) or `ada` (administrator, `#admin`). The password is
`<name>-password`. Foundry signs you in itself and keeps only a session cookie in the browser; the page never sees a
token. Its keys are made at the first `up`, in the volume `browser-session`.

The contracts come from no repository, so the sample assigns each API to a team space, as `ada` does in `#admin`: an API
without owner shows its name, protocol, version and import date alone, and nobody changes it. `OpenAI-compatible API` is
left so, to show that card: assign it as `ada` to see the rest.

Generate with the command line:

```bash
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml --profile cli run --rm --user "$(id -u):$(id -g)" foundry-cli \
  generate --contract /contracts/order-api-1.3.yaml --team-space /team --output-directory /out   # in samples/docker-compose/out
```

## Discover it, or give a demo

Three journeys, in English and [in French](walkthroughs/README.fr.md): discover your APIs with OpenTelemetry up to an Arazzo
workflow and to the examples of a GraphQL API, build API examples without then with AI, document your APIs. [walkthroughs/](walkthroughs/README.md) lists them.

```bash
bash samples/docker-compose/demo.sh reset   # everything as new, before each demo
bash samples/docker-compose/demo.sh 1       # journey 1, 2 or 3, step by step; add fr for French
```

## API Foundry MCP (profile `mcp`)

The MCP server of the portal, built on reShapr's gateway and control plane ([ADR-001](../../docs/adr/adr-001-api-foundry-mcp-on-reshapr.md)),
with its own PostgreSQL and a job that applies its configuration (`deploy/mcp/configuration`). Agents connect at
`http://localhost:7777/mcp/api-foundry/catalogue` and find seventeen tools: `search_apis`, the search of the catalogue of the
portal, `get_operation`, one operation in one call (fields, reviewed examples, mock, dated traffic; for an Events API, the channel and its messages), `get_changes`,
what changed in an API since a version with its published migration guides, `get_guide`, the guides
its team wrote for it, `get_agent_card`, the card of the agent that serves an API,
`get_contract_text`, the text of a contract part by part, without its comments, and `get_contract_score`, the points of a
contract and, for its owner team, what to correct, all seven with the rights of the person who
connected them, `score_contract`, the points of a contract the agent has just corrected, before any import, and `get_team_context`, the context of the team space they connected the agent for.
`propose_contract_change` sends a change of a contract, with its reason, to the team that owns the API: nothing changes until a person of that team decides.
Seven others administer what the person gave the agent on purpose, one API or the roles of its space, and refuse everyone else:
`get_api_visibility`, `change_api_visibility`, `get_api_calendar`, `announce_service_end`, `get_space_roles`, `give_space_role` and `withdraw_space_role`.
At its first call, the agent gives a link: the page « Connecter un agent », where you choose one team space and tick what it may do.

```bash
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml --profile mcp up -d --build --wait
bash samples/docker-compose/mcp/check.sh   # the agent and the person, with curl
```

`check.sh` plays an agent of karim: refused without a token and with a token for the Foundry API, then connected; its
first `search_apis` asks karim to connect to the Foundry API in a browser page, which it fills as karim on Keycloak;
the search then answers with karim's rights. Until Foundry issues agent tokens (#694), Keycloak's client
`foundry-mcp-check` stands in for it, its tokens for the public address with the scope `api_foundry.catalogue`
(given by `mcp-keycloak-scope`). `check.sh` needs the Foundry API (`foundry-api`) up to answer the search.

No forge is simulated, so pull requests cannot be opened. Details for contributors and agents: [AGENTS.md](AGENTS.md).
