# Tactical design — Traffic observation

Context: Traffic observation (`traffic`, Supporting). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/traffic.md](../domain/event-model/traffic.md), an index of the features (one folder each).

Traffic observation turns what a team's OpenTelemetry Collector exports into exchanges Foundry keeps for the team space the export's token designates (E2.1, E2.2, E2.7), for its retention (H3), and hands them to Test design, which makes candidate examples of them (E2.3). Deduplication (E2.16), binding a flow to its contract (E2.4), path templates (E2.8) and HAR (E2.17) extend this context later.

It holds **no aggregate**: a reception is a fact appended to a log, with no invariant across receptions. Retention forgets the oldest; nothing is ever changed in place.

## Value objects

Immutable records, equal by value, validated in their constructor (CONTRIBUTING.md § Where code belongs). Package `domain.traffic`.

| Value object | Holds | Rule it guards | PRD |
| --- | --- | --- | --- |
| `Span`, `SpanKind`, `SpanAttributes` | one span as the OTLP anti-corruption layer reads it: its kind and its attributes as text | `exchange(BodyAttributes)`: an `Exchange` only for a `SERVER` span with `http.request.method`, `url.path` and `http.response.status_code` (100–599); a blank attribute reads as absent. | E2.2 |
| `Spans` | the spans of one export, a first-class collection | `receive(BodyAttributes)` → `Reception`: the exchanges, the other spans counted as ignored. | E2.2 |
| `AttributeNames`, `BodyAttributes` | the attribute names a body is read from, request and response | The standard names first (`http.request.body.content`, `http.response.body.content`), then the team's aliases, without duplicates. | E2.2 |
| `Exchange` (`ExchangeRequest`, `ExchangeResponse`, `RequestLine`, `HttpMethod`, `RequestTarget`, `StatusCode`, `HttpMessage`, `Headers`, `MessageBody`) | one HTTP call: its method, path and query, its status, the headers and body of each side | `complete()`: its response carries a body. Header names lower-cased, sorted; two that differ only by case keep the first in name order. | E2.2, E2.3 |
| `Exchanges`, `IgnoredSpans`, `Reception` | what one export gave | Counts its exchanges and incomplete ones. | E2.1, E2.2 |
| `ReceivedTraffic`, `TrafficHistory` | a `Reception` and the time it was received; the receptions a team space keeps | `keptSince(time)`: only what the retention keeps; the last reception's time. | E2.1, H3 |
| `RetentionPeriod` | a number of days | From 1; 7 days by default (`RetentionPeriodInvalid`). | H3 |
| `TrafficSettings` | the `BodyAttributes` and `RetentionPeriod` of a team space | Standard names and 7 days when the team declares nothing. | E2.2, H3 |
| `TrafficToken` | an export token | At least 16 characters, no whitespace (`TrafficTokenInvalid`); written only masked: Foundry's prefix `fdy_` when it has it, `••••••••` and its last four (`fdy_••••••••3f2a`), its `toString` too. | E2.7 |

## Use cases

| Use case | Kind | Package | Calls | PRD |
| --- | --- | --- | --- | --- |
| `IngestTraces` | Command, answers a `ReceptionReport` | `application.traffic.command` | `TrafficTokens` (before the payload is read), `TraceReader`, `TeamTrafficSettings`, `TrafficClock`, `ExchangeLog` (append, then forget past the retention) | E2.1, E2.2, E2.7 |
| `SummarizeTrafficReception` | Query, Read Model `TrafficReceptionSummary` | `application.traffic.query` | `ExchangeLog`, `TeamTrafficSettings`, `TrafficTokens`, `TrafficClock` | E2.1, E2.7 |
| `ForgetExpiredTraffic` | Command | `application.traffic.command` | `ExchangeLog` (each team space it keeps), `TeamTrafficSettings`, `TrafficClock`; run every ten minutes by the receiver | H3 |
| `ListObservedExchanges` | Query (published to Test design), Read Model list of `ObservedExchange` (plain records) | `application.traffic.api` | `ExchangeLog`, `TeamTrafficSettings`, `TrafficClock` | E2.3 |

## Gateways

| Port | Implementation | Does |
| --- | --- | --- |
| `TraceReader` | `infrastructure.otlp.OtlpProtobufTraces` | The anti-corruption layer of OTLP: an `ExportTraceServiceRequest` (classes generated from the vendored `.proto` files of OTLP v1.5.0) walked field by field from a stream as it is read, never held whole as bytes nor as protocol objects, into `Span` values, a nested array or key-value list skipped unread; a group or anything else is `TracesNotReadable`, more spans or attributes (array elements included) than its bytes allow `TracesTooLarge` (413). No protobuf type leaves it. |
| `TrafficTokens` | `infrastructure.teamspace.ConfiguredTrafficTokens` | The tokens an administrator issued, one `team-space=token` per line in the file `foundry.traffic.tokens-path` (a Kubernetes Secret); compared in constant time. No file, no token: every export is refused (deny by default). |
| `TeamTrafficSettings` | `infrastructure.filesystem.FileSystemTeamFolder` | The key `traffic` of `.foundry/config.yaml`: `bodyAliases.request`, `bodyAliases.response`, `retentionDays`. |
| `ExchangeLog` | `infrastructure.persistence.traffic.InMemoryExchangeLog` | The receptions of each team space in the replica's memory, at most `foundry.traffic.receptions-per-team-space` receptions and `foundry.traffic.characters-per-team-space` characters of exchanges (512 more per exchange for the objects holding it), all team spaces at most `foundry.traffic.characters-all-team-spaces`, the oldest reception forgotten first, of the team space then of the replica; the team spaces it keeps traffic for. |
| `TrafficClock` | `infrastructure.clock.SystemTrafficClock` | The time of a reception. |

The receiver itself is an entry point (`app.traffic.OtlpReceiver`): its own Vert.x HTTP server on port 4318, apart from the web page and its sign-in, which bounds what it reads before `IngestTraces` runs: its connections (`OtlpConnections` and `ConnectionCount`: in all, per remote address, and the time to a request's headers) and the exports it reads at once (`OtlpSlots`: in all, and half of them for one team space) ([ARCHITECTURE.md](../../ARCHITECTURE.md) § OTLP receiver).

## Refusals

| Refusal | Raised by | Answer |
| --- | --- | --- |
| `TrafficTokenRefused` | `IngestTraces`, when no team space has the token | HTTP 401; the token is never written back. |
| `TracesNotReadable` | `TraceReader` | HTTP 400. |
| `RetentionPeriodInvalid` | `RetentionPeriod` | Under one day. The gateway never builds one: a `retentionDays` of `.foundry/config.yaml` that is not a whole number from 1 reads as the default, 7 days. |
| `TrafficTokenInvalid` | `TrafficToken` | An export presenting one is refused as `TrafficTokenRefused`; a tokens file holding one stops Foundry at start-up, its message never writing the token. |
