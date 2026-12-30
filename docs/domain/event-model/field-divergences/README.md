# Field divergences

A contract and the traffic of its API part ways field by field: a required field the callers leave out, a status answering a value the enumeration does not hold, a header nobody declared. Foundry compares each contract a team owns or shares with the calls of the flows bound to it, field by field, and lists every divergence classified breaking or not by the rule of the catalogue that found it, with the proportion of calls concerned and the traces that prove it (E2.9, E2.11). It judges nothing: no score, no verdict on the implementation (principle 7), and an operation nobody called is never reported missing (E2.10). What to do with a divergence, the contract late or the implementation suspect, is decided elsewhere.

Contexts: [Traffic observation](../traffic.md) (the trace of each exchange), [Test design](../design.md) (the comparison, the rule catalogue). Tactical design: [traffic.md](../../../architecture/traffic.md), [design.md](../../../architecture/design.md) § Field divergences. PRD: E2.9, E2.10 (an unobserved operation), E2.11, §8 `diff.classifier`, principle 7, §11 Isolation and Données, §19 (Contract vs traffic, zones 2 and 3; Divergence detail, zones 1 to 4).

```mermaid
timeline
  title Field divergences
  section Command
    KeepQueuedTraces : each exchange keeps the trace id of its span
  section Event
    TrafficReceived : unchanged, its exchanges now carry their trace
  section Query
    ListFieldDivergences : Test design, each contract compared with its traffic, field by field
  section Read Model
    FieldDivergenceList : Quality, type Traffic, Divergence detail zones 1 to 4
```

## Keep the trace of each exchange

Context: Traffic observation. Trigger: `KeepQueuedTraces`, as in [Traffic reception](../traffic-reception/README.md).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Gateway | `ITraceReaderGateway` | each span's `trace_id`: 16 bytes in protobuf, 32 hexadecimal characters in JSON |
| State change | Domain Event | `TrafficReceived` (unchanged) | each `Exchange` with its `ExchangeOrigin` (`Flow`, `Trace: TraceId?`) |
| Outcome | Read Model | `ObservedExchange` (open host service `ListObservedExchanges`) | `TraceId: optional text`, beside its other fields |

Rules:

- A trace id is 32 lower-case hexadecimal characters, not all zero (OpenTelemetry's invalid trace id). Any other value (another length, a byte array of another size, text that is not hexadecimal) reads as absent, never cut; its 32 characters count in the traffic a team space keeps.
- A HAR call has no trace: it is counted as evidence, never listed.

## Compare each contract with its traffic

Context: Test design. Trigger: the person opens the Quality screen or a divergence's detail.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListFieldDivergences` (`Foundry.Application.Design`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Query | `ListObservedExchanges` (Traffic observation), `ListTeamContracts`, `BindTrafficFlows` rules, `IPathDecisionJournalGateway` | the exchanges kept, the team's own contracts, the binding of each flow, the decided path patterns |
| Outcome | Read Model | `FieldDivergenceList` | `Algorithm: "diff.classifier v1"`, `Rules: list of RuleView (Rule, Impact, Level)`, `Apis: list of ApiDivergences (ApiName, ApiVersion, Source, Artifact, Operations: list of OperationDivergences)`, `Unreached: list of text` |
| | | `OperationDivergences` | `Operation`, `Calls: count`, `Impact: breaking \| non-breaking`, `Divergences: list of DivergenceView`, `Unlisted: count`, `UnreadCalls: count`, `UnnamedFields: count` |
| | | `DivergenceView` | `Part: request \| status`, `Location: body \| query \| path \| header \| status`, `Field: text`, `Rule`, `Impact`, `Level: error \| warning \| info`, `Calls: count`, `Of: count`, `Declared: DeclaredView? (Required, Type, Format, Enumeration)`, `Values: list of (Value: JSON text, Calls)`, `OtherValues: count`, `WithheldValues: count`, `Evidence: list of trace id`, `UnlistedEvidence: count` |

The rule catalogue of `diff.classifier v1` for a contract and its traffic (E2.11), in this order:

| Rule | A call… | Impact | Level |
| --- | --- | --- | --- |
| `required-field-absent` | leaves out a body property the contract requires | breaking | error |
| `value-outside-type` | gives a field a value of another type, `null` included | breaking | error |
| `value-outside-enum` | gives a field a value its enumeration does not hold | breaking | error |
| `value-outside-bounds` | gives a number outside its minimum or maximum | breaking | error |
| `status-not-declared` | is answered with a status the operation does not declare | non-breaking | warning |
| `header-not-declared` | is answered with a header its response does not declare | non-breaking | info |
| `field-not-declared` | carries a body property its object does not declare | non-breaking | info |

A divergence is breaking when a call leaves the contract (what it requires, the values it allows), non-breaking when a call carries what the contract does not declare. The table of `diff.classifier v1` between two contracts ([Contract compatibility](../contract-compatibility/README.md)) answers another question, whether a new contract breaks its consumers: its verdicts are not reused here, they would call an undeclared response header breaking (a parameter removed from a response) and a required field the callers leave out compatible (a `required` removed from a request).

Rules (E2.9, E2.10, E2.11):

- APIs: those the team owns or shares (§11 Isolation, API ownership rule), an API in both sources being one, as `ListTeamContracts` reads them; another team's API is never listed. Calls: those of the flows bound to the API and the calls of an imported HAR file its paths match, never an unmatched flow's nor a call exported without a service, as for the candidates ([Flow binding](../flow-binding/README.md)); a path a person kept fixed matches only that operation (E2.12). A contract Foundry cannot read is left out; a source that did not answer is listed in `Unreached`.
- Only what was observed is compared (E2.10): an operation no call matched is not listed, the fields of a status no call was answered with are not judged; a call matching no operation is no divergence (coverage, E2.18). An undeclared query parameter is the coverage's ([Contract coverage by traffic](../contract-traffic-coverage/README.md), E2.18), never a divergence: the fact appears once.
- Request: each path or query value outside its declared schema, read as its parameter's type reads it (`42` a number for an `integer`).
- Response: a status the operation declares neither by its code, its range (`4XX`) nor `default` (`status-not-declared`); its headers and fields are then not judged. For a declared status, each response header its response does not declare (`header-not-declared`), except the headers HTTP itself sends (`content-type`, `content-length`, `date`, `server`, `connection`, `transfer-encoding`, `vary`, `cache-control`, `etag`, `last-modified`, `expires`, `age`, `location`, `access-control-*`, …).
- Bodies, request and response alike, walked from their root along the declared object schemas: each property its object requires and the call leaves out, when its object is present (`required-field-absent`, `customer.email` absent from a `customer` that is there); each property the contract does not declare of an object closed to it (`field-not-declared`), as its `additionalProperties` says: `false` closes it, with or without declared properties; `true` or a schema opens it, even when it declares properties; when it says nothing, an object that declares properties is closed and a free object (none declared) admits any member; each scalar value outside its schema (`value-outside-type`, `-enum`, `-bounds`), as `traffic.dedup v1` tells a value outside the contract ([Traffic deduplication](../traffic-deduplication/README.md)).
- Proportion: `Calls` of `Of`, `Of` being the calls where the field could be judged: the calls of the operation for a status; the calls of that status for a header; the calls whose body, of that status for a response, carried the object that holds the field, for a body field (the body itself as a JSON object for a field at its root: `customer.email` is judged on the calls that carried `customer`). A divergence counts a call once. « absent in 37 of 40 calls ».
- Evidence: the trace ids of the first three calls concerned that have one, in the order received; `UnlistedEvidence` counts the others. A call without trace is counted, never listed.
- Values: a value divergence names at most 5 distinct values with their calls, in the order first seen (`SHIPPED` in 12 calls); `OtherValues` counts the calls of further values. A value is named only when it is a scalar JSON value (never an object nor an array) of at most 64 characters, is not masked by its sender ([Unstable and masked fields](../unstable-and-masked-fields/README.md)), has no shape of a secret (the rules of the delivery checks, [Delivery preview and checks](../delivery-preview/README.md), each key and its value on one line) its field's name, in any case and without separators, holds no credential word (`password`, `passwd`, `secret`, `token`, `apiKey`, `accessKey`, `privateKey`, `authorization`, `cookie`, `credential`, `passphrase`: `newPassword2`, `clientsecret`, `x-api-key`, and `tokenizer` too), and no word of it, in camel case or between `.`, `_`, `-`, is a short credential word (`pin`, `pwd`, `otp`, `cvv`, `ssn`: `userPwd`, `card.cvv`, but not `shipping`); otherwise it is counted in `WithheldValues`. A header value, a query value and a body never leave the comparison: only their names do.
- Declared: what the contract says of the field (`required`, its type, its format, at most 10 enumerated values); none for what it does not declare.
- `Impact` of an operation: breaking when one of its divergences is. An API is listed when one of its operations diverges; an operation in line with its contract is not listed. No score, no percentage of conformance (principle 7).
- Bounded on untrusted traffic (§11 Données): one pass over the calls, each read once against its operation; at most 50 divergences per operation, the first to appear, `Unlisted` counting the others (at most 1 000); at most 64 query names and 64 response header names per call (of more response header names, the first 64 in ordinal order of their lower-case names are judged, the others counted in `UnnamedFields`), 256 members per object, 16 levels of nesting; a body over 1 MiB, or an object that does not close, is not read and its call counted in `UnreadCalls`, what the call shows besides that body (status, query, headers) kept and the body's fields not judged on it; a call whose reading failed otherwise is counted there too: one exchange never fails the list. A name over 64 characters, not plain (letters, digits, `_`, `-`, `.`, `$`), shaped like a secret or reading as a value (an email, a UUID, a number such as a card number, a key or token prefix such as `sk_test_`, a long hexadecimal or high-entropy token, the rule of [Contract from traffic](../contract-from-traffic/README.md)) is never listed: `UnnamedFields` counts it. Numbers are read as `traffic.dedup v1` reads them (`ObservedNumber`: over 64 characters or an exponent past 1 000 is outside any bound, never parsed); no `pattern` of a contract is run on an observed value.

Known limits of v1: a parameter is matched by its name, whatever its location (path, query, header, cookie); a required request body left out, required query parameters and request headers, items of arrays, `pattern`, `format`, `nullable` (a `null` is outside its type), the schema an `additionalProperties` gives the members it admits and `oneOf`/`anyOf` are not judged; an undeclared response header is told only by its name.

Observed: `FieldDivergenceList` (`GET /api/traffic/divergences`), Order API 1.3, `POST /orders`, 40 calls, breaking: `request · customer.email` `required-field-absent` 37 of 40, 3 traces and 34 more; `201 · status` `value-outside-enum` `"SHIPPED"` in 12 calls of 40, error; `201 · header x-request-id` `header-not-declared` 40 of 40, info; `GET /orders/{orderId}`, never called, not listed.

Quality lists the divergences with the findings of the audit, under the type « Traffic » of their contract, each API's once, at its primary source; an API the audit does not hold has its own row, « Not audited yet ». A line gives the finding (« customer.email absent in 37 of 40 calls », « status returns SHIPPED, not in the enum », « x-request-id present in 40 of 40 calls, not declared »), the operation and the level; opened, it adds the field, the impact (« Breaking », « Breaking for clients » on a response, « Non-breaking »), the rule and « Examine », which opens the detail of its operation. The number of Quality in the menu counts the divergences whose rule the team does not ignore; the ignored ones are listed apart, « Ignored, not counted ». When the traffic does not answer, the audit stays and the screen says so. The two readings are joined by the screen: neither context reads the other.

Divergence detail zones 1 to 4: the API and the operation with its impact, the source and the calls observed; the field-level differences, contract and observed traffic side by side; what the contract declares of each field; the observed values and the evidence traces.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Keep the trace of each exchange | #42 AC-01 (traces of evidence) |
| Compare each contract with its traffic | #42 AC-01 (a required field absent in 37 of 40 calls, breaking, proportion and traces), AC-02 (a value outside the enumeration named with its calls and the level of its rule), AC-03 (an undeclared header non-breaking, an operation never called not reported); zones 2 and 3 of the Contract vs traffic mock-up, zones 1 to 4 of the Divergence mock-up; one list and one count with the audit, #1160 AC-01, AC-05 |
