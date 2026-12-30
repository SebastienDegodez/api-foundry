# Contract compatibility

A contract owner never breaks a consumer without deciding it knowingly: every contract Foundry proposes is compared with the contract as it is now, each difference is classified by the versioned algorithm `diff.classifier v1` as breaking, compatible or risky for clients, and a breaking change is always shown with the major version it calls for (E1.14, E1.12).

Contexts: [Contract governance](../contract.md) (the classification, and the identification of a contract text), [Proposal and decision](../proposal.md) (the preview that shows it, the pull request text that repeats it), [Catalogue](../catalogue.md) (the comparison of a version proposed before its merge, [API catalogue](../api-catalogue/README.md)). Tactical design: [contract.md](../../../architecture/contract.md) § Compatibility, [proposal.md](../../../architecture/proposal.md) § Contract corrections. PRD: E1.14, E1.12, FR-301, §8 (`diff.classifier`), §19 (Prévisualisation avant PR, zones 2 and 3; Détail d'un écart, zones 1 and 2).

```mermaid
timeline
  title Contract compatibility
  section Command
    ClassifyCompatibility : Query of the open host service of Contract governance, raises no event
    IdentifyContractVersion : Query of the open host service of Contract governance, what a contract text is, raises no event
    PreviewContractCorrection : Query, now carries the compatibility of the proposed contract
  section Event
    none : a classification is read, never recorded
  section Read Model
    ContractCompatibility : the overall verdict, the current and the suggested version, each classified change
    IdentifiedContract : the name and version of a contract text, the print of its shape, its operations
```

## Classify a proposed contract

Context: Contract governance. Trigger: Proposal and decision, through the published queries of `Foundry.Application.ContractAudits.Published`, whenever it shows a contract Foundry proposes next to the contract it replaces.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ClassifyCompatibility` | `Current: text`, `Proposed: text` (two contract texts) |
| Reads | Gateway | `IContractShapes` | each text read into a `ContractShape`: its `info.version` and the facts of its shape |
| Outcome | Read Model | `ContractCompatibility` | `Algorithm: text` (`diff.classifier v1`), `Compatibility: one of unchanged \| compatible \| risky \| breaking \| unavailable`, `CurrentVersion: text`, `SuggestedVersion: text` (empty when the version is not numbered), `Changes: list of CompatibilityChangeView (Operation: text, Part: text — request, or the response status —, Location: list of text, Kind: text, Value: text, Sign: removed \| added, Verdict: compatible \| risky \| breaking)` |

The shape of a contract is the set of facts a consumer relies on, read from the contract's own text: for each operation, its existence, its parameters (by place and name) and whether each is required, its request body, and each response status with its headers and body. In each schema: its type, whether it may be null (`nullable: true`, or `null` among the types of OpenAPI 3.1), whether it is restricted to an enumeration and each value, each property and whether it is required (also when a member of `allOf` requires it), the items of an array, the members of `allOf`, and each alternative of `oneOf` and `anyOf` (named by the schema it references, or by its rank), at a place of its own with its members. Whether the request body is required. Whether there is a request or response body at all. A local reference (`#/components/…`) is followed, and one that names nothing is a fact of its own (unresolved); a reference to another file is not (it needs that file), and neither is a reference already being followed (a recursive schema).

Rules of `diff.classifier v1` (PRD §8), for a fact of the current contract that the proposed one no longer holds (removed) or a new fact (added). A request is what a client sends; a response what it receives:

| Fact | Removed | Added |
| --- | --- | --- |
| Operation | breaking | compatible |
| Response status | breaking | risky for clients |
| Parameter or property | breaking | compatible |
| Request or response body (declared at all) | breaking | compatible |
| Required (a parameter, a property, a request body), in a request | compatible | breaking |
| Required, in a response | breaking | compatible |
| Type, in a request: one type among others (a 3.1 type list) | breaking (narrower) | compatible (wider) |
| Type, in a request: the first or the last type (typed at all) | compatible (a value is now free) | breaking (a value left free is now constrained) |
| Type, in a response | breaking | risky for clients |
| Nullable, in a request | breaking | compatible |
| Nullable, in a response | compatible | risky for clients |
| Enumeration (the field is restricted to a list), in a request | compatible | breaking |
| Enumeration, in a response | risky for clients | compatible |
| Enum value, in a request | breaking | compatible |
| Enum value, in a response | breaking | risky for clients |
| Alternative of `oneOf` or `anyOf`, in a request | breaking | compatible |
| Alternative, in a response | compatible | risky for clients |
| Local reference that names nothing (unresolved) | risky for clients (now resolved: check the consumers) | breaking |

- One change per difference a person reads: a removed or added operation, response, parameter, body, property or alternative holds every fact under it, so its required flag, type and enum values are not listed again; an enumeration holds its values. Each alternative has a place of its own (`payment` › `[oneOf]` › `Paypal`, a marker segment as `[]` marks the items of an array), so PayPal added to a request is one compatible change though it requires an email. A reference resolved holds the shape it now gives, of either sign: the audit's fix of a misspelt reference is one risky change, not the whole schema it reaches, but a field that shape requires in a request is listed beside it, breaking (it names why), when every property between the reference and that field is required too: a field required inside an optional object breaks no client that leaves the object out. It never holds the property, parameter, body, alternative or other reference at its own place: a property removed or added with a reference to nothing is listed. A schema referenced alone (`$ref: Order`) compared with a `oneOf` or `anyOf` is the alternative of its name (`Order`): wrapping it adds the other alternatives and removes nothing, and a type the wrapper repeats (`type: object` beside the `oneOf`) is no change either. Other wrappings (an inline schema, an `allOf`, a schema referenced alone beside alternatives it does not name) are still compared fact by fact: their facts move place, so they show as removed and added. The name of a referenced schema is never compared itself. Its verdict is the worst of its own and of its required flag: a property added as required to a request is one change, breaking; the type of a new property does not make it breaking.
- The contract's compatibility is its worst change, `risky` above `compatible`; `unchanged` when the shapes are the same (a description, an example or a comment changed).
- The suggested version follows the contract's own numbering (one to three numbers): a breaking change calls for the next major version (`1.3.0` → `2.0.0`, `1.3` → `2.0`), a compatible or risky one for the next minor version (`1.3.0` → `1.4.0`), an unchanged shape for the next patch (`1.3.0` → `1.3.1`). A version that is not numbered (`v1`, `1.3.0-beta`) gets no suggestion.
- Changes come breaking first, then risky, then compatible; removed before added; in the order of the contract.
- The same two texts give the same classification (E1.12): nothing random, nothing recorded.

A shape is never expanded without bound: a contract whose shape would hold more than four facts per character of its text (plus 10,000), or more than 250,000 facts whatever its length (`foundry.compatibility.max-facts`), or places deeper than 64 levels or reference chains longer than 64, is too large; so is a text over 3 MiB of code points, though the audit reads up to 8 MiB.

Unavailable: when one of the texts is neither an OpenAPI 3.x nor an AsyncAPI document nor a GraphQL schema nor the files of a gRPC service, or is too large, or the classification fails for any other reason, the compatibility is `unavailable`, with no change and no version: the preview and the pull request still show, and say that the consumers must be checked by hand. It is never guessed.

Observed: `ContractCompatibility.Compatibility`, `.SuggestedVersion`, `.Changes[].Verdict`.

### Compare two versions of an Events API

An AsyncAPI 2.x or 3.x contract is compared by the same algorithm: its shape is written with the same facts, and read by the table above, a message the API receives as a request, a message it sends as a response. An operation is one side of a channel, by the address of the channel and the direction from the side of the API: `SEND orders/created`, `RECEIVE orders/cancel`. Both versions of AsyncAPI give the same shape: a contract written again in the other version changes nothing.

| Fact | Removed | Added |
| --- | --- | --- |
| Side of a channel, or a channel no operation uses | breaking | compatible |
| Message, on a channel the API receives on | breaking | compatible |
| Message, on a channel the API sends on | breaking | risky for clients |
| Content of a message, its fields, its headers | as the body and the properties of a request or a response | as them |

- **Place.** A change is placed by the side of the channel, `sends` or `receives`, then the message, `payload` or `header`, and the fields.
- **Names of messages.** A message is known by its `name`, else by the shared message it is, its `messageId`, its place in its channel, or its rank (`#1`). A message only one of the contracts names is the same message. Two names are one message removed and one added, though they differ only by their case or their separators (`OrderCreated`, `order.created`): a consumer may tell the message by that very name. One exception: between AsyncAPI 2 and 3, which place the messages otherwise, such names are the same message, unless both messages give themselves their `name`.
- **Direction of a channel.** A channel only one contract says the direction of is not removed nor added itself: its side is, and the channel is told `unsaid`. A channel of AsyncAPI 2 written in another file is one channel without direction, told `elsewhere`, never one of each direction; moved to or from the contract, it is told not compared, never removed.
- **What is not compared is told, never « unchanged »** (`NotCompared`): a content in another language than JSON Schema (`format`, with its name: Avro, Protobuf), a part another file holds (`elsewhere`, with its reference), a channel whose direction the contract does not say (`unsaid`). Nothing either contract says under such a place is classified. A content both contracts write whole and alike, the parts it refers to inside the contract included, is no such place: its digest is that of what the references lead to.
- **Outside the shape, said on the page:** the servers, the parameters of an address, the security, the protocol bindings, the expected replies, the content types, the correlation identifier, the other rules of a value, which the shape of an OpenAPI contract does not hold either: `const`, `format`, length, `pattern`, bounds, number of items, items by their position (`items` as a list, `prefixItems`), `additionalProperties`, `patternProperties`, `if`/`then`/`else`, `not`, the dependencies; and the descriptions, the examples and the default values. The page, `changes.md` and the tool `get_changes` say this list; the JSON of the page (`notCompared`) names only the places above.
- **Required fields.** A field is required when its schema or any member of its `allOf`, however deep, requires it, for an OpenAPI contract too.
- **Bounds.** Beside those of any shape, the places and values of the facts of an Events contract hold at most 20 million characters, read in at most 5 million steps: a short contract that repeats its parts without end is too large, and its comparison `unavailable`.


### Compare two versions of a GraphQL API

A GraphQL schema is compared by the same algorithm, and often without a new version: what the client sends is a request, what it reads an answer. An operation is a query, a mutation or a subscription (`QUERY film`), or a type they use (`TYPE Film`), read once as `input` and once as `output` and never unrolled in each operation: the comparison takes a time proportional to the schema, whatever types hold one another. Each type that changes comes with the operations that lead to it in either version, however far (`Reached`).

| Fact | Sent by the client, removed / added | Read by the client, removed / added |
| --- | --- | --- |
| Operation | breaking / compatible | breaking / compatible |
| Argument, field | breaking / compatible, breaking when required | breaking / compatible |
| Required: `!` without default value | compatible / breaking | — |
| Never null, `!` | compatible / breaking | breaking / compatible |
| Type of a value | breaking / compatible; `Int` widened to `Float`, risky for clients / compatible | breaking / risky for clients |
| Value of an enumeration | breaking / compatible | breaking / risky for clients |
| Type a union or an interface may be | — | breaking / risky for clients |
| Interface a type implements | — | breaking / compatible |
| Default value | risky for clients / compatible | — |
| `@deprecated` | compatible / compatible | compatible / compatible |
| `@oneOf` | compatible / breaking | — |
| What a type is (object, enumeration, scalar…) | breaking / compatible | breaking / risky for clients |

- **Name and version.** A schema has none: they are those of the comment Microcks asks for, `# microcksId: films-graph : 1.0.0`. A schema without it proposes nothing.
- **Same thing, no change.** The order, `extend type`, the descriptions, the comments and the order of the fields of a default value change neither the shape nor its print.
- **`Int` to `Float`.** The server takes an `Int` where it expects a `Float`, so a call that writes the value passes; one that sends it by a variable declared `Int` is refused until it declares `Float`.
- **Default values.** Compared whole, kept and shown up to 200 characters.
- **One change, told once.** A type only one version sends, or reads, is told by the argument, the field or the operation that names it. The arguments of a field read are sent.
- **What is not compared.** A type the schema names without declaring it is told `undeclared`. The page says the rest: the descriptions, the reason of a deprecation, the other directives, the rules of a scalar (`@specifiedBy`), the types no operation uses, the limits of the server.

### Compare two versions of a gRPC service

The `.proto` files are compared by the same algorithm, by the rules of Protocol Buffers on updating a message (protobuf.dev, « Updating A Message Type »). An operation is a method (`METHOD CreateRefund`), or a message or an enumeration it uses (`MESSAGE RefundRequest`, `ENUM Status`), read once: `sent` when clients only send it, `received` when they only receive it, `both` when they do both. What clients both send and receive is judged each way and keeps the worst verdict: a `required` field added to it is breaking, as in a request. On the wire a field is its number: one that keeps it under a new name is the same field, renamed; a type standing where another one stood, each version alone knowing its name, is the same type, renamed.

| Fact | Verdict | Exchanges, binary | Code of a client |
| --- | --- | --- | --- |
| Method removed, its request or its response a stream or no longer one, exchanged for another message | breaking | break | changes |
| Number changed | breaking | break, without any error | does not change |
| Reserved number used again | breaking | break | does not change |
| Type changed for one the former code does not read | breaking | break | changes |
| Type changed for a compatible one: `int32`, `int64`, `uint32`, `uint64`, `bool`; `sint32`, `sint64`; `fixed32`, `sfixed32`; `fixed64`, `sfixed64`; `string`, `bytes`; `bytes`, a message; an enumeration, an integer; one value, several, unless they are numbers | risky for clients | a value may be misread | changes |
| Field, value, message or enumeration renamed | risky for clients | go on in binary, break in JSON | changes |
| Field removed | risky for clients | go on in binary | changes |
| Number removed without being reserved, or no longer reserved | risky for clients | a value may be misread if it is used again | does not change |
| Field added | compatible, breaking when `required` in what the client sends | go on | does not change |
| Field moved into or out of a `oneof` that holds other fields of the former version | breaking | break | changes |
| Field moved into or out of a `oneof` where it is alone among them; `optional` added or removed | risky for clients | go on in binary | changes |
| Value of an enumeration removed | breaking | break | changes |
| Value of an enumeration added | risky for clients when received, even if sent too; compatible when only sent | may be misread | does not change |
| `deprecated` | compatible | go on | does not change |

- **Two answers.** The verdict stays one; beside it, `effects` says what becomes of the exchanges (`kept`, `binary`, `uncertain`, `broken`) and of the code (`kept`, `changed`).
- **Same thing, no change.** The order, the comments, the layout, the options, a type written with or without its package and the package version itself change neither the shape nor its print.
- **A `map` and a `repeated` field.** They are told as breaking, one for the other, although a map is written as a repeated message.
- **What is not compared.** A type no file declares is told `undeclared`. The page says the rest: the comments, the other options (`json_name`, validation, HTTP), the default values of proto2, the extensions, the reserved names, the messages no method uses, the errors, the metadata, the deadlines.
- **Not classified.** Files written badly, in an edition or with a `group`, over 3 MiB, 100 levels or 20,000 types, or files changed among which an import or the service may be several: `unavailable`, never half compared.
- **Bounds.** A schema beyond 3 MiB, the bounds of the other shapes, or too woven to tell which operations lead to its types is `unavailable`, never half compared.

## Identify a contract version

Context: Contract governance (published in `Foundry.Application.ContractAudits.Published`, `IContractCompatibilities.Classify`, for Catalogue). Trigger: Catalogue, for each contract text a pull request open on a bound repository changes at its head ([project the catalogue](../api-catalogue/README.md#project-the-catalogue)).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `IdentifyContractVersion` (new) | `Content: text` (a contract text) |
| Reads | Gateway | `IContractShapes` | the text read into a `ContractShape`, as for `ClassifyCompatibility` |
| Outcome | Read Model | `IdentifiedContract` (new) | `Name: text` (`info.title`), `Version: text` (`info.version`), `Print: text` (`ShapePrint`), `Operations: list of IdentifiedOperation` (`Key: text`, `VERB /path`; `Id: text?`, its `operationId`, none when the contract gives none); `OfEvents: bool` (an AsyncAPI contract); none when the text is neither an OpenAPI 3.x nor an AsyncAPI document, or is an OpenAPI one beyond the bounds of the shape |

Rules:

- **Print.** `ShapePrint` (Domain Contract, new): the SHA-256 of the facts of the `ContractShape` read by `diff.classifier v1` and of its `info.version`, in a canonical order. Two texts that differ only by a description, an example or a comment have the same print; a change of a fact a consumer relies on, or of the version, changes it. `CompatibilityClassifier` is unchanged.
- **Bounds.** The bounds of the shape above hold: a text beyond them gives no answer, never a partial print. An AsyncAPI one is still known by its name, its version and the SHA-256 of its text, so that its comparison is told `unavailable` rather than passed over.
- **Operations of an Events API.** `Key` is the side of the channel, `Id` the name Microcks gives the operation (`SUBSCRIBE orders/created`, `SEND onOrderCreated`).
- The same text gives the same answer: nothing random, nothing recorded.

Observed: `IContractShapes.Names` (new) reads the title and the operations (`VERB /path` and `operationId`) of the text under the same bounds as its shape; `ShapePrint` is the lower-case hexadecimal SHA-256 of the version text and the facts of the shape, sorted by ordinal. A Swagger 2.0 text or a text beyond the bounds gives no answer.

## Show the compatibility in the preview

Context: Proposal and decision. Trigger: a person opens the preview of a contract Foundry proposes ([preview the correction](../contract-correction/README.md#preview-the-correction)).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `PreviewContractCorrection` | unchanged |
| Then | Query | `ClassifyCompatibility` | the current and the corrected text, to Contract governance |
| Outcome | Read Model | `ContractCorrectionPreview` | adds `Compatibility: ContractCompatibility` |

Rules:

- The preview always shows the compatibility, next to the file (zone 2) and under the diff with each classified change (zone 3). A breaking change is an alert with the suggested major version; a risky change is a warning « risky for clients ».
- The field-level differences open from the preview on a page of their own (§19, Détail d'un écart, zones 1 and 2): one block per operation, titled by the operation with the chip of its worst verdict (« POST /shipments ✕ Breaking »), its source and `diff.classifier v1`, then one row per change: the field (`request · destination.street`, `201 · status`), what the current contract says of it, what the corrected contract says (« optional » → « required »), and the verdict. The page only lays out `ContractCompatibility.Changes`: it classifies nothing.
- The pull request body ends with the compatibility, its algorithm and the suggested version, in the team space's language, so the reviewers of the pull request read it too.
- The classification is of the caller's own contract only: no audit, finding or contract of another team space is read (§11 Isolation).

Observed: `ContractCorrectionPreview.Compatibility`; the line of the pull request body.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Classify a proposed contract | #27 AC-01, AC-02, AC-03 (E1.14, E1.12) |
| Compare two versions of an Events API | #1135 AC-01 (what breaks, by the direction of the message; what is not compared), AC-04 (the contract written again in AsyncAPI 3 changes nothing, a message renamed is told) |
| Compare two versions of a GraphQL API | #1149 AC-01 (what breaks, by whether the client sends or reads the value; what is not compared), AC-03 (a schema written in another order changes nothing) |
| Compare two versions of a gRPC service | #1154 AC-01 (a number, a name, a type, a stream; the exchanges and the code told apart) |
| Show the compatibility in the preview | #27 AC-01, AC-02, AC-03 (zones 2 and 3 of the pull request preview) |
| Identify a contract version | #554 AC-04 (a new head with an unchanged print is not compared again), AC-01 (the API named by `info.title`, its operations named by their `operationId`) |
