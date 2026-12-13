# 2 · A contract from the traffic

Greenhouse Lab, a plant-care service, runs without any contract. Its OpenTelemetry traces reach Foundry through a
Collector; Foundry names its paths, infers its schemas and proposes the OpenAPI contract its traffic implies. Only the
structure is kept, never a value of the traffic.

```bash
bash samples/docker-compose/walkthroughs/2-contract-from-traffic/play.sh
```

| File | What it is |
| --- | --- |
| [`../../greenhouse/`](../../greenhouse/) | The service (.NET), its bodies written on the server span |
| [`../../greenhouse/traffic.sh`](../../greenhouse/traffic.sh) | The user navigation, the same calls each run |
| [`../../otel-collector/config.yaml`](../../otel-collector/config.yaml) | The Collector, exporting to Foundry with `payments-team`'s token |

| Step | Do | See |
| --- | --- | --- |
| 1 | The script starts the stack (profile `demo`) and restarts Foundry's API | No traffic kept yet |
| 2 | The script starts Greenhouse as `greenhouse-lab` | No contract bears that name |
| 3 | The script replays the navigation | List, read, plant, water, an unknown plant (404), three rounds; the flow `greenhouse-lab` is unmatched |
| 4 | Sign in as `nadia`. **Sources** › **Path patterns**: **Confirm** each pattern, or **Correct** one | `/plants`, `/plants/{id}`, `/plants/{plantId}/waterings`; only confirmed patterns become operations |
| 5 | **Generate** › 1 · What to build: **Contract from traffic**. 1 · Flow without contract: `greenhouse-lab`. **Preview changes** | Four operations, their parameters and schemas, every check passed. **Download OpenAPI** gives the file |
| 6 | **Overview** › **Proposed contracts** | The contract of `greenhouse-lab` waits: **Read**, **Accept** or **Reject** |

The tutorial journey **Build a contract from the traffic** shows the same path in the page.
