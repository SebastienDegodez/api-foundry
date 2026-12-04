# Contract coverage by traffic

A contract and its traffic cover each other in two directions (E2.18): an operation the contract documents that nobody called while the traffic was kept, and an operation or a query parameter the callers use that the contract does not document. Foundry lists both for each contract a team owns or shares, from the traffic of its flows, so that its owner sees what her contract does not say and what the traffic has not exercised yet. An operation nobody called is shown « not observed », never as a divergence nor as an alert (E2.10): nobody can tell from silence that it is gone. No score, no percentage (principle 7).

Contexts: [Test design](../design.md) (the coverage of each contract), [Traffic observation](../traffic.md) (the exchanges, unchanged; the window they cover). Tactical design: [design.md](../../../architecture/design.md) § Contract coverage by traffic, [traffic.md](../../../architecture/traffic.md) § Use cases. PRD: E2.18, E2.10, E2.4, E2.8, E2.12, E2.13, §11 Isolation and Données, principle 7, §19 (Contract vs traffic, zone 3; Overview, zone 6).

```mermaid
timeline
  title Contract coverage by traffic
  section Query
    RetrieveObservationWindow : Traffic observation, the days the traffic of a team space is kept
    MeasureContractCoverage : Test design, each contract against the calls of its flows, in both directions
  section Event
    none : nothing is written, nothing is recorded, no alert is raised
  section Read Model
    ContractCoverage : Contract vs traffic zone 3, Overview zone 6
```

## Tell the window the traffic covers

