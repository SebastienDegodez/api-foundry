# Traffic reception

A team's standard OpenTelemetry Collector, configured only, exports the traces of its preproduction to Foundry (E2.1). Foundry keeps the HTTP server spans as exchanges and ignores the others (E2.2), designates the team space by the token of the export (E2.7), and turns the exchanges into candidate examples of the contracts they match, opened as a proposal to review (E2.3). Nothing reaches a repository or Microcks without that review (principle 1).

Contexts: [Traffic observation](../traffic.md) (reception, retention, the exchanges of a team space), [Test design](../design.md) (candidate examples), [Proposal and decision](../proposal.md) (the proposal, unchanged). Tactical design: [traffic.md](../../../architecture/traffic.md), [design.md](../../../architecture/design.md). PRD: E2.1, E2.2, E2.3, E2.7, H3, §11 Isolation, §19 (Sources, zones 1, 3 and 4).

```mermaid
timeline
  title Traffic reception
  section Command
    IngestTraces : OTLP export, POST /v1/traces, x-foundry-token
    ForgetExpiredTraffic : every ten minutes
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
| Trigger | Command | `IngestTraces` (`application.traffic.command`) | `Token: text`, `Payload: stream` (the protobuf export, inflated as it is read) |
| Reads | Port | `TrafficTokens`, `TraceReader`, `TeamTrafficSettings`, `TrafficClock` | the team space of the token; the spans of the payload; the body aliases and the retention of `.foundry/config.yaml` |
| State change | Domain Event | `TrafficReceived` (a `ReceivedTraffic` appended to the `ExchangeLog`) | `ReceivedAt: time`, `Reception` (`Exchanges`, `IgnoredSpans: count`) |
| Outcome | Read Model | `ReceptionReport` | `Exchanges: count`, `IgnoredSpans: count`, `Incomplete: count` |

Rules:

- The receiver resolves the token before it takes a slot or reads a byte of the body, and the command checks it again; tokens are compared in constant time and never written whole: Foundry's prefix `fdy_`, when the token has it, then `••••••••` and its last four characters (`fdy_••••••••3f2a`), nothing else of it (E2.7).
- A span is an exchange when it is a `SERVER` span carrying `http.request.method`, `url.path` and `http.response.status_code` (a status from 100 to 599); every other span is ignored and counted (E2.2). Only the stable names of the OpenTelemetry HTTP semantic conventions are read.
- The request and response read: `url.query`, the `http.request.header.*` and `http.response.header.*` attributes (an array joined by `, `), the bodies from `http.request.body.content` and `http.response.body.content`, then the aliases the team declares in `.foundry/config.yaml` (`traffic.bodyAliases.request`, `traffic.bodyAliases.response`), in that order. A blank value reads as absent.
- An exchange is incomplete when its response carries no body; it is kept and counted (E2.2).
- Retention: `traffic.retentionDays` of `.foundry/config.yaml`, 7 days by default; each export forgets the receptions older than it, and every ten minutes each team space forgets them even without an export (`ForgetExpiredTraffic`, H3). A team space keeps at most `foundry.traffic.receptions-per-team-space` receptions (1 000) and `foundry.traffic.characters-per-team-space` characters of exchanges (8 M: method, path, query, headers, bodies, plus 512 per exchange for the objects holding it), all team spaces together at most `foundry.traffic.characters-all-team-spaces` (32 M), the oldest reception forgotten first, of the team space then of the replica; the last reception is kept even alone over the bound.
- Untrusted input (E2.1), bounds sized for the chart's 512 MiB pod (`ARCHITECTURE.md` § Deployment): before a byte of the body is read, the request must declare a `Content-Length` (411 otherwise) within `foundry.otlp.http.max-request-size` (4 MiB, 413) and carry an issued token (401); then it takes one of `concurrent-exports` slots (8) and reserves its bytes (request, plus its inflation limit when gzip) against `in-flight-budget` (16 MiB), one team space at most half of each (a team space reading none may always read one), else 429 with `Retry-After`, which a Collector retries. The body is read into one array of the declared length within `read-timeout-seconds` (10; 408 otherwise, its slot freed), then inflated and parsed as a stream off the event loop: a gzip body may inflate to `max-inflation-ratio` (32) times its size, at least 1 MiB and at most `max-decompressed-size` (8 MiB), 413 beyond; protobuf nesting is bounded. An export is walked field by field and never held whole as protocol objects; it may hold at most 4 096 spans and attributes (array elements included) plus one span per 48 bytes and one attribute per 24 bytes read, 413 beyond: a Collector's default batch of 8 192 spans of 15 attributes stays well within, and the Collector configuration of the Sources screen masks the authorization header then batches by 2 048 spans in its traces pipeline (`processors: batch: {send_batch_size: 2048, send_batch_max_size: 2048}`; the Collector requires the maximum to be at least the batch size, 8 192 by default). A gzip export reserves its size plus how far it may inflate: from 256 KiB declared, about 8.25 MiB, more than half the 16 MiB budget, so such exports run one at a time (the others answered 429 and retried); batches of 2 048 spans (`send_batch_size` and `send_batch_max_size`, as the Sources screen shows) keep exports small enough to run side by side. Connections beyond `max-connections` (1 024), or beyond `max-connections-per-address` (32) from one remote address, are closed as soon as accepted (behind a load balancer or a NAT where all Collectors share one address, raise the latter up to the former: the chart's `otlp.maxConnectionsPerAddress`); one that does not deliver a request's headers within the read timeout of opening, or of its previous answer, is closed; HTTP/1.1 only. Never a 500 on what a sender sent.

Refusals (none changes state or raises an event):

| Refusal | When | HTTP |
| --- | --- | --- |
| `TrafficTokenRefused` | no token, or one no administrator issued | 401 |
| `TracesNotReadable` | the payload is not an OTLP trace export | 400 |
| (receiver) | another path or method; another media type or encoding; no declared length; too large; too slow; too many at once | 404, 415, 411, 413, 408, 429 |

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
- Ownership ([API ownership](../api-ownership/README.md)): every API some call matches is listed, whichever team owns it, with its owner. Only the team that owns it, or any team for a common API (no repository, or one bound to no team), proposes its candidates; another team's API is shown, never proposed. An API read from the team's bound repository is read from there first. An API with no candidate is not listed; a contract Foundry cannot read is left out.
- A contract receives at most 100 candidates, the first received (`ObservedCalls.CANDIDATE_LIMIT`), so that a review stays readable until deduplication (E2.16).
- Paths and queries are percent-decoded leniently: a bad escape (`%zz`, `50%`, a trailing `%`) or bytes that are not UTF-8 are kept as observed, a `+` is itself in a path and a space in a query. Header names are lower-cased.

## Open the candidates of an API for review

Trigger: the person clicks « Open candidates » on one API (zone 3).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProposeTrafficExamples` (`application.design.command`) | `ProposalId`, `TeamSpaceId`, `Api: ApiIdentity` |
| Reads | Query | `ListTrafficCandidates` | as above |
| State change | Domain Event | `ProposalSubmitted` (Proposal and decision, through `SubmitProposal`) | the examples file of the API, one review item per candidate, the contract |
| Outcome | Read Model | the proposal under review | the Review screen |

Refusals: `TrafficCandidatesNotFound`: traffic gave the API no candidate, HTTP 404. `ApiOwnedByAnotherTeam`: the API belongs to another team ([API ownership](../api-ownership/README.md)), HTTP 403; the Sources screen shows « belongs to <team> » and disables « Open candidates » for it.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Receive an OTLP export | #34 AC-01 (traces received), AC-02 (non-HTTP spans ignored), AC-03 (body attribute alias), error case (unknown token) |
| Read the traffic listener of a team space | #34 AC-01, AC-02, AC-03 (zone 3 of the Sources mock-up) |
| List the exchanges of a team space | #34 AC-01, retention |
| List the candidates of each API | #34 AC-04 |
| Open the candidates of an API for review | #34 AC-04, API ownership (Sebastien 2026-12-03: another team's API is shown, never proposed; a common API is proposed by any team) |
