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
| Web page | http://localhost:8084 |
| Foundry API | http://localhost:8088 (OTLP HTTP 14318, gRPC 14317) |
| Keycloak | http://localhost:8180 (admin/admin) |
| Microcks | http://localhost:8585 |

Sign in as `nadia` (team `payments-team`), `karim` (another team) or `ada` (administrator, `#admin`). The password is
`<name>-password`.

Generate with the command line:

```bash
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml --profile cli run --rm foundry-cli \
  generate --contract /contracts/order-api-1.3.yaml --team-space /team --output-directory /out
```

No forge is simulated, so pull requests cannot be opened. Details for contributors and agents: [AGENTS.md](AGENTS.md).
