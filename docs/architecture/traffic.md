# Tactical design — Traffic observation

Context: Traffic observation (`traffic`, Supporting). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/traffic.md](../domain/event-model/traffic.md), an index of the features (one folder each).

Traffic observation turns what a team's OpenTelemetry Collector exports, in gRPC, HTTP/protobuf or HTTP/JSON, into exchanges Foundry keeps for the team space the export's token designates (E2.1, E2.2, E2.7), for its retention (H3), and hands them to Test design, which makes candidate examples of them (E2.3). A bounded queue of spans stands between the reception and the keeping, so that a sender is answered as soon as its export is read and told to retry when the queue is full (E2.1, §11 Scalabilité); a team space can switch its reception off, without effect on the observed application (E2.5, §11 Innocuité). A HAR file a browser recorded is a second source of the same exchanges (E2.17): its calls to the hosts the team space's contracts are served at are kept like an export's, a credential its author did not mask refusing the whole file. Deduplication (E2.16), binding a flow to its contract (E2.4) and path templates (E2.8) extend this context later.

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
| `SpanCount` | a number of spans, from 0 | Added, taken away, halved; whether it stays within a bound. | E2.1, §11 Scalabilité |
| `QueueCapacity` | the `SpanCount` the queue between reception and keeping holds at most | `admits(all, team, arriving)`: an empty queue takes any one export, however large; otherwise an export enters when its spans fit under the capacity with those queued in all, and under half of it with those its team space queued, its first export too. | E2.1, §11 Scalabilité, §11 Isolation |
| `ReceptionSwitch` | `ON` or `OFF`, from `traffic.enabled` of `.foundry/config.yaml` | `receives()`: a switched-off team space receives nothing. | E2.5 |
| `HostName`, `ServedHosts` | the host a recorded call reached, lower-case and without port; the hosts the contracts of a team space are served at | `serves(host)`: a call is in scope only when its host is one of them. | E2.17 |
| `RecordedCall`, `Recording`, `IgnoredEntries` | one HAR entry read as a call (its `HostName` and its `Exchange`); the calls of one HAR and the entries that were no HTTP call | `exposedCredentials()`: the credential headers whose value is not masked, in any call; `within(ServedHosts)` → `RecordingImport`: the calls in scope as exchanges without their credential headers, the others ignored. | E2.17, §11 Données |
| `RecordingImport`, `ExposedCredentials` | what one HAR gives the log: its `Exchanges` and its `IgnoredEntries`; the names of the credential headers not masked, sorted | `reception()`: the exchanges as a `Reception` of no ignored span, the same model as an export. | E2.17 |
| `CredentialHeader` (on `Headers`, `HttpMessage`, `Exchange`) | which headers carry a credential and when a value is masked | `authorization`, `proxy-authorization`, `cookie`, `set-cookie`, `x-api-key`, `x-auth-token`, `x-foundry-token`; masked: empty, a scheme word alone, or after an optional scheme word only `*`, `•`, `x`, `X`, `#`, `.`, or a word such as `redacted`. `withoutCredentials()` drops them. | §11 Données, E2.17 |
| `TrafficToken` | an export token | At least 16 characters, no whitespace (`TrafficTokenInvalid`); written only masked: Foundry's prefix `fdy_` when it has it, `••••••••` and its last four (`fdy_••••••••3f2a`), its `toString` too. | E2.7 |

## Use cases

