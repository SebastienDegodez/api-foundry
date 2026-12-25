# Walkthroughs: API Foundry step by step

Four cases, each played on the Docker Compose sample: a guide (`README.md`) and a script (`play.sh`) that runs a
step, shows what to do in the page and what you should see, checks it through the API, then waits for Enter.

| Case | What you start from | What Foundry gives |
| --- | --- | --- |
| [1 · Examples from a feature](1-examples-from-a-feature/README.md) | A contract and the team's Gherkin scenarios | The API examples of the scenarios, for Microcks |
| [2 · A contract from the traffic](2-contract-from-traffic/README.md) | A service without contract, its OpenTelemetry traces | The OpenAPI contract its traffic implies |
| [3 · Complete an existing contract](3-complete-a-contract/README.md) | A contract behind its service, the service's traces | The gaps, a decision per gap, the contract update |
| [4 · Discover the Arazzo workflows](4-insurance-arazzo/README.md) | An insurance service, its advisors' correlated sessions | Arazzo 1.1 workflows of the journeys |

```bash
bash samples/docker-compose/walkthroughs/1-examples-from-a-feature/play.sh   # from the repository root
```

- Needs Docker, `curl` and `jq`. A script starts the stack when it is not up (first build: a few minutes).
- `q` at a pause stops the script; run it again to start over. `OPEN=0` keeps the browser closed.
- `AUTO=1` plays every step without pausing and takes the page's decisions through the API: it is how the scripts are
  checked.
- Each traffic case (2, 3, 4) restarts Foundry's API first: the traffic lives in memory, so a case starts on a clean
  slate. Decisions stay on the volume `foundry-decisions`.
- Greenhouse publishes on port 8090 and the underwriting service on 8091, or the next free port (`GREENHOUSE_PORT`,
  `UNDERWRITING_PORT` to choose them).
- The scripts sign in with the client `foundry-smoke` (direct grant) to check what the page shows; you sign in to the
  page as `nadia`, `karim` or `ada`, password `<name>-password`.
- No forge is simulated: where the page would open a pull request, you download the file instead.
- `docker compose -p foundry-sample -f samples/docker-compose/compose.yaml --profile demo --profile insurance down -v`
  stops everything and forgets it.
