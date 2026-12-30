# Contracts imported in Microcks

A person picks, as the input contract, an API Microcks has already imported, instead of uploading its contract. Foundry only reads Microcks, through a read-only service account or, when the instance is set so, with a token of the person who asks ([Reading Microcks as the person](../../../architecture/deployment.md#reading-microcks-as-the-person), PRD-access A1.5): it never creates, changes or deletes anything there (PRD principle 5, §11 Innocuité).

Context: [Test design](../design.md). Tactical design: [design.md](../../../architecture/design.md) § Gateways (`IMicrocksContractsGateway`). PRD: E1.1, §11 Tests.

```mermaid
timeline
  title Contracts imported in Microcks
  section Command
    ListImportedApis : Query, raises no event
    RetrieveImportedContract : Query, raises no event
  section Event
    none : Microcks is read, nothing is recorded
  section Read Model
    ImportedApis : the APIs Microcks offers as input contracts
    ContractDocument : the contract of the chosen API, then ContractOverview and GenerateExamples as for an uploaded file
```

## List the APIs imported in Microcks

Trigger: a person opens the contract sources. A pure read of Microcks.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListImportedApis` | none |
| Outcome | Read Model | `ImportedApis` | `Apis: list of ApiIdentity` (API name and version, as Microcks names them) |

Rules:

- The REST APIs of Microcks are offered; the Generate screen asks for the Events and GraphQL APIs and the gRPC services too (`GET /api/microcks/apis?events=true&graphql=true&grpc=true`), since it is the one that reads their contracts ([Examples of messages](../event-examples/README.md), [Examples of a GraphQL API](../graphql-examples/README.md), [Examples of a gRPC service](../grpc-examples/README.md), E1.11). The other lists stay those of the REST APIs.

Refusals (none changes state or raises an event):

- `MicrocksUnavailable`: Microcks does not answer within its timeout, answers an error, refuses the service account, or no Microcks is configured. HTTP 503, message « Microcks indisponible » (« Microcks unavailable »). Every other contract source stays usable: an uploaded file is inspected and generated from as before.
- `MicrocksAccessRefused`: the person who asks reads Microcks with a token of their own, and Microcks or the identity provider refuses it. HTTP 403, « Microcks vous refuse l'accès ». The service account does not read in their place, and no listing goes on without Microcks as it does while Microcks is unavailable.

Observed: `ImportedApis.Apis`; the `MicrocksUnavailable` refusal and its message.

## Choose an imported API as the input contract

Trigger: a person picks one API of the list. Its contract is read from Microcks, then inspected and generated from exactly like an uploaded file: the `ContractDocument` is source-neutral.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveImportedContract` | `Api: ApiIdentity` |
| Outcome | Read Model | `ContractDocument` (the value object of [design.md](../../../architecture/design.md) § Value objects) | `Name: text` (the name Microcks gives the contract resource), `Content: text` (the contract as Microcks imported it) |
| Then | Query | `InspectContract` | `Contract: ContractDocument` ([contract inspection](../contract-inspection/README.md)) |
| Outcome | Read Model | `ContractOverview` | `ApiName: text`, `ApiVersion: text`, `Operations: list of OperationKey` |
| Then | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Techniques: list of Technique` ([nominal examples](../nominal-examples/README.md)) |
| State change | Domain Event | `ProposalSubmitted` | raised by Proposal and decision |

Rules:

- The contract read is the API's main contract resource in Microcks (its OpenAPI document), unchanged.
- Reading never writes: the gateway sends only reads to Microcks.

Refusals (none changes state or raises an event):

- `MicrocksUnavailable`, `MicrocksAccessRefused`: as above.
- `ImportedApiNotFound`: Microcks holds no REST or Events API of that name and version. HTTP 404, message naming the API.
- `ContractNotSupported`: the API has no OpenAPI nor AsyncAPI contract in Microcks, or the contract is neither OpenAPI 3.x nor AsyncAPI 2.x or 3.x ([contract inspection](../contract-inspection/README.md)).

Observed: `ContractOverview.Operations` of the chosen API; the proposal's API name and version (`ProposalReview`); Microcks' APIs unchanged after the reads.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| List the APIs imported in Microcks | #29 AC-02, AC-03 |
| Choose an imported API as the input contract | #29 AC-01, AC-03 |
| Both, read as the person signed in | #1064 AC-01 to AC-06 |
