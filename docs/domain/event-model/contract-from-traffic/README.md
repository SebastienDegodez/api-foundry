# Contract from traffic

A team whose API has no contract yet gets one from its traffic (E2.4): Foundry consolidates an OpenAPI 3.1 document from the calls of one flow, its paths taken from the path patterns a person confirmed (E2.8, E2.12) and the schema of each body deduced by `schema.inference v1` (PRD §8): a field present in every body is required, one present in only some is optional, and a field seen with two types is flagged with both and their proportions, never decided. The document is previewed with the checks of E1.10 before it can be downloaded (principle 1 of the PRD: nothing leaves before a person reads it).

Contexts: [Test design](../design.md) (the consolidation, `schema.inference v1`), [Traffic observation](../traffic.md) (the exchanges, unchanged), [Team context](../teamcontext.md) (the dictionaries that name the path parameters, unchanged), [Proposal and decision](../proposal.md) (the preview, the checks, the download). Tactical design: [design.md](../../../architecture/design.md) § Contract from traffic, [proposal.md](../../../architecture/proposal.md) § Contract from traffic. PRD: E2.4, §8 (`schema.inference`), E2.8, E2.12, E1.10, E2.15, §11 Isolation and Données, §19 (Générer, zone 1).

```mermaid
timeline
  title Contract from traffic
  section Query
    ConsolidateTrafficContract : Test design, the OpenAPI of one unmatched flow, schema.inference v1
    PreviewTrafficContract : Proposal and decision, the document, its fields, its conflicts and the checks of E1.10
    DownloadTrafficContract : Proposal and decision, the file, only once previewed and checked
  section Event
    none : nothing is written, nothing is recorded
  section Read Model
    ConsolidatedContract : the operations, each field required or optional with its counts, the type conflicts
    TrafficContractPreview : the consolidation, its file name, its digest, the checks
```

## Consolidate the contract of a flow

