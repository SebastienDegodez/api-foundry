# HAR import

A person of a team drops a HAR file their browser recorded on the Sources screen, so that the team gives Foundry traffic even when its application is not instrumented (E2.17). The calls of the HAR to the hosts the team space's contracts are served at become exchanges of the same model as an OTLP export, kept in the same log for the same retention (E2.2, H3), so that the candidate examples and their proposal work unchanged ([Traffic reception](../traffic-reception/README.md)). The calls to other hosts are ignored and counted. A HAR carrying a credential its author did not mask, in a header or in its URL, is refused whole, naming the header or the query parameter to mask: nothing of it is kept.

Contexts: [Traffic observation](../traffic.md) (the import, the exchanges), [Test design](../design.md) (the hosts of the contracts). Tactical design: [traffic.md](../../../architecture/traffic.md), [design.md](../../../architecture/design.md). PRD: E2.17, E2.2, E2.3, H3, §11 Données and Innocuité, §19 (Sources, zone 3).

```mermaid
timeline
  title HAR import
  section Command
    ImportHarFile : « Import », a HAR file, the caller's team space
  section Query
    IDesignServedHosts : Test design, the hosts the contracts of the team space are served at
  section Event
    TrafficReceived : the exchanges of the HAR within those hosts, kept per team space
  section Read Model
    HarImportReport : zone 3, exchanges added, calls ignored, incomplete
```

## Import a HAR file

Trigger: the person chooses a `.har` file (JSON, or gzip-compressed) in zone 3 of the Sources screen and clicks « Import »; the page posts it to `POST /api/traffic/har`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ImportHarFile` (`Foundry.Application.Traffic`) | `TeamSpaceId` (the caller's), `File: stream` (bounded, inflated as it is read when gzip) |
| Reads | Port | `IRecordingReaderGateway` (`HarRecordings`), `IHarImportSources` (through `IDesignServedHosts`, Test design), `ITrafficSettings`, `TimeProvider` | the calls of the HAR; the hosts of the contracts; the retention |
| State change | Domain Event | `TrafficReceived` (a `ReceivedTraffic` appended to the `IExchangeLog`) | `ReceivedAt: time`, `Reception` (`Exchanges`, no ignored span) |
| Outcome | Read Model | `HarImportReport` | `Exchanges: count`, `Ignored: count`, `Incomplete: count` |

Rules:

- A HAR entry is a call when its request carries a method and an absolute `http` or `https` URL and its response a status from 100 to 599; any other entry (a request the browser cancelled, status 0) is ignored and counted (E2.17).
- A call becomes an exchange of the same model as an OTLP span gives (E2.2): its method, the path and query of its URL as recorded (its credential query parameters dropped, see below), its status, its request and response headers (names lower-cased, a header repeated joined by `, `, HTTP/2 pseudo-headers such as `:authority` left out), its request body (`postData.text`) and response body (`content.text`, decoded first when its `encoding` is `base64`). A body that is not UTF-8 text once decoded, or longer than `foundry.har.max-body-characters` (256 Ki characters), is left out: its exchange is incomplete when it is the response's. The `cookies` and `queryString` arrays of the HAR are never read: the URL and the headers carry what an exchange needs.
- Scope: only the calls to a host the contracts of the team space are served at are kept (`ServedHosts`): the hosts of the `servers` of every contract `ITeamContractSources` gives the team space (never one of an API private to another team), at the document's root, its paths and its operations, a server variable taking its default; compared without case and without port. Every other call is ignored and counted (E2.17). A contract that declares no server, or a relative one, gives no host; A source of contracts that does not answer (Microcks, the team's repository) refuses the import with `ContractSourcesUnreachable` (503, `Retry-After: 30`) rather than ignore every call: nothing of the file is kept, and the person imports it again in a moment.
- Credentials (§11 Données): the headers `authorization`, `proxy-authorization`, `cookie`, `set-cookie`, `x-api-key`, `api-key`, `x-auth-token`, `x-foundry-token`, `x-csrf-token`, `x-amz-security-token`, `ocp-apim-subscription-key` and `x-goog-api-key`, and the query parameters `access_token`, `api_key`, `apikey`, `X-Amz-Signature`, `X-Amz-Credential` and `X-Amz-Security-Token`, with those the team space's contracts declare as an `apiKey` security scheme `in: query` (names compared without case, once percent-decoded), carry credentials. A name as common as `code`, `key`, `token`, `sig` or `signature` is not one unless a contract declares it: browsers never mask a query, so `?code=FR` must not refuse a file its author cannot sanitize. One of them, in any entry, request or response, whose value is not masked refuses the whole file with `HarCarriesCredentials`, naming each such header and query parameter: nothing of it is kept, and the page asks the person to mask it before exporting again. A value is masked when it is empty, a scheme word alone (`Bearer`), or, after an optional scheme word (`Bearer `, letters, digits and `-`), made only of `*`, `•`, `x`, `X`, `#` or `.`, or one of the words `redacted`, `masked`, `hidden`, `removed`, `filtered` (any case, in brackets or not); a header repeated in the entry is masked only when each of its values is. A masked credential header or query parameter is dropped before the exchange is kept: Foundry keeps none of these in the log, a candidate or a log line. The lists are a floor, not a proof: a credential under another name (a custom header, a token in a body) is not recognised, which is why the page asks the person to export a sanitized HAR.
- The import appends one reception to the team space's log, its exchanges only, read at the time of the import, and then forgets what the retention no longer keeps, as an OTLP export does (H3); a HAR whose calls all fall outside the scope appends nothing. The reception switch of `.foundry/config.yaml` (`traffic.enabled`) does not apply: it keeps a Collector's exports off a team space (E2.5), and an import is a person's own act.

