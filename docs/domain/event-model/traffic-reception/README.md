# Traffic reception

A team's standard OpenTelemetry Collector, configured only, exports the traces of its preproduction to Foundry (E2.1). Foundry keeps the HTTP server spans as exchanges and ignores the others (E2.2), designates the team space by the token of the export (E2.7), and turns the exchanges into candidate examples of the contracts they match, opened as a proposal to review (E2.3). Nothing reaches a repository or Microcks without that review (principle 1).

Contexts: [Traffic observation](../traffic.md) (reception, retention, the exchanges of a team space), [Test design](../design.md) (candidate examples), [Proposal and decision](../proposal.md) (the proposal, unchanged). Tactical design: [traffic.md](../../../architecture/traffic.md), [design.md](../../../architecture/design.md). PRD: E2.1, E2.2, E2.3, E2.7, H3, §11 Isolation, §19 (Sources, zones 1, 3 and 4).

```mermaid
timeline
  title Traffic reception
  section Command
    IngestTraces : OTLP export, POST /v1/traces, x-foundry-token
    ProposeTrafficExamples : « Open candidates », one API
  section Event
    TrafficReceived : the exchanges and ignored spans of one export, kept per team space
    ProposalSubmitted : Proposal and decision, unchanged
  section Read Model
    TrafficReceptionSummary : zone 3, status, token, body attributes, report
    ObservedExchange : the exchanges kept, open host service
    TrafficCandidateList : zone 3, the candidates of each API
```

## Receive an OTLP export

Trigger: a Collector's `otlphttp` exporter posts `ExportTraceServiceRequest` in protobuf (`application/x-protobuf`, plain or gzip) to `POST /v1/traces` on port 4318, with the header `x-foundry-token`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `IngestTraces` (`application.traffic.command`) | `Token: text`, `Payload: bytes` (the protobuf export, inflated) |
| Reads | Port | `TrafficTokens`, `TraceReader`, `TeamTrafficSettings`, `TrafficClock` | the team space of the token; the spans of the payload; the body aliases and the retention of `.foundry/config.yaml` |
| State change | Domain Event | `TrafficReceived` (a `ReceivedTraffic` appended to the `ExchangeLog`) | `ReceivedAt: time`, `Reception` (`Exchanges`, `IgnoredSpans: count`) |
| Outcome | Read Model | `ReceptionReport` | `Exchanges: count`, `IgnoredSpans: count`, `Incomplete: count` |

Rules:

- The token is checked before the payload is read; tokens are compared in constant time and never written whole: `fdy_••••••••3f2a` (E2.7).
- A span is an exchange when it is a `SERVER` span carrying `http.request.method`, `url.path` and `http.response.status_code` (a status from 100 to 599); every other span is ignored and counted (E2.2). Only the stable names of the OpenTelemetry HTTP semantic conventions are read.
- The request and response read: `url.query`, the `http.request.header.*` and `http.response.header.*` attributes (an array joined by `, `), the bodies from `http.request.body.content` and `http.response.body.content`, then the aliases the team declares in `.foundry/config.yaml` (`traffic.bodyAliases.request`, `traffic.bodyAliases.response`), in that order. A blank value reads as absent.
- An exchange is incomplete when its response carries no body; it is kept and counted (E2.2).
- Retention: `traffic.retentionDays` of `.foundry/config.yaml`, 7 days by default; each export forgets the receptions older than it (H3). A team space keeps at most `foundry.traffic.receptions-per-team-space` receptions (1 000), the oldest forgotten first.
- Untrusted input (E2.1): over `foundry.otlp.http.max-request-size` (4 MiB) declared or read, or a gzip inflating over `max-decompressed-size` (16 MiB), 413 before the rest is read; protobuf nesting is bounded. More than `concurrent-exports` (8) exports at once, 429 with `Retry-After`, which a Collector retries. Never a 500 on what a sender sent.

Refusals (none changes state or raises an event):

| Refusal | When | HTTP |
| --- | --- | --- |
| `TrafficTokenRefused` | no token, or one no administrator issued | 401 |
| `TracesNotReadable` | the payload is not an OTLP trace export | 400 |
| (receiver) | another path or method; another media type or encoding; too large; too many at once | 404, 415, 413, 429 |