Context: Test design. Trigger: Proposal and decision, through `ConsolidateTrafficContract` (`Foundry.Application.Design`), when a person previews the contract of a flow (Generate screen, zone 1, « Contract from traffic »).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ConsolidateTrafficContract` (`Foundry.Application.Design`) | `TeamSpaceId: TeamSpaceId`, `Flow: text` (the `service.name` of the flow; only its calls no rule binds are read) |
| Reads | Query | `ListObservedExchanges` (Traffic observation) | the exchanges the team space keeps, in arrival order |
| Reads | Query | `BindTrafficFlows`' table (`TrafficFlows`) | whether a rule binds the flow to one of the team's own contracts |
| Reads | Query | `ListPathPatterns`' naming (`PathPatternCatalog`) | the decided pattern of each path: `path.naming v2` and the team's path decisions |
| Then | Domain service | `TrafficConsolidation` | the calls of the flow, each with its decided pattern |
| Then | Gateway | `IGeneratedDocumentWriterGateway` | the document as YAML text |
| Outcome | Read Model | `ConsolidatedContract` | `Flow: text`, `Algorithms: list of text` (`schema.inference v1`, `path.naming v2`), `Operations: list of ConsolidatedOperationView` (`Method`, `Path`, `Calls: count`, `Fields: list of InferredFieldView` (`Place: query \| request \| response <status>`, `Path: text` — `customer.email`, `lines[].sku` —, `Required: yes/no`, `Present: count`, `Of: count`, `Types: list of (Type, Count)`, `Conflict: yes/no`)), `ToConfirm: list of PatternToConfirmView` (`Method`, `Pattern`, `Calls`), `LeftOut: count`, `Unread: list of (Kind, Count)` (`body`, `unreadable`, `field`, `status`, `name`, `query-name`), `Document: text` |

Rules of the consolidation (E2.4, E2.12):

- **A flow without contract.** The flow is the traffic of one service of the team space, named as in [Flow binding](../flow-binding/README.md) (`Orders_Svc` and `orders-svc` are one flow). The calls a rule binds to a contract are compared with it, never consolidated; a flow whose every call is bound is refused (`TrafficFlowBound`), naming each contract. A flow the team space never observed is `TrafficFlowNotFound`; another team's traffic is never read, its flows are not found (§11 Isolation).
- **Confirmed paths only.** Each call takes the pattern its path gets in the Sources screen (`path.naming v2`, then the team's decisions). A call whose pattern a person confirmed or corrected becomes a call of the operation `METHOD pattern`: `/orders/{orderId}` and `/orders/history`, both confirmed, are two paths of the document, written as confirmed. A call whose pattern is still proposed is left out of the document and its pattern listed in `ToConfirm` with its calls: a person confirms it first (E2.12).
- **Operations.** In the order their first call arrived, at most 100; the calls of the others, and of a method OpenAPI does not name, are counted in `LeftOut`. Each path parameter of the pattern is a `path` parameter, required, a `string`. Each query parameter observed is a `query` parameter, required when every call of the operation carries it, a `string`; a credential parameter (`access_token`, `api_key`, `apikey`, `X-Amz-Signature`, `X-Amz-Credential`, `X-Amz-Security-Token`, as Traffic observation reads them, E2.17) is never one; a name that reads as a value (see **Names**), or past 50 per operation, is left out and counted (`query-name`). Headers are not consolidated.
- **Bodies.** The request body is required when every call carries one. Each response status observed, at most 10 per operation in the order they arrived, is a response, described « Observed response », with the media type of its first body; the calls of the other statuses are counted (`status`). A JSON body (its media type names `json`) is inferred by `schema.inference v1`; any other body is a `string`.
- **No count in the document.** The calls of each operation and of each status are in the read model, never in the document, so that the same patterns and shapes give the same document.

Rules of `schema.inference v1` (PRD §8), for the bodies of one place (the request bodies of an operation, or its response bodies of one status):

- **Types.** Each value observed at a place is an `object`, `array`, `string`, `integer` (no fraction, no exponent), `number`, `boolean` or `null`. Integers and numbers together are `number`. A place observed with one type, or one type and `null`, takes it (`type: [string, "null"]`, OpenAPI 3.1). A place observed only with `null` is `type: "null"`, unless a masked value was counted there: it then has no type.
- **Required or optional.** A property is required when it is present in every object observed at its place, optional otherwise: 40 order bodies, `customer.id` in 40 of the 40 `customer` objects → required; `customer.email` in 37 → optional. The counts are kept: `Present` 37, `Of` 40.
- **Arrays.** The elements of every array observed at a place are one place, `items` (`lines[].sku`).
- **Conflict, never decided.** A place observed with two types or more (`null` aside) is a conflict: `quantity` a number in 38 calls and a text in 2. Its schema has no `type`, no properties and no items, and carries `x-foundry-type-conflict`, the list of each type and its count, in the order of the counts (`integer` 38, `string` 2). The conflict is listed with the proportions (`Types`), `Conflict` yes. Foundry never picks one of them.
- **Masked values.** A value its sender masked (`***`, `REDACTED`, as [Unstable and masked fields](../unstable-and-masked-fields/README.md) tells it, E2.15) counts as present, never as a type: a masked `amount` does not make it a conflict.
- **Names.** A property name that reads as a value (an email, a UUID, a date, a number of at least 4 digits such as `1042`, `C-1042`, an AWS access key `AKIA…` of 20 characters, a known key or token prefix such as `sk_live_`, `ghp_`, `eyJ`, a long hexadecimal run, a long high-entropy token that changes between lower case, upper case and digits at most characters) is never written: its members are one schema, `additionalProperties`, and counted (`name`). Names of words and versions stay names: `x509`, `h264`, `fy2024`, `iso3166Alpha2CountryCode`. A place with at least 20 names, most of them seen in one object only or reading as values, is a map keyed by values: its members are merged into `additionalProperties`, their names never written and counted (each member, not each distinct name), but for the names present in at least half of its objects, which stay properties. The variants of a union or the fields of a partial update are seen again from object to object: they stay properties. A map with fewer than 20 names whose names do not read as values (keyed by usernames, say) is still written name by name: Foundry cannot tell it from an object.
- **No observed value.** The document carries names, types and required lists, never a value the traffic carried: no `example`, `enum`, `default` nor server. A masked value, a credential or a secret of the traffic can never reach it (§11 Données); the `no-secret` check of E1.10 reads the document before it leaves.
- **Order.** Properties in the order they first appeared; the same traffic and decisions give the same document, byte for byte.

Hostile input (§11 Données: traffic is untrusted; one exchange never fails the consolidation):

- A body is read by Foundry's own strict reader: a body longer than 1 MiB, one that is not valid JSON (an unclosed string, a trailing comma, a number such as `1e99999999999` is read as a number token without ever being converted) counts as unreadable, its call still counted. No expression of a contract and no pattern of the team is ever run on an observed value.
- Values nested deeper than 16 levels count as their type, their content unread. A property name longer than 128 characters is skipped. At most 200 bodies per place are read; each operation has its own budget, 2 MiB of body text and 400 fields, so that one operation never starves the next, and the whole document at most 4 000 fields, so that it stays well under the 3 Mi code points a contract may hold. What goes beyond is not added and is counted in `Unread` (`body`, `unreadable`, `field`), shown on the Generate screen. A body that repeats a property name keeps its first value.
- Every name and text of the document is quoted in YAML unless it is plain-safe (a letter or `_`, then letters, digits, `_`, `.`, `-`, not `yes`, `no`, `on`, `off`, `true`, `false`, `null`; or a version such as `3.1.0`): a name such as `<<`, `2024-01-01` or `1_000` reads back as that name.

Refusals (none changes state):

| Refusal | When | HTTP |
| --- | --- | --- |
| `TrafficFlowNotFound` | the team space observed no exchange of that flow | 404 |
| `TrafficFlowBound` | a rule binds every call of the flow to one of the team's own contracts, each named | 409 |

Observed: `ConsolidatedContract.Operations[].Fields` (`Required`, `Present`, `Of`, `Types`, `Conflict`), `.ToConfirm`, `.Document` read back by Microsoft.OpenApi.

## Preview the contract of a flow

Context: Proposal and decision. Trigger: the person picks an unmatched flow and clicks « Preview changes » (Generate screen, « Contract from traffic »).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `PreviewTrafficContract` (`Foundry.Application.Proposal`) | `TeamSpaceId`, `Flow: text` |
| Then | Query | `ConsolidateTrafficContract` | to Test design |
| Then | Gateway | `IDeliveryChecks` | `Candidate: DeliveryCandidate` (no file; the document as its contract `<flow key>.openapi.yaml`; a title naming the file) |
| Outcome | Read Model | `TrafficContractPreview` | `Contract: ConsolidatedContract`, `File: text` (`orders-svc.openapi.yaml`), `Digest: text` (the SHA-256 of the document), `Checks: DeliveryVerdict` |

Rules:

- The checks of E1.10 run as before any delivery: the document is read by Microsoft.OpenApi as the contract of the delivery (`openapi-valid`), and its whole text is read for secrets (`no-secret`: a key or token fails, a credential is flagged), since Foundry wrote all of it (a contract a person wrote, such as one a correction changes, is never read whole); no APIExamples file leaves with it, so the checks that read only those files have nothing to read and are shown not applicable.
- A document with at least one operation and no blocking check is kept as a proposed contract of the team space, by its digest, structure only ([Proposed contracts](../proposed-contracts/README.md), FR-107, NFR-02); the same document previewed again keeps nothing new. Refusals: those of `ConsolidateTrafficContract`.

## Download the contract of a flow

Context: Proposal and decision. Trigger: the person clicks « Download OpenAPI » in the preview.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `DownloadTrafficContract` (`Foundry.Application.Proposal`) | `TeamSpaceId`, `Flow: text`, `Previewed: text` (the `Digest` of the preview the person read) |
| Then | Repository | `IProposedContractRepository`, then `IDeliveryChecks` | the proposed contract kept by its digest; the checks as for the preview |
| Outcome | Read Model | `TrafficContractFile` | `Name: text`, `Content: text` (YAML) |

Rules:

- The file is the document of the proposed contract kept by its digest, whatever the traffic received or forgotten since (the exchange log is bounded) and whatever the decisions taken since: else, a preview never kept, of another flow or of another team space, `TrafficContractOutdated`; the person previews again. The file is always the one the person read (E1.10, principle 1).
- A document with no operation (no pattern confirmed yet) is never kept: when no proposed contract answers the digest, the flow is consolidated again only to tell `TrafficContractEmpty` from `TrafficContractOutdated`; a document a check fails on is `DeliveryBlocked`.
- The pull request of a new contract is not offered: no repository path is known for an API that has no contract yet.

Refusals (none writes anything):

| Refusal | When | HTTP |
| --- | --- | --- |
| `TrafficContractOutdated` | the preview is no longer kept | 409, « preview it again » |
| `TrafficContractEmpty` | no operation: no path pattern of the flow is confirmed yet | 409 |
| `DeliveryBlocked` | a check of E1.10 fails | 409 |

Observed: `TrafficContractPreview.Digest`, `.Checks`; `TrafficContractFile.Content` equal to the previewed `Document`.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Consolidate the contract of a flow | #46 AC-01 (required 40/40, optional 37/40), AC-02 (the conflict flagged with both types and their proportions, never decided), AC-03 (the confirmed patterns taken as written); zone 1 of the Generate mock-up (« Contract from traffic ») |
| Preview the contract of a flow | #46 AC-03 (through the preview before any delivery) |
| Download the contract of a flow | #46 AC-03 (no delivery before the preview; the traffic received or forgotten after the preview does not change the file) |
