# Traffic reception

A team's standard OpenTelemetry Collector, configured only, exports the traces of its preproduction to Foundry, in gRPC, HTTP/protobuf or HTTP/JSON as it is (E2.1); a full queue tells it to retry, and a team space switches its reception off without effect on the observed application (E2.5). Foundry keeps the HTTP server spans as exchanges and ignores the others (E2.2), designates the team space by the token of the export (E2.7), and turns the exchanges into candidate examples of the contracts they match, opened as a proposal to review (E2.3). Nothing reaches a repository or Microcks without that review (principle 1).

Contexts: [Traffic observation](../traffic.md) (reception, retention, the exchanges of a team space), [Test design](../design.md) (candidate examples), [Proposal and decision](../proposal.md) (the proposal, unchanged). Tactical design: [traffic.md](../../../architecture/traffic.md), [design.md](../../../architecture/design.md). PRD: E2.1, E2.2, E2.3, E2.5, E2.7, H3, §11 Isolation, Innocuité and Scalabilité, §19 (Sources, zones 1, 3 and 4).

```mermaid
timeline
  title Traffic reception
  section Command
    IngestTraces : OTLP export, gRPC Export or POST /v1/traces, x-foundry-token
    KeepQueuedTraces : once per export queued
    ForgetExpiredTraffic : every ten minutes
    ProposeTrafficExamples : « Open candidates », one API
  section Event
    TracesQueued : the spans of one export, waiting in the queue
    TrafficReceived : the exchanges and ignored spans of one export, kept per team space
    ProposalSubmitted : Proposal and decision, unchanged
  section Read Model
    TrafficReceptionSummary : zone 3, status, token, body attributes, report
    ObservedExchange : the exchanges kept, open host service
    TrafficCandidateList : zone 3, the candidates of each API
```

## Receive an OTLP export

Trigger: a Collector's `otlp` exporter calls the gRPC method `opentelemetry.proto.collector.trace.v1.TraceService/Export` on port 4317 (HTTP/2 without TLS, its message plain or gzip), or its `otlphttp` exporter posts `ExportTraceServiceRequest` to `POST /v1/traces` on port 4318, in protobuf (`application/x-protobuf`) or in JSON (`application/json`, `encoding: json`), plain or gzip; each with the header `x-foundry-token`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `IngestTraces` (`Foundry.Application.Traffic`) | `Token: text`, `Encoding: TraceEncoding` (`PROTOBUF` for gRPC and HTTP/protobuf, `JSON`), `Payload: stream` (the export, inflated as it is read) |
| Reads | Port | `ITrafficTokensGateway`, `ITrafficSettings`, `ITraceReaderGateway`, `ITrafficQueue` | the team space of the token; its reception switch; the spans of the payload in its encoding; the spans queued in all and for the team space |
| State change | Domain Event | `TracesQueued` (a `QueuedTraces` offered to the `ITrafficQueue`) | `TeamSpaceId`, `Spans` |
| Outcome | Read Model | `QueuedTraces` | the receiver answers: HTTP 200 with an empty `ExportTraceServiceResponse` (`{}` in JSON), gRPC `OK` |

Rules:

- The three encodings give the same spans, hence the same exchanges: the JSON encoding of OTLP is read as its specification writes it (keys in lowerCamelCase, a span kind as its number, or its name, an `intValue` as a decimal string or a number, the identifiers in hexadecimal and left out), an unknown field skipped (E2.1).
- The receiver resolves the token before it takes a slot or reads a byte of the body, and the command checks it again; tokens are compared in constant time and never written whole: Foundry's prefix `fdy_`, when the token has it, then `••••••••` and its last four characters (`fdy_••••••••3f2a`), nothing else of it (E2.7).
- Reception switch: `traffic.enabled: false` in the team's `.foundry/config.yaml` switches the reception of the team space off; an export is then refused before its payload is parsed (its bytes are received within the receiver's bounds, then dropped), nothing of it kept (E2.5). The observed application is never on the way: a Collector exports apart from the requests it observes, and a refusal costs it only a dropped batch.
- The queue between reception and keeping holds at most `foundry.traffic.queue-spans` spans (4 096 by default, configurable by the operator, `FOUNDRY_TRAFFIC_QUEUE_SPANS` or the chart's `traffic.queueSpans`; one team space at most half, 2 048 by default): an empty queue takes any one export, however large, so that no export waits forever; otherwise an export enters when its spans fit with those queued in all, and with half the capacity for those its team space queued, its first export too (§11 Isolation). Beyond, `TrafficQueueFull`: nothing of the export is kept, the Collector retries after the delay given, and once the queue is emptied the same export is received whole. A Collector batch larger than the queue, or than a team's half of it, thus enters only an empty queue; the Sources screen's Collector configuration batches by 2 048 spans, which fits.
- The receiver answers as soon as the export is queued, never waiting for it to be kept; it keeps the bytes it reserved for the export until its spans are kept, so that the in-flight budget bounds the queue's memory too (§11 Innocuité).

## Keep the exports of the queue

Trigger: the receiver, once per export it queued, off the event loop.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `KeepQueuedTraces` (`Foundry.Application.Traffic`) | none |
| Reads | Port | `ITrafficQueue` (the oldest export), `ITrafficSettings`, `TimeProvider` | its team space and spans; the body aliases and the retention of `.foundry/config.yaml` |
| State change | Domain Event | `TrafficReceived` (a `ReceivedTraffic` appended to the `IExchangeLog`) | `ReceivedAt: time`, `Reception` (`Exchanges`, `IgnoredSpans: count`) |
| Outcome | Read Model | `KeptTraces` | the `QueuedTraces` kept, its `ReceptionReport` (`Exchanges: count`, `IgnoredSpans: count`, `Incomplete: count`); none when the queue is empty |

Rules:

- A span is an exchange when it is a `SERVER` span carrying `http.request.method`, `url.path` and `http.response.status_code` (a status from 100 to 599); every other span is ignored and counted (E2.2). Only the stable names of the OpenTelemetry HTTP semantic conventions are read.
- The request and response read: `url.query`, the `http.request.header.*` and `http.response.header.*` attributes (an array joined by `, `), the bodies from `http.request.body.content` and `http.response.body.content`, then the aliases the team declares in `.foundry/config.yaml` (`traffic.bodyAliases.request`, `traffic.bodyAliases.response`), in that order. A blank value reads as absent.
- An exchange is incomplete when its response carries no body; it is kept and counted (E2.2).
- The caller of an exchange (FR-303): the `service.name` of the `CLIENT` span of the same export, in the same trace, whose `span_id` is the `parent_span_id` of its server span; else the `Foundry-Caller` header of its request (`http.request.header.foundry-caller`), declared by the calling service; else none: never a name read from a host, an address or the `service.name` of the server span. A blank name, or one longer than 255 characters, reads as none. A client span arrived in another export names no caller: nothing of an export is kept to match a later one.
- Accepted, then lost: the queue lives in the replica's memory, like the exchanges. An export answered 200 and still queued when the replica stops is lost, and so is one whose keeping fails (its team's `.foundry/config.yaml` unreadable at that moment), logged as a warning; the Collector does not resend it. Received traffic is a sample for candidate examples, never a record (§11 Données).
- Retention: `traffic.retentionDays` of `.foundry/config.yaml`, a whole number of days from 1 to 30 (the bound of the Settings screen), 7 days by default and for any other value, even written by hand; each export forgets the receptions older than it, and every ten minutes each team space forgets them even without an export (`ForgetExpiredTraffic`, H3). A team space keeps at most `foundry.traffic.receptions-per-team-space` receptions (1 000) and `foundry.traffic.characters-per-team-space` characters of exchanges (8 M: method, path, query, headers, bodies, plus 512 per exchange for the objects holding it), all team spaces together at most `foundry.traffic.characters-all-team-spaces` (32 M), the oldest reception forgotten first, of the team space then of the replica; the last reception is kept even alone over the bound.

## Bounds of the receiver

Untrusted input (E2.1), bounds sized for the chart's 512 MiB pod ([deployment.md](../../../architecture/deployment.md#traffic-reception-sizing)), the same for both ports, which share their connections, slots and budget:

- HTTP (4318): before a byte of the body is read, the request must declare a `Content-Length` (411 otherwise) within `foundry.otlp.http.max-request-size` (4 MiB, 413) and carry an issued token (401). gRPC (4317): the token is read from the call's metadata before a byte of its message, and the message's length from its 5-byte prefix, within the same limit (`RESOURCE_EXHAUSTED` beyond, which a Collector does not retry); one message per call (`INVALID_ARGUMENT` otherwise); a compression other than gzip is `UNIMPLEMENTED`; HTTP/2 only, at most `concurrent-exports` streams per connection.
- Then the export takes one of `concurrent-exports` slots (8) and reserves its bytes (its message, plus its inflation limit when gzip) against `in-flight-budget` (16 MiB), one team space at most half of each (a team space reading none may always read one), else HTTP 429 with `Retry-After` or gRPC `UNAVAILABLE` with a `RetryInfo`, which a Collector retries. The reservation is freed once the export is kept, or refused.
- The body is read into one array of its length within `read-timeout-seconds` (10; HTTP 408 or gRPC `DEADLINE_EXCEEDED` otherwise, its slot freed), then inflated and parsed as a stream off the event loop: a gzip body may inflate to `max-inflation-ratio` (32) times its size, at least 1 MiB and at most `max-decompressed-size` (8 MiB), 413 or `RESOURCE_EXHAUSTED` beyond; protobuf and JSON nesting is bounded. An export is walked field by field, or token by token, and never held whole as protocol objects; it may hold at most 4 096 spans and attributes (array elements included) plus one span per 48 bytes and one attribute per 24 bytes read, 413 beyond: a Collector's default batch of 8 192 spans of 15 attributes stays well within, and the Collector configuration of the Sources screen masks the authorization header then batches by 2 048 spans in its traces pipeline (`processors: batch: {send_batch_size: 2048, send_batch_max_size: 2048}`; the Collector requires the maximum to be at least the batch size, 8 192 by default). A gzip export reserves its size plus how far it may inflate: from 256 KiB declared, about 8.25 MiB, more than half the 16 MiB budget, so such exports run one at a time (the others answered 429 and retried); batches of 2 048 spans keep exports small enough to run side by side.
- Connections beyond `max-connections` (1 024), or beyond `max-connections-per-address` (32) from one remote address, both ports together, are closed as soon as accepted (behind a load balancer or a NAT where all Collectors share one address, raise the latter up to the former: the chart's `otlp.maxConnectionsPerAddress`); one that does not deliver a request's headers within the read timeout of opening, or of its previous answer, is closed. Never a 500 on what a sender sent, nor a gRPC `INTERNAL` or `UNKNOWN`.

Refusals (none keeps anything of the export):

| Refusal | When | HTTP | gRPC |
| --- | --- | --- | --- |
| `TrafficTokenRefused` | no token, or one no administrator issued | 401 | `UNAUTHENTICATED` |
| `TrafficReceptionSwitchedOff` | the team space switched its reception off | 503, `Retry-After: 3600` | `UNAVAILABLE`, `RetryInfo` 3 600 s |
| `TrafficQueueFull` | the queue does not admit the export | 429, `Retry-After: 1` | `UNAVAILABLE`, `RetryInfo` 1 s |
| `TracesNotReadable` | the payload is not an OTLP trace export | 400 | `INVALID_ARGUMENT` |
| (receiver) | another path or method; another media type or encoding; no declared length; too large; too slow; too many at once | 404, 415, 411, 413, 408, 429 | `UNIMPLEMENTED`, `UNIMPLEMENTED`, —, `RESOURCE_EXHAUSTED`, `DEADLINE_EXCEEDED`, `UNAVAILABLE` |

A 3 600 s delay is past the 300 s a Collector retries by default (`retry_on_failure.max_elapsed_time`): it drops the export at once rather than resend it to a switched-off team space.

Observed: `Exchanges`, `IgnoredSpans`, `Incomplete` per export kept.

## Read the traffic listener of a team space

Trigger: the person opens the Sources screen (zone 3).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `SummarizeTrafficReception` (`Foundry.Application.Traffic`) | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `TrafficReceptionSummary` | `SwitchedOff: yes or no`, `LastReceivedAt: optional time`, `Exchanges: count`, `IgnoredSpans: count`, `Incomplete: count`, `MaskedToken: optional text`, `RequestBodyAttributes`, `ResponseBodyAttributes: list of text`, `RetentionDays: count` |

Rules: only the receptions within the retention count. « Reception switched off » when the team space switched it off (`SwitchedOff: yes or no` in the Read Model), else « Receiving » once one was kept, « Waiting for traffic » before. The entry point adds the protocols received (OTLP gRPC on 4317, HTTP/protobuf and HTTP/JSON on 4318) and the endpoint a Collector exports to (`foundry.otlp.endpoint`), and zone 4 writes the Collector configuration that reaches it, its token read from the Collector's environment, the authorization header deleted by the sender.

## List the exchanges of a team space

Trigger: Test design asks Traffic observation for the exchanges it keeps, through its open host service.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListObservedExchanges` (`Foundry.Application.Traffic`) | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | list of `ObservedExchange` | `Method`, `Path: text`, `Query: optional text`, `Status: number`, `RequestHeaders`, `ResponseHeaders: map of text`, `RequestBody`, `ResponseBody: optional text`, `Service`, `Host: optional text` (its flow, [Flow binding](../flow-binding/README.md)), `Caller: optional text` (the service that called it, FR-303) |

Rules: only the exchanges within the retention, in the order received; plain records, no type of `Foundry.Domain.Traffic` (§11 Isolation: only the caller's team space).

## List the candidates of each API

Trigger: the person opens the Sources screen (zone 3, « Candidates from traffic »).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListTrafficCandidates` (`Foundry.Application.Design`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Query | `ListObservedExchanges` (Traffic observation), `ListTeamContracts` (Test design) | as above; [contract audit](../contract-audit/README.md) § Collect the contracts of a team space |
| Outcome | Read Model | `TrafficCandidateList` | `Apis: list of ApiTrafficCandidates` (`Api: ApiIdentity`, `Source: microcks or git`, `Contract`, `Examples: ExampleSet`), `Unreached: list of text` |

Rules:

- An exchange of a flow bound to an API ([Flow binding](../flow-binding/README.md), E2.4) is matched only against that API's contract; a call of an imported HAR file is matched against every contract, as follows. An exchange no rule binds is matched against none until a person binds it: its paths may match several contracts.
- An exchange matches the operation whose method and path template it fits: segment by segment, a `{name}` takes one non-empty segment, URL-decoded. When several fit, the one with the fewest parameters wins (`/pastry/today` before `/pastry/{name}`).
- Each class of the exchanges that match becomes one example of the technique `traffic` (« Observed traffic »), named `traffic-1`, `traffic-2`… per API in the order received: its path parameters and query as observed, its request body when there is one, its response status and body (JSON when the content type says so, else text). The request headers are never copied (the authorization the sender left, among others).
- An incomplete exchange gives an example noted `IncompleteExchange` on its response body.
- Ownership ([API ownership](../api-ownership/README.md)): every API some call matches is listed, whichever team owns it, with its owner, but an API private to another team ([visibility](../api-visibility/README.md#hide-a-private-api-from-the-other-teams)). Only the team that owns it proposes its candidates; an API without owner (no repository, or one bound to no team) is in no list of the traffic; another team's API is shown, never proposed. An API read from the team's bound repository is read from there first. An API with no candidate is not listed; a contract Foundry cannot read is left out.
- The calls of an operation that fall in the same case give one candidate, which says how many calls it stands for ([Traffic deduplication](../traffic-deduplication/README.md), E2.16); a contract receives at most 100 candidates, one per class, the first classes to appear (`ObservedCalls.CANDIDATE_LIMIT`).
- Paths and queries are percent-decoded leniently: a bad escape (`%zz`, `50%`, a trailing `%`) or bytes that are not UTF-8 are kept as observed, a `+` is itself in a path and a space in a query. Header names are lower-cased.

## Open the candidates of an API for review

Trigger: the person clicks « Open candidates » on one API (zone 3).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProposeTrafficExamples` (`Foundry.Application.Design`) | `ProposalId`, `TeamSpaceId`, `Api: ApiIdentity` |
| Reads | Query | `ListTrafficCandidates` | as above |
| State change | Domain Event | `ProposalSubmitted` (Proposal and decision, through `SubmitProposal`) | the examples file of the API, one review item per candidate, the contract |
| Outcome | Read Model | the proposal under review | the Review screen |

Refusals: `TrafficCandidatesNotFound`: traffic gave the API no candidate, HTTP 404. `ApiOwnedByAnotherTeam`: the API belongs to another team ([API ownership](../api-ownership/README.md)), HTTP 403; the Sources screen shows « belongs to <team> » and disables « Open candidates » for it.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Receive an OTLP export | #34 AC-01 (traces received), error case (unknown token); #86 AC-01 (gRPC, HTTP/protobuf and HTTP/JSON give one exchange), AC-02 (a full queue answers a retry), AC-03 (reception switched off) |
| Keep the exports of the queue | #34 AC-01, AC-02 (non-HTTP spans ignored), AC-03 (body attribute alias); #86 AC-02 (nothing lost once the queue is emptied); #553 AC-01 (the caller named by its client span), AC-02 (by its `Foundry-Caller` header), AC-03 (no caller guessed from an address) |
| Bounds of the receiver | #34 untrusted input; #86 untrusted gRPC and JSON input, AC-03 (the observed application's response times unchanged) |
| Read the traffic listener of a team space | #34 AC-01, AC-02, AC-03 (zone 3 of the Sources mock-up); #86 AC-01 (three protocols received), AC-03 (switched off) |
| List the exchanges of a team space | #34 AC-01, retention |
| List the candidates of each API | #34 AC-04 |
| Open the candidates of an API for review | #34 AC-04, API ownership (Sebastien 2026-12-03: another team's API is shown, never proposed; an API without owner by nobody) |