## Bounds of the import

Untrusted input (E2.17, §11 Innocuité), sized for the chart's 512 MiB pod:

- The file is read into memory up to `foundry.har.max-file-size` (8 MiB), 413 beyond; an empty body is 400. A file starting with the gzip signature is inflated as it is read, at most `foundry.har.max-inflated-size` (32 MiB) and `foundry.har.max-inflation-ratio` (32) times its size, at least 1 MiB, 413 beyond: a decompression bomb is refused before it fills the memory.
- At most `foundry.har.concurrent-imports` (2) imports run at once on a replica, 429 with `Retry-After: 1` beyond.
- The JSON is walked token by token and never held as a tree: of each entry only `request.method`, `request.url`, `request.headers`, `request.postData.text`, `response.status`, `response.headers` and `response.content.text` and `encoding` are read, every other field (timings, cache, `cookies`, `queryString`, a field Foundry does not know) skipped unread. Nesting at most 32 deep; at most 4 Mi characters in one value and 8 000 000 JSON tokens in the file, 413 beyond (`HarValueTooLong`, `HarTooManyTokens`); a field Foundry reads, named twice in one object (two `headers` of one request, two `log`), refuses the file, 400 (`HarFieldRepeated`, naming the field), so that no file passes a bound by repeating a key; at most 512 headers per request or response, the next ones skipped, and at most 4 Mi characters of names and values in all, 413 beyond; a repeated header's values are collected and joined once; at most `foundry.har.max-entries` (2 000) entries, 413 beyond. A body longer than the body bound is left out, its exchange kept; a base64 body whose decoded length would pass the bound is left out before it is decoded.
- Never a 500 on what a person sent; the file's content is never written to a log, and a refusal's message never quotes it.

Refusals (none keeps anything of the file):

| Refusal | When | HTTP |
| --- | --- | --- |
| `HarCarriesCredentials` | a credential header or query parameter with a value not masked | 422, the headers and query parameters named |
| `TrafficChangeMissing`, `NotATeamSpaceMember` | a reader of the team space, or someone outside it, drops the file ([roles](../space-roles/README.md)); checked before the file is read | 403 |
| `RecordingNotReadable` | not JSON, not a HAR (`log.entries`), nested too deep, a gzip stream broken | 400 |
| `RecordingFieldRepeated` | a field Foundry reads named twice in one object | 400, the field named |
| `RecordingTooLarge` | more entries, a longer value, more header characters in a message or more JSON tokens than the bounds | 413, the bound named |
| `ContractSourcesUnreachable` | Microcks or the team's repository did not answer while reading the hosts | 503, `Retry-After: 30`, the source named |
| (entry point) | no file; a file, or its inflated content, larger than the bound; too many imports at once | 400, 413, 429 |

Observed: `Exchanges`, `Ignored`, `Incomplete` per import.

## Read the hosts of the contracts of a team space

Trigger: `ImportHarFile`, through its port `IHarImportSources`, which the composition root wires to Test design's open host service.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `IDesignServedHosts` (`Foundry.Application.Design.Published`, implemented by `ServedHostsOfDesign`) | `TeamSpaceId` |
| Reads | Query, Port | `TeamContractSources` (`ITeamContractSources`, Test design); `IContractServers` (`OpenApiServerHosts`) | the contracts of the team space; the hosts their servers name |
| Outcome | Read Model | `PublishedServedHosts` | `Hosts: list of text`, lower-case, sorted, without duplicates; `Unreached: list of text`, the sources that did not answer (`microcks`, `git`); `QueryKeys: list of text`, the `name` of each `apiKey` security scheme `in: query` the contracts declare, lower-case, sorted |

Rules: every contract the team space sees, whichever team owns its API: the scope only decides what traffic is kept; who may propose its candidates stays the [API ownership](../api-ownership/README.md) rule of the candidates, so a HAR of another team's API gives candidates shown with their owner, and their proposal is refused (`ApiOwnedByAnotherTeam`, 403). The query names the sources it could not read rather than refuse; the composition root turns them into `ContractSourcesUnreachable` for the import.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Import a HAR file | #35 AC-01 (18 calls to the API Pastry host added), AC-02 (6 calls to another host ignored and counted), AC-03 (an authorization header or an API key in the URL refuses the file, the header or parameter named) |
| Bounds of the import | #35 untrusted input (sizes, entries, bodies, base64, nesting, decompression bombs, never 500) |
| Read the hosts of the contracts of a team space | #35 AC-01, AC-02 (the hosts of the contracts of the team space) |