Context: Traffic observation. Trigger: Test design, when it measures the coverage of a team space.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveObservationWindow` (`application.traffic.api`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Gateway | `TeamTrafficSettings` | the `RetentionPeriod` of the team space: `traffic.retentionDays` of its `.foundry/config.yaml`, 7 days when it says nothing |
| Outcome | Read Model | `ObservationWindow` | `Days: count` |

Rules (§11 Données, H3): `ListObservedExchanges` lists only what the retention keeps; the window is that retention. « Not observed for 7 days » means no call of the operation among the exchanges kept for the last 7 days.

## Measure the coverage of each contract

Context: Test design. Trigger: the person opens the Contract vs traffic screen (zone 3) or the Overview (zone 6).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `MeasureContractCoverage` (`application.design.query`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Query | `ListObservedExchanges` (Traffic observation), `RetrieveObservationWindow` (Traffic observation) | the exchanges kept, each with its service; the window |
| Reads | Query | `ListTeamContracts` and the binding of each flow (`TrafficFlows`, [Flow binding](../flow-binding/README.md)) | the team's own and common contracts; the API a rule binds each flow to |
| Reads | Query | `PathPatterns` ([Path patterns](../path-patterns/README.md)), `PathDecisionJournal` | the pattern each path takes in the Sources screen, the paths a person kept fixed |
| Then | Domain service | `TrafficCoverage` | one contract, the calls it may take |
| Outcome | Read Model | `ContractCoverage` | `WindowDays: count`, `Apis: list of ApiCoverage`, `Unreached: list of text` |
| | | `ApiCoverage` | `ApiName`, `ApiVersion`, `Source: git \| microcks`, `Unobserved: list of text` (`DELETE /payments/{id}`), `Undocumented: list of UndocumentedOperationView` (`Method`, `Pattern`, `Status: proposed \| confirmed \| corrected`, `Parameters: list of text`, `Calls: count`, `Action: propose-addition`), `Parameters: list of UndocumentedParameterView` (`Operation`, `Name`, `Calls: count`, `Of: count`), `Omitted: list of (Kind, Count)` |

Rules (E2.18, E2.10):

- **APIs.** The contracts the team space owns or shares (§11 Isolation, API ownership rule), an API in both sources being one, its repository's copy first, as `ListTeamContracts` reads them; another team's API is never listed, nor measured. A contract Foundry cannot read is left out; a source that did not answer is listed in `Unreached`. Each API is listed, even without any call: its operations are then all « not observed ».
- **Calls.** Those of the flows bound to the API, and those of unmatched or unnamed flows its paths match, as for the candidates ([Flow binding](../flow-binding/README.md)); a call bound to another API never counts. Only this team space's traffic is read. A call belongs to the operation its path and method match (`OperationTemplates`: the template with the fewest parameters, a path a person kept fixed matching only an exact template, E2.12).
- **Documented, not observed.** Each operation of the contract no call matched in the window, in contract order: « Not observed for 7 days », impact « Not reported », status « No traffic ». It raises no alert, no divergence and no event: E2.10.
- **Observed, not documented: operations.** Each call of a flow bound to the API that matches none of its operations is an operation the contract does not document: its method and the pattern its path takes in the Sources screen (`path.naming v1` and the decisions of the team, E2.8, E2.12), `/orders/{orderId}/history`, with its calls and the status of its pattern. A call of an unmatched or unnamed flow that matches no operation is not attributed to any API: it stays in the unmatched traffic (zone 5) and in [Contract from traffic](../contract-from-traffic/README.md). Listed in the order their first call arrived.
- **Observed, not documented: parameters.** For each call that matches an operation, each query parameter name the operation does not declare (any of its parameters, path, query or header, of that name) is listed with its operation, the calls that carried it (a call carrying it twice counts once) and the calls of the operation (`Of`): « size, in 52 of 52 calls ». Request headers are not measured.
- **Propose the addition.** Each undocumented operation carries the action `propose-addition`: the screen shows the OpenAPI path item to add to the contract's primary source, its path parameters named as the pattern names them, each a required `string`; Foundry writes nothing (principle 5). The proposal that adds it to the contract, a preview and a pull request, is the « add the new operations » mode of the follow-up of a divergence (E2.13, #43), not this feature.
- **No observed value.** Only names leave the measure: no query value, path value or body is read beyond the path and the parameter names. A name is never listed when it reads as a value or a secret (`ValueLikeName`: an email, a UUID, a date, a number, a key or token prefix such as `sk_live_`, `ghp_`, `eyJ`, an AWS access key, a long hexadecimal run, a high-entropy token), when it carries a credential (`access_token`, `api_key`, `apikey`, `X-Amz-Signature`, `X-Amz-Credential`, `X-Amz-Security-Token`, as Traffic observation reads them, E2.17), or when it is longer than 128 characters: it is counted (`withheld-parameter`). An undocumented operation whose pattern holds a fixed segment that reads as a value, or longer than 128 characters, or whose method OpenAPI does not name, is not listed: its calls are counted (`withheld-operation`).

Hostile input (§11 Données: traffic is untrusted; one exchange never fails the list):

- Each call is measured alone: a call whose reading fails is counted (`unread-call`) and the others go on; a contract whose measure fails is left out.
- A query is scanned once, pair by pair, for its names only: at most 64 distinct names per call, the others counted (`query-name`); a raw name longer than 384 characters is never decoded. No pattern of a contract and no expression of the team is ever run on an observed value.
- Each distinct method and path is matched once against the operations of a contract, then reused; each distinct path is named once (`PathPatterns`), and only when a bound call matches no operation: a team space whose calls all match its contracts reads its contracts once.
- At most 100 rows of each list per API, the first to appear: the operations not observed past it (`unobserved`), the calls of the undocumented operations past it (`undocumented-call`), the parameter occurrences past it (`parameter`) are counted. `Omitted` lists each count above zero.

Refusals: none. Nothing is written.

Observed: `ContractCoverage` (`GET /api/traffic/coverage`), Order API 1.3: `Unobserved` `DELETE /orders/{orderId}`; `Undocumented` `GET /orders/{orderId}/history`, 2 calls, `propose-addition`; `Parameters` `GET /orders` `size`, 3 of 4 calls; `Omitted` `withheld-parameter` for `access_token` and `sk_live_…`.

Contract vs traffic zone 3 (§19): below the divergences, the coverage of each contract, one row per finding: the API, the operation, the finding (« Undocumented query parameter size, in 52 of 52 calls », « Called 8 times, not in the contract », « Not observed for 7 days »), the impact (« Non-breaking » for what the contract does not document, « Not reported » for what nobody called) and, on an undocumented operation, « Propose the addition ». Overview zone 6: the same rows, without the action.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Tell the window the traffic covers | #44 AC-03 (« non appelée depuis 7 jours ») |
| Measure the coverage of each contract | #44 AC-01 (an undocumented query parameter listed with its calls), AC-02 (an undocumented operation listed with the action « proposer l'ajout »), AC-03 (a documented operation not called for 7 days shown « non observée », without alert); zone 3 of the Contract vs traffic mock-up, zone 6 of the Overview mock-up |
