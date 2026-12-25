# 3 · Complete an existing contract

Greenhouse API has a contract in Microcks, written before the last changes of the service. The traffic shows what the
contract does not say. For each gap the team decides who is right; Foundry then writes the contract update.

```bash
bash samples/docker-compose/walkthroughs/3-complete-a-contract/play.sh
```

| File | What it is |
| --- | --- |
| [`../../contracts/greenhouse-api-1.0.yaml`](../../contracts/greenhouse-api-1.0.yaml) | The contract, behind its service on purpose |
| [`../../greenhouse/`](../../greenhouse/) | The service, started as `greenhouse-api`: its traffic binds to the contract by name |

| Step | Do | See |
| --- | --- | --- |
| 1 | The script starts the stack and restarts Foundry's API | No traffic kept yet |
| 2 | Read the contract | Statuses `seedling`, `growing`, `ready`; a required species; no waterings, no `moisture`, no 404 |
| 3 | The script starts Greenhouse as `greenhouse-api` and replays the navigation | The traffic is bound to Greenhouse API |
| 4 | Sign in as `nadia`. Open **Contract vs traffic** | Signals: `moisture` not declared, the 404 not declared. To decide: `status` outside the enum, `species` outside the type. **Contract coverage**: `POST /plants/{plantId}/waterings` is not in the contract |
| 5 | **Review** `GET /plants/{id}`. In **Who is right?**, pick `200 · species` (the fern has none) in the **Divergence** list: **The implementation looks wrong**, then **Propose the Microcks test**. Then pick `200 · status` (`flowering`): **The contract is outdated**, then **Create PR on git** | The click records the decision and its author. A link leads to the test of `GET /plants/{id}` in Microcks |
| 6 | Read the update that **Create PR on git** opened | The diff: `enum: [seedling, growing, ready, flowering]`, every check passed. The contract was read in Microcks, so **Download fixed contract** |

The contract update writes only what a decision settled: signals change no line. For the waterings path, **Propose the
addition** in **Contract coverage** gives the snippet to add. A decision stays in the decision journal: on a second
run it is already taken.

The tutorial journey **Discover what the contract does not say** shows the same path in the page.
