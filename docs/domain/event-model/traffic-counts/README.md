# Traffic counts

The traffic a replica receives lives in its memory for the team's retention: a restart forgets it, and with several replicas each one sees only what reached it. The counts of that traffic, names and numbers only, are what a team needs to keep: how many calls each operation received, in how many calls each field its contract declares appears, how many calls each divergence concerns, breaking or not, and how many calls each service named calling it made (FR-102, FR-103, FR-303). Every replica counts what it received and keeps its counts in the directory the replicas share; one pass sums the counts of every replica for each team space; the Quality screen shows them, the same after a restart. No value of the traffic is ever kept (NFR-02).

Contexts: [Test design](../design.md) (the counting, the sum, the reading), [Traffic observation](../traffic.md) (the exchanges received, with when each was received), [Catalogue](../catalogue.md) (its projection runs the sum, and reads the divergences of each API through `IDesignApiDivergenceCounts.CountSince`, see [API catalogue](../api-catalogue/README.md), and the calls of each field of an operation through `IDesignOperationTraffic.CountSince`, see [Operation page](../operation-page/README.md)). Tactical design: [design.md](../../../architecture/design.md), [traffic.md](../../../architecture/traffic.md). PRD: FR-102, FR-103, NFR-02, E2.10 (an operation nobody called), H3 (retention), §11 Données.

```mermaid
timeline
  title Traffic counts
  section Command
    KeepMicrocksReading : one replica at a time, with the catalogue projection
    CountObservedTraffic : every replica, every 10 minutes and at a clean stop
    SumTrafficCounts : one replica at a time, with the catalogue projection
  section State
    Last reading of Microcks : its APIs and their contracts
    ReplicaTrafficCounts : the counts of one replica since its start, by hour
    SummedTrafficCounts : the counts of every replica, summed per team space
  section Query
    ReadTrafficCounts : the counts summed, for the team space
  section Read Model
    TrafficCountsViewModel : Quality screen, tab Traffic coverage, traffic counts zone
```

## Count what a replica received

Context: Test design. Trigger: `CountObservedTraffic`, on every replica, every 10 minutes before the expired traffic is forgotten, then once more at a clean stop.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `CountObservedTraffic` | `Replica: ReplicaId`, drawn at the replica's start |
| Reads | Query | `ListObservedExchanges` (Traffic observation), the exchanges received after a time, each with when it was received; `ListTeamContracts`; the binding of each flow; the decided path patterns | the exchanges the replica has not counted yet |
| State change | Aggregate | `ReplicaTrafficCounts` (saved, no event raised) | `TeamSpaceId`, `Replica: ReplicaId`, `Period: CountedPeriod (Since: CountingSince, Last)`, `Hours: list of (ApiHour (Api, CountedHour), ApiTrafficCounts)` |

Rules:

- One document of counts per replica and per start, per team space: a restart never overwrites the counts of a former start, they stay summed until they leave the window.
- Each exchange is counted once: a replica counts only what it received after the last exchange it counted.
- Calls are bound to their contract as for [Field divergences](../field-divergences/README.md): the flows bound to the API, the calls of an imported HAR file its paths match, the path patterns a person decided. An unmatched flow is never counted.
- For each API, the counts go to the hour the call was received in: the calls of each operation, the calls each declared body field appears in (request and response bodies), the calls of each divergence, named by its part, location, field and rule, so its class breaking or not, and the calls of each caller the reception named (`CountedCaller`: the operation and the name of the service, its client span's or its `Foundry-Caller` header's, [Traffic reception](../traffic-reception/README.md)). A call of no named caller is counted with its operation only, never under a name guessed from a host or an address. The bounds and the name filters of the comparison apply: a name read as a value is never kept.
- A count is classified by the contract read when it is counted: a later contract never reclassifies it; a new version of an API starts its own counts.
- The counts of an hour wholly past the team's retention leave the document at its next count.
- An exchange nobody can compare (a contract Foundry cannot read) is not counted; the other team spaces still are.
- While Microcks does not answer, the calls are bound and compared with what Foundry read in it last: its APIs, what tells their owner, their labels and the contracts of the REST ones, as [Keep what Microcks holds](#keep-what-microcks-holds) leaves them. So a call is counted in the pass that follows it, after a restart too. Who owns an API and which APIs are deleted are read now, not then. The calls of an API Microcks holds but never gave to Foundry are not counted. An API private to another team is left out as on the screens, and a contract of the repository that bears its name is counted as under a name no API bears. The screens still say that Microcks does not answer: only the counting reads in its place.
- While the repository of the team space does not answer, each pass still counts the calls it can bind. The others wait for the first pass the repository answers, which counts them once for each API, in the hour they were received: the calls of a flow bound to no API, and those of a HAR file, for the APIs not read yet. Nothing of the repository is copied. The calls wait in the traffic the replica keeps in memory: those that left it meanwhile (retention, bound of the traffic kept, stop of the replica) are not counted. A call counted for an API is counted for good. For a forge that never answers (not configured, access refused), they wait until they leave that traffic, and the other calls are still counted. A repository that is gone answers that it holds nothing: no call waits for it.
- A brutal stop loses at most the last 10 minutes of counts, and the calls that wait for a repository; a clean stop loses none but the calls that wait.

## Keep what Microcks holds

Context: Test design. Trigger: `KeepMicrocksReading`, run last by the pass of the catalogue projection, one replica at a time, at start then every 10 minutes. An instance whose projection is switched off keeps none: it sums no counts either.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `KeepMicrocksReading` | none |
| Reads | Microcks | every API it serves, and the contract of each REST one | |
| State change | Last reading | the APIs, and one contract for each | `Api`, `Version`, `Protocol`, `Repositories`, `UnlinkedRepositories`, `Labels`, `ImportedAt`; the contract as Microcks gives it |

Rules:

- A Microcks that does not answer leaves the last reading as it is. A contract it does not give leaves the one read before, and the others are still read.
- The contract of an API Microcks no longer holds goes. What did not change is not written again.
- It is kept with the state of the instance, for every replica, never in memory: in `.microcks/` of the directory the replicas share, or in the table `microcks_last_reading` of the database.

## Sum the counts of every replica

Context: Test design. Trigger: `SumTrafficCounts`, run by the catalogue projection after each of its passes, one replica at a time, every 10 minutes; a failure of the catalogue never stops it.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `SumTrafficCounts` | none |
| Reads | Repository | the counts of every replica of each team space; the team's retention | |
| State change | Read Model | `SummedTrafficCounts` | `CountedAt`, `Window`, `Apis: list of (ApiName, ApiVersion, Operations: list of (Operation, Calls, Fields: list of (Part, Path, Calls), Divergences: list of (Part, Location, Path, Rule, Calls)))` |

Rules:

- The sum holds the hours of counts of every replica still in the team's retention (1 to 30 days, 7 by default): the calls of an hour leave the sum at the first pass after that whole hour has left the retention.
- `Window` is the retention, shortened to the earliest start whose counts are kept: counts begun 3 days ago cover 3 days.
- The document of a replica none of whose hours is still in the window is removed: the counts of a replica gone stay summed until they expire, never dropped at once when replicas are fewer.
- A pass that finds nothing changed writes nothing.

## Read the counts of the team space

Context: Test design. Trigger: the person opens the Quality screen.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadTrafficCounts` | `TeamSpaceId: TeamSpaceId` |
| Reads | Read Model, Query | `SummedTrafficCounts`, `ListTeamContracts` | the counts summed, the APIs the team owns or shares |
| Outcome | Read Model | `TrafficCountsViewModel` | `CountedAt: date-time?`, `WindowDays`, `WindowHours`, `Apis: list of (ApiName, ApiVersion, Operations)` |
| | | operation | `Operation`, `Traffic: observed \| no-traffic-observed`, `Impact: breaking \| non-breaking \| none \| not-reported`, `Calls: count?`, `Fields: list of (Part, Field, Calls)`, `Divergences: list of (Part, Location, Field, Rule, Impact, Calls)`, `Breaking: count?`, `NonBreaking: count?` |

Rules:

- APIs: those the team owns or shares, an API in both sources being one, as `ListTeamContracts` reads them; another team's API is never listed. Each operation its contract declares is listed, in the contract's order.
- The fields of an operation are listed by part (a status such as `201`, then `request`), then by path; its divergences by part, then location (`body`, `header`, `query`…), then path, then rule; each in the order of the characters of their names (`201` before `request`, `amount` before `note`, `value-outside-bounds` before `value-outside-type`), the same on every replica and after a restart.
- An operation with no call counted is « no traffic observed »: no count, never « 0 divergence » nor an alert (E2.10).
- `Breaking` and `NonBreaking` count the divergences of the operation in each class, as the rule catalogue of [Field divergences](../field-divergences/README.md) classifies them; `Impact` is breaking when one of them is, `none` without divergence. A rule the catalogue no longer knows is not shown.
- `WindowDays` and `WindowHours` are the summed window in whole days and whole hours, as the coverage writes its window; both 0 and no `CountedAt` before the first sum.
- The reading never touches the traffic in memory: what it shows is the same on every replica and after a restart. The live divergences, with their values and traces, stay on the list and the detail of [Field divergences](../field-divergences/README.md); after a restart they show only what was received since.
- Names and numbers only: an operation, a field path, a rule, a class, the window and counts; never a parameter value, a body nor a header value (NFR-02).

Observed: `TrafficCountsViewModel` (`GET /api/traffic/counts`), acme-payments 2.3.0, `POST /refunds`: 1 240 calls, `reason` in 1 180 calls, 1 breaking divergence `request · amount` `value-outside-bounds` in 3 calls, window 7 days; `POST /payments/{paymentId}/capture`: no traffic observed. The same after both replicas restarted.

Tab « Traffic coverage » of Quality, traffic counts zone (under the contract coverage): what the counts cover and when they were summed (« … (7 days), summed on 2026-12-09 10:28 UTC »), or that none was summed yet; one row per operation: the API, the operation, its calls or « No traffic observed », the calls of each field, each divergence with its class and calls, the totals breaking and non-breaking.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Count what a replica received | #539 AC-01 (1 240 calls, `reason` in 1 180, 1 breaking divergence of 3 calls), AC-02 (counted at a clean stop), AC-03 (the counts kept hold no value); #553 AC-01 (the calls of each caller), AC-04 (the caller, the operation and the calls, never a value) |
| Sum the counts of every replica | #539 AC-01 (two replicas, 800 + 440; the hour that leaves the retention), AC-02 (the counts of a former start still summed) |
| Read the counts of the team space | #539 AC-01 (the window of 7 days), AC-02 (intact after a restart), AC-03 (no value in the team space nor the catalogue), AC-04 (an operation nobody called « no traffic observed ») |