Observed: `Exchanges`, `IgnoredSpans`, `Incomplete` per export.

## Read the traffic listener of a team space

Trigger: the person opens the Sources screen (zone 3).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `SummarizeTrafficReception` (`application.traffic.query`) | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `TrafficReceptionSummary` | `LastReceivedAt: optional time`, `Exchanges: count`, `IgnoredSpans: count`, `Incomplete: count`, `MaskedToken: optional text`, `RequestBodyAttributes`, `ResponseBodyAttributes: list of text`, `RetentionDays: count` |

Rules: only the receptions within the retention count. « Receiving » once one was kept, « Waiting for traffic » before. The entry point adds the protocols received (OTLP HTTP/protobuf; gRPC and HTTP/JSON not yet) and the endpoint a Collector exports to (`foundry.otlp.endpoint`), and zone 4 writes the Collector configuration that reaches it, its token read from the Collector's environment, the authorization header deleted by the sender.

## List the exchanges of a team space

Trigger: Test design asks Traffic observation for the exchanges it keeps, through its open host service.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListObservedExchanges` (`application.traffic.api`) | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | list of `ObservedExchange` | `Method`, `Path: text`, `Query: optional text`, `Status: number`, `RequestHeaders`, `ResponseHeaders: map of text`, `RequestBody`, `ResponseBody: optional text` |

Rules: only the exchanges within the retention, in the order received; plain records, no type of `domain.traffic` (§11 Isolation: only the caller's team space).

## List the candidates of each API

Trigger: the person opens the Sources screen (zone 3, « Candidates from traffic »).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListTrafficCandidates` (`application.design.query`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Query | `ListObservedExchanges` (Traffic observation), `ListTeamContracts` (Test design) | as above; [contract audit](../contract-audit/README.md) § Collect the contracts of a team space |
| Outcome | Read Model | `TrafficCandidateList` | `Apis: list of ApiTrafficCandidates` (`Api: ApiIdentity`, `Source: microcks or git`, `Contract`, `Examples: ExampleSet`), `Unreached: list of text` |

Rules:

- An exchange matches the operation whose method and path template it fits: segment by segment, a `{name}` takes one non-empty segment, URL-decoded. When several fit, the one with the fewest parameters wins (`/pastry/today` before `/pastry/{name}`).
- Each exchange that matches becomes one example of the technique `traffic` (« Observed traffic »), named `traffic-1`, `traffic-2`… per API in the order received: its path parameters and query as observed, its request body when there is one, its response status and body (JSON when the content type says so, else text). The request headers are never copied (the authorization the sender left, among others).
- An incomplete exchange gives an example noted `IncompleteExchange` on its response body.
- Ownership (API ownership rule): an API read from the team's bound repository belongs to the team and is read from there first; an API only Microcks holds is common, and its candidates say so. An API with no candidate is not listed; a contract Foundry cannot read is left out.

## Open the candidates of an API for review

Trigger: the person clicks « Open candidates » on one API (zone 3).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProposeTrafficExamples` (`application.design.command`) | `ProposalId`, `TeamSpaceId`, `Api: ApiIdentity` |
| Reads | Query | `ListTrafficCandidates` | as above |
| State change | Domain Event | `ProposalSubmitted` (Proposal and decision, through `SubmitProposal`) | the examples file of the API, one review item per candidate, the contract, a note `CommonApi` (name, version) for a common API |
| Outcome | Read Model | the proposal under review | the Review screen |

Refusals: `TrafficCandidatesNotFound`: traffic gave the API no candidate. HTTP 404.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Receive an OTLP export | #34 AC-01 (traces received), AC-02 (non-HTTP spans ignored), AC-03 (body attribute alias), error case (unknown token) |
| Read the traffic listener of a team space | #34 AC-01, AC-02, AC-03 (zone 3 of the Sources mock-up) |
| List the exchanges of a team space | #34 AC-01, retention |
| List the candidates of each API | #34 AC-04 |
| Open the candidates of an API for review | #34 AC-04, API ownership (common API) |
