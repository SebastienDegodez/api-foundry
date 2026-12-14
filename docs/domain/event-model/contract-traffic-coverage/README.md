# Contract coverage by traffic

A contract and its traffic cover each other in two directions (E2.18): an operation the contract documents that nobody called while the traffic was kept, and an operation or a query parameter the callers use that the contract does not document. Foundry lists both for each contract a team owns or shares, from the traffic of its flows, so that its owner sees what her contract does not say and what the traffic has not exercised yet. An operation nobody called is shown « not observed », never as a divergence nor as an alert (E2.10): nobody can tell from silence that it is gone. No score, no percentage (principle 7).

Contexts: [Test design](../design.md) (the coverage of each contract), [Traffic observation](../traffic.md) (the exchanges, unchanged; the window they cover). Tactical design: [design.md](../../../architecture/design.md) § Contract coverage by traffic, [traffic.md](../../../architecture/traffic.md) § Use cases. PRD: E2.18, E2.10, E2.4, E2.8, E2.12, E2.13, §11 Isolation and Données, principle 7, §19 (Contract vs traffic, zone 3; Overview, zone 6).

```mermaid
timeline
  title Contract coverage by traffic
  section Query
    IObservedTraffic.Window : Traffic observation, the days the traffic of a team space is kept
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
| Trigger | Query | `IObservedTraffic.Window` (`Foundry.Application.Traffic.Published`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Gateway | `ITeamTrafficSettingsGateway` | the `RetentionPeriod` of the team space: `traffic.retentionDays` of its `.foundry/config.yaml`, 7 days when it says nothing |
| Reads | Gateway | `IExchangeLog` | since when what it keeps of the team space is complete: its first reception since the log started, or the oldest it still keeps once a bound made it forget one |
| Outcome | Read Model | `ObservationWindow` | `Observed: duration` (whole `days`, whole `hours`) |

Rules (§11 Données, H3, E2.10): `ListObservedExchanges` lists only what the retention keeps; the window is that retention, cut to what was really observed. The log lives in the replica's memory: after a restart, on a team space's first export, or once the log forgot a reception to stay within its bounds, the window is the time since then, never more; without any reception it is nothing. « Not observed for 7 days » means no call of the operation among exchanges kept complete for the last 7 days; « Not observed for 2 days », after a restart two days ago.

## Measure the coverage of each contract

Context: Test design. Trigger: the person opens the Contract vs traffic screen (zone 3) or the Overview (zone 6).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `MeasureContractCoverage` (`Foundry.Application.Design`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Query | `IObservedTraffic.List`, `IObservedTraffic.Window` (Traffic observation) | the exchanges kept, each with its service; the window |
| Reads | Query | `ListTeamContracts` and the binding of each flow (`TrafficFlows`, [Flow binding](../flow-binding/README.md)) | the team's own and common contracts; the API a rule binds each flow to |
| Reads | Query | `PathPatternCatalog` through `IPathPatternSources` ([Path patterns](../path-patterns/README.md)), `IPathDecisionJournalGateway` | the pattern each path takes in the Sources screen, the paths a person kept fixed |
| Then | Domain service | `TrafficCoverage` | one contract, the calls it may take |
| Reads | Port | `IContractServers` | the query parameters each contract declares as `apiKey` (`queryKeysOf`, E2.17) |
| Outcome | Read Model | `ContractCoverage` | `WindowDays: count`, `WindowHours: count`, `Apis: list of ApiCoverage`, `Unreached: list of text` |
| | | `ApiCoverage` | `ApiName`, `ApiVersion`, `Source: git \| microcks`, `Calls: count` (the calls that counted for it), `Unobserved: list of text` (`DELETE /payments/{id}`), `Undocumented: list of UndocumentedOperationView` (`Method`, `Pattern`, `Status: proposed \| confirmed \| corrected`, `Parameters: list of text`, `Calls: count`, `Response: status`, `Action: propose-addition`), `Parameters: list of UndocumentedParameterView` (`Operation`, `Name`, `Calls: count`, `Of: count`), `Omitted: list of (Kind, Count)` |

Rules (E2.18, E2.10):

- **APIs.** The contracts the team space owns or shares (§11 Isolation, API ownership rule), an API in both sources being one, its repository's copy first, as `ListTeamContracts` reads them; another team's API is never listed, nor measured. A contract Foundry cannot read is left out; a source that did not answer is listed in `Unreached`. Each API is listed, even without any call: its operations are then all « not observed ».
- **Calls.** Those of the flows bound to the API, and the calls of an imported HAR file its paths match (an unmatched flow, or a call exported without a service, counts for no API until a person binds it), as for the candidates ([Flow binding](../flow-binding/README.md)); a call bound to another API never counts. Only this team space's traffic is read. A call belongs to the operation its path and method match (`OperationTemplates`: the template with the fewest parameters, a path a person kept fixed matching only an exact template, E2.12).
- **Documented, not observed.** Each operation of the contract no call matched in the window, in contract order: « Not observed for 7 days » (the window as observed: « for 2 days », « for 3 hours », « for less than an hour »), impact « Not reported », status « No traffic ». It raises no alert, no divergence and no event: E2.10. An API no call counted for shows one line, « No traffic observed », never one row per operation; the Overview does not show it.
- **Implicit methods.** `OPTIONS`, and `HEAD` where `GET` matches an operation of the same path, are counted (`implicit-call`), never listed as undocumented: no contract documents them on purpose.
- **Observed, not documented: operations.** Each call of a flow bound to the API that matches none of its operations is an operation the contract does not document: its method and the pattern its path takes in the Sources screen (`path.naming v2` and the decisions of the team, E2.8, E2.12), `/orders/{orderId}/history`, with its calls and the status of its pattern. A HAR call that matches no operation is not attributed to any API, and an unmatched flow's calls never are: they stay in the unmatched traffic (zone 5) and in [Contract from traffic](../contract-from-traffic/README.md). Listed in the order their first call arrived.
- **Observed, not documented: parameters.** For each call that matches an operation, each query parameter name the operation does not declare (any of its parameters, path, query or header, of that name) is listed with its operation, the calls that carried it (a call carrying it twice counts once) and the calls of the operation (`Of`): « size, in 52 of 52 calls ». Request headers are not measured.
- **Propose the addition.** Each undocumented operation carries the action `propose-addition`: the screen shows the OpenAPI path item to add to the contract's primary source, its path parameters named as the pattern names them, each a required `string`, and the response status most of its calls got (`200` when none was a status from `100` to `599`); Foundry writes nothing (principle 5). The proposal that adds it to the contract, a preview and a pull request, is the « add the new operations » mode of the follow-up of a divergence (E2.13, #43), not this feature.
- **No observed value.** Only names leave the measure: no query value, path value or body is read beyond the path and the parameter names. A name is listed only as the field divergences list a name (`ObservedName`, the one rule for a name a call gives): plain (letters, digits, `_`, `-`, `.`, `$`), at most 64 characters, without the shape of a secret, not reading as a value (`ValueLikeName`: an email, a UUID, a date, a number, a key or token prefix such as `sk_live_`, `ghp_`, `eyJ`, an AWS access key, a long hexadecimal run, a high-entropy token), so that free text such as `Jean Dupont` never is; nor when it carries a credential (`access_token`, `api_key`, `apikey`, `X-Amz-Signature`, `X-Amz-Credential`, `X-Amz-Security-Token`, as Traffic observation reads them, and the names the contract declares as `apiKey` in the query, E2.17): it is counted (`withheld-parameter`). An undeclared query parameter is a finding of the coverage only, never a field divergence: the fact appears once. An undocumented operation whose pattern holds a segment that reads as a value, or longer than 128 characters, or whose method OpenAPI does not name, is not listed: its calls are counted (`withheld-operation`).

Hostile input (§11 Données: traffic is untrusted; one exchange never fails the list):

- Each call is measured alone: a call whose reading fails is counted (`unread-call`) and the others go on; a path-pattern computation that fails is not run again for the next call; a contract whose measure fails is listed with the omission `unmeasured` and nothing else.
- A query is scanned once, pair by pair (`QueryPairs`, the one reading of a query, the field divergences' too), for its names only: at most 64 distinct names per call, the others counted (`query-name`); a raw name longer than 384 characters is never decoded. A name in brackets, as a deep object or an array writes it (`filter[status]`, `ids[]`), is the name of its parameter (`filter`, `ids`): declared, it is not listed; undeclared, it is listed once by that name. No pattern of a contract and no expression of the team is ever run on an observed value.
- Each distinct method and path is matched once against the operations of a contract, then reused; each distinct path is named once (`PathPatternCatalog`), and only when a bound call matches no operation: a team space whose calls all match its contracts reads its contracts once.
- At most 100 rows of each list per API, the first to appear: the operations not observed past it (`unobserved`), the calls of the undocumented operations past it (`undocumented-call`), the parameter occurrences past it (`parameter`) are counted. `Omitted` lists each count above zero, each line naming its API. At most 100 contracts per answer, in the order they are read, the others counted (`apisLeftOut`) and never measured. An API whose calls could not be read shows its `unread-call` line, never « no traffic observed ». The Overview shows only the APIs some call counted for, at most 10 rows, then « and N more »; it shows the omission lines even without any row.

Refusals: none. Nothing is written.

Observed: `ContractCoverage` (`GET /api/traffic/coverage`), Order API 1.3: `Unobserved` `DELETE /orders/{orderId}`; `Undocumented` `GET /orders/{orderId}/history`, 2 calls, `propose-addition`; `Parameters` `GET /orders` `size`, 3 of 4 calls; `Omitted` `withheld-parameter` for `access_token` and `sk_live_…`.

Contract vs traffic zone 3 (§19): below the divergences, the coverage of each contract, one row per finding: the API, the operation, the finding (« Undocumented query parameter size, in 52 of 52 calls », « Called 8 times, not in the contract », « Not observed for 7 days »), the impact (« Non-breaking » for what the contract does not document, « Not reported » for what nobody called) and, on an undocumented operation, « Propose the addition ». Overview zone 6: the same rows, without the action.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Tell the window the traffic covers | #44 AC-03 (« non appelée depuis 7 jours ») |
| Measure the coverage of each contract | #44 AC-01 (an undocumented query parameter listed with its calls), AC-02 (an undocumented operation listed with the action « proposer l'ajout »), AC-03 (a documented operation not called for 7 days shown « non observée », without alert); zone 3 of the Contract vs traffic mock-up, zone 6 of the Overview mock-up |