| Use case | Kind | Package | Calls | PRD |
| --- | --- | --- | --- | --- |
| `IngestTraces` | Command, answers the `QueuedTraces` it queued | `application.traffic.command` | `TrafficTokens` (before the payload is read), `TeamTrafficSettings` (the reception switch, before the payload is parsed), `TraceReader` (in the export's `TraceEncoding`), `TrafficQueue` | E2.1, E2.5, E2.7 |
| `KeepQueuedTraces` | Command, answers the `KeptTraces` (the `QueuedTraces` and its `ReceptionReport`), none when the queue is empty | `application.traffic.command` | `TrafficQueue` (the oldest export), `TeamTrafficSettings`, `TrafficClock`, `ExchangeLog` (append, then forget past the retention); run by the receiver once per export it queued | E2.1, E2.2, E2.7, §11 Scalabilité |
| `SummarizeTrafficReception` | Query, Read Model `TrafficReceptionSummary` | `application.traffic.query` | `ExchangeLog`, `TeamTrafficSettings`, `TrafficTokens`, `TrafficClock` | E2.1, E2.7 |
| `ForgetExpiredTraffic` | Command | `application.traffic.command` | `ExchangeLog` (each team space it keeps), `TeamTrafficSettings`, `TrafficClock`; run every ten minutes by the receiver | H3 |
| `ImportHarFile` | Command, answers the `HarImportReport` (exchanges, ignored, incomplete) | `application.traffic.command` | `RecordingReader`, `ApiHosts` (the composition root wires it to `ListServedHosts` of Test design), `TeamTrafficSettings` (the retention), `TrafficClock`, `ExchangeLog` (append, then forget past the retention) | E2.17, E2.2, H3, §11 Données |
| `ListObservedExchanges` | Query (published to Test design), Read Model list of `ObservedExchange` (plain records) | `application.traffic.api` | `ExchangeLog`, `TeamTrafficSettings`, `TrafficClock` | E2.3 |

## Gateways

| Port | Implementation | Does |
| --- | --- | --- |
| `TraceReader` | `infrastructure.otlp.OtlpTraces`, which reads `PROTOBUF` with `OtlpProtobufTraces` and `JSON` with `OtlpJsonTraces` | The anti-corruption layer of OTLP, one reader per encoding, the same `Span` values out of both. `OtlpJsonTraces` walks the JSON encoding of OTLP (keys in lowerCamelCase, a kind as its number or its name, an `intValue` as a string or a number) token by token with Jackson's streaming parser, an unknown field skipped, nesting at most 32 deep, under the same bounds of spans and attributes per byte read as the protobuf walker. `OtlpProtobufTraces`: an `ExportTraceServiceRequest` (classes generated from the vendored `.proto` files of OTLP v1.5.0) walked field by field from a stream as it is read, never held whole as bytes nor as protocol objects, into `Span` values, a nested array or key-value list skipped unread; a group or anything else is `TracesNotReadable`, more spans or attributes (array elements included) than its bytes allow `TracesTooLarge` (413). No protobuf type leaves it. |
| `TrafficQueue` | `infrastructure.persistence.traffic.InMemoryTrafficQueue` | The exports read and not kept yet, first in first out, in the replica's memory, at most `foundry.traffic.queue-spans` spans (8 192), admitted by `QueueCapacity`. |
| `TrafficTokens` | `infrastructure.teamspace.ConfiguredTrafficTokens` | The tokens an administrator issued, one `team-space=token` per line in the file `foundry.traffic.tokens-path` (a Kubernetes Secret); compared in constant time. No file, no token: every export is refused (deny by default). |
| `TeamTrafficSettings` | `infrastructure.filesystem.FileSystemTeamFolder` | The key `traffic` of `.foundry/config.yaml`: `bodyAliases.request`, `bodyAliases.response`, `retentionDays`, and `enabled` (the reception switch: `false` switches it off, anything else leaves it on). |
| `ExchangeLog` | `infrastructure.persistence.traffic.InMemoryExchangeLog` | The receptions of each team space in the replica's memory, at most `foundry.traffic.receptions-per-team-space` receptions and `foundry.traffic.characters-per-team-space` characters of exchanges (512 more per exchange for the objects holding it), all team spaces at most `foundry.traffic.characters-all-team-spaces`, the oldest reception forgotten first, of the team space then of the replica; the team spaces it keeps traffic for. |
| `RecordingReader` | `infrastructure.har.HarRecordings` | The anti-corruption layer of HAR 1.2: walks the file with Jackson's streaming parser (nesting at most 32, a string at most the file's size), reads each entry of `log.entries` alone, at most `foundry.har.max-entries`, into a `RecordedCall`; a body base64-decoded and kept only when UTF-8 and within `foundry.har.max-body-characters`, its decoded length checked before it is decoded. `RecordingNotReadable` for what is not a HAR, `RecordingTooLarge` beyond the entries. |
| `ApiHosts` | the composition root, through `ListServedHosts` (Test design) | The hosts the contracts of a team space are served at, as `ServedHosts`. |
| `TrafficClock` | `infrastructure.clock.SystemTrafficClock` | The time of a reception. |

