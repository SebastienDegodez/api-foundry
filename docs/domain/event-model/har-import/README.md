# HAR import

A person of a team drops a HAR file their browser recorded on the Sources screen, so that the team gives Foundry traffic even when its application is not instrumented (E2.17). The calls of the HAR to the hosts the team space's contracts are served at become exchanges of the same model as an OTLP export, kept in the same log for the same retention (E2.2, H3), so that the candidate examples and their proposal work unchanged ([Traffic reception](../traffic-reception/README.md)). The calls to other hosts are ignored and counted. A HAR carrying a credential its author did not mask is refused whole, naming the header to mask: nothing of it is kept.

Contexts: [Traffic observation](../traffic.md) (the import, the exchanges), [Test design](../design.md) (the hosts of the contracts). Tactical design: [traffic.md](../../../architecture/traffic.md), [design.md](../../../architecture/design.md). PRD: E2.17, E2.2, E2.3, H3, §11 Données and Innocuité, §19 (Sources, zone 3).

```mermaid
timeline
  title HAR import
  section Command
    ImportHarFile : « Import », a HAR file, the caller's team space
  section Query
    ListServedHosts : Test design, the hosts the contracts of the team space are served at
  section Event
    TrafficReceived : the exchanges of the HAR within those hosts, kept per team space
  section Read Model
    HarImportReport : zone 3, exchanges added, calls ignored, incomplete
```

## Import a HAR file

Trigger: the person chooses a `.har` file (JSON, or gzip-compressed) in zone 3 of the Sources screen and clicks « Import »; the page posts it to `POST /api/traffic/har`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ImportHarFile` (`application.traffic.command`) | `TeamSpaceId` (the caller's), `File: stream` (bounded, inflated as it is read when gzip) |
| Reads | Port | `RecordingReader` (`HarRecordings`), `ApiHosts` (through `ListServedHosts`, Test design), `TeamTrafficSettings`, `TrafficClock` | the calls of the HAR; the hosts of the contracts; the retention |
| State change | Domain Event | `TrafficReceived` (a `ReceivedTraffic` appended to the `ExchangeLog`) | `ReceivedAt: time`, `Reception` (`Exchanges`, no ignored span) |
| Outcome | Read Model | `HarImportReport` | `Exchanges: count`, `Ignored: count`, `Incomplete: count` |

Rules:

- A HAR entry is a call when its request carries a method and an absolute `http` or `https` URL and its response a status from 100 to 599; any other entry (a request the browser cancelled, status 0) is ignored and counted (E2.17).
- A call becomes an exchange of the same model as an OTLP span gives (E2.2): its method, the path and query of its URL as recorded, its status, its request and response headers (names lower-cased, a header repeated joined by `, `, HTTP/2 pseudo-headers such as `:authority` left out), its request body (`postData.text`) and response body (`content.text`, decoded first when its `encoding` is `base64`). A body that is not UTF-8 text once decoded, or longer than `foundry.har.max-body-characters` (256 Ki characters), is left out: its exchange is incomplete when it is the response's. The `cookies` and `queryString` arrays of the HAR are never read: the URL and the headers carry what an exchange needs.
- Scope: only the calls to a host the contracts of the team space are served at are kept (`ServedHosts`): the hosts of the `servers` of every contract `ListTeamContracts` gives the team space, at the document's root, its paths and its operations, a server variable taking its default; compared without case and without port. Every other call is ignored and counted (E2.17). A contract that declares no server, or a relative one, gives no host; a source that does not answer gives none either.
- Credentials (§11 Données): the headers `authorization`, `proxy-authorization`, `cookie`, `set-cookie`, `x-api-key`, `x-auth-token` and `x-foundry-token` carry credentials. One of them, in any entry, request or response, whose value is not masked refuses the whole file with `HarCarriesCredentials`, naming each such header: nothing of it is kept, and the page asks the person to mask it before exporting again. A value is masked when it is empty, a scheme word alone (`Bearer`), or, after an optional scheme word (`Bearer `, letters, digits and `-`), made only of `*`, `•`, `x`, `X`, `#` or `.`, or one of the words `redacted`, `masked`, `hidden`, `removed`, `filtered` (any case, in brackets or not). A masked credential header is dropped before the exchange is kept: no credential reaches the log, a candidate or a log line.
- The import appends one reception to the team space's log, its exchanges only, read at the time of the import, and then forgets what the retention no longer keeps, as an OTLP export does (H3); a HAR whose calls all fall outside the scope appends nothing. The reception switch of `.foundry/config.yaml` (`traffic.enabled`) does not apply: it keeps a Collector's exports off a team space (E2.5), and an import is a person's own act.

## Bounds of the import

Untrusted input (E2.17, §11 Innocuité), sized for the chart's 512 MiB pod:

- The file is read into memory up to `foundry.har.max-file-size` (8 MiB), 413 beyond; an empty body is 400. A file starting with the gzip signature is inflated as it is read, at most `foundry.har.max-inflated-size` (32 MiB) and `foundry.har.max-inflation-ratio` (32) times its size, at least 1 MiB, 413 beyond: a decompression bomb is refused before it fills the memory.
- At most `foundry.har.concurrent-imports` (2) imports run at once on a replica, 429 with `Retry-After: 1` beyond.
- The JSON is walked token by token, its nesting at most 32 deep and a string no longer than the file; each entry is read alone, and at most `foundry.har.max-entries` (2 000) entries, 413 beyond. A base64 body whose decoded length would pass the body bound is left out before it is decoded.
- Never a 500 on what a person sent; the file's content is never written to a log, and a refusal's message never quotes it.

Refusals (none keeps anything of the file):

| Refusal | When | HTTP |
| --- | --- | --- |
| `HarCarriesCredentials` | a credential header with a value not masked | 422, the headers named |
| `RecordingNotReadable` | not JSON, not a HAR (`log.entries`), nested too deep, a gzip stream broken | 400 |
| `RecordingTooLarge` | more entries than the bound | 413 |
| (entry point) | no file; a file, or its inflated content, larger than the bound; too many imports at once | 400, 413, 429 |

Observed: `Exchanges`, `Ignored`, `Incomplete` per import.

## Read the hosts of the contracts of a team space

Trigger: `ImportHarFile`, through its port `ApiHosts`, which the composition root wires to Test design's open host service.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListServedHosts` (`application.design.api`) | `TeamSpaceId` |
| Reads | Query, Port | `ListTeamContracts`; `ContractServers` (`OpenApiServerHosts`) | the contracts of the team space; the hosts their servers name |
| Outcome | Read Model | `ServedHostNames` | `Hosts: list of text`, lower-case, sorted, without duplicates |

Rules: every contract the team space sees, whichever team owns its API: the scope only decides what traffic is kept; who may propose its candidates stays the [API ownership](../api-ownership/README.md) rule of the candidates.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Import a HAR file | #35 AC-01 (18 calls to the API Pastry host added), AC-02 (6 calls to another host ignored and counted), AC-03 (an authorization header refuses the file, the header named) |
| Bounds of the import | #35 untrusted input (sizes, entries, bodies, base64, nesting, decompression bombs, never 500) |
| Read the hosts of the contracts of a team space | #35 AC-01, AC-02 (the hosts of the contracts of the team space) |