The receiver itself is an entry point (`app.traffic.OtlpReceiver`): two Vert.x servers of its own, apart from the web page and its sign-in, HTTP/1.1 on port 4318 (`POST /v1/traces`, protobuf or JSON) and HTTP/2 without TLS on port 4317 (the gRPC method `opentelemetry.proto.collector.trace.v1.TraceService/Export`, its one message framed by `OtlpGrpc`), which bound what they read before `IngestTraces` runs with the same limits: their connections together (`OtlpConnections` and `ConnectionCount`: in all, per remote address, and the time to a request's headers) and the exports they read at once (`OtlpSlots`: in all, and half of them for one team space), an export's bytes reserved until its spans are kept. It answers as soon as `IngestTraces` queued the export, then runs `KeepQueuedTraces` off the event loop; the queue lives in the replica's memory, so an export answered 200 and still queued is lost when the replica stops, and one whose keeping fails (its team's `.foundry/config.yaml` unreadable) is logged and lost, as a Collector's own queue loses what it held when it stops ([ARCHITECTURE.md](../../ARCHITECTURE.md) § OTLP receiver).

The HAR import is another entry point (`app.traffic.HarImportResource`, `POST /api/traffic/har`, signed in like the web page): it reads the file up to `foundry.har.max-file-size`, inflates a gzip file within `foundry.har.max-inflated-size` and `max-inflation-ratio` with the OTLP receiver's bounded stream, runs at most `foundry.har.concurrent-imports` imports at once, then `ImportHarFile` ([HAR import](../domain/event-model/har-import/README.md)).

## Refusals

| Refusal | Raised by | Answer |
| --- | --- | --- |
| `TrafficTokenRefused` | `IngestTraces`, when no team space has the token | HTTP 401, gRPC `UNAUTHENTICATED`; the token is never written back. |
| `TracesNotReadable` | `TraceReader` | HTTP 400; gRPC `INVALID_ARGUMENT`. |
| `TrafficQueueFull` | `IngestTraces`, when `QueueCapacity` does not admit the export | HTTP 429 with `Retry-After: 1`; gRPC `UNAVAILABLE` with a `RetryInfo` of 1 s. A Collector retries; nothing of the export is kept. |
| `TrafficReceptionSwitchedOff` | `IngestTraces`, when the team space switched its reception off | HTTP 503 with `Retry-After: 3600`; gRPC `UNAVAILABLE` with a `RetryInfo` of 3 600 s, past a Collector's 300 s of retries by default, so that it drops the export rather than resend it. |
| `RetentionPeriodInvalid` | `RetentionPeriod` | Under one day. The gateway never builds one: a `retentionDays` of `.foundry/config.yaml` that is not a whole number from 1 reads as the default, 7 days. |
| `HarCarriesCredentials` | `ImportHarFile`, when a credential header of the HAR is not masked | HTTP 422, its message naming each header to mask; nothing of the file is kept. |
| `RecordingNotReadable` | `RecordingReader` | HTTP 400. |
| `RecordingTooLarge` | `RecordingReader`, beyond `foundry.har.max-entries` | HTTP 413. |
| `TrafficTokenInvalid` | `TrafficToken` | An export presenting one is refused as `TrafficTokenRefused`; a tokens file holding one stops Foundry at start-up, its message never writing the token. |
