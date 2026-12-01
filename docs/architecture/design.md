# Tactical design — Test design

Context: Test design (`design`, Core). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/design.md](../domain/event-model/design.md).

Test design is a pure, deterministic domain: the same contract gives the same examples and the same file bytes (E1.7, CONTRIBUTING.md § Domain changes). No identity changes state here, so the context holds **no aggregate and no repository**.

## Use cases

| Use case | Kind | Package | Calls | PRD |
| --- | --- | --- | --- | --- |
| `InspectContract` | Query | `application.design.query` | `ContractReader` | E1.1, E1.11 |
| `GenerateExamples` | Command | `application.design.command` | `ContractReader`, `NominalExampleDesigner`, `ApiExamplesWriter`, `SubmitProposal` of `application.proposal.api` | E1.2, E1.5, E1.8 |

`GenerateExamples` changes no aggregate of its own: it submits one proposal through Proposal and decision's open host service. It translates each `Example` into a review item draft (item key, technique) and the written file into a proposed file before the call: this translation is Test design's side of the Anti-Corruption Layer ([context-map.md](context-map.md) § Relationships).

## Value objects

Immutable records, equal by value, validated in their constructor (CONTRIBUTING.md § Where code belongs).

| Value object | Holds | Rule it guards |
| --- | --- | --- |
| `ContractDocument` | file name, content as text | Neither is empty. |
| `RestContract` | API name, API version, operations | A first-class collection: at least one operation, operation keys unique. Built only by `ContractReader`. |
| `ContractOperation` | `OperationKey`, parameters, optional request body, nominal response | The nominal response is the operation's first declared success response (2xx). |
| `ResponseSpec` | status, media type, schema, declared examples | Status is kept as text, as APIExamples `v1alpha1` requires. |
| `SchemaSpec` | type, format, enumeration, example, properties, required properties, items | What the designer reads to resolve a value; no parser type. |
| `Technique` | one of `nominal` | The technique that produced an example (E1.2). Later techniques (declared errors, boundaries, partitions) add values. |
| `ValueOrigin` | one of `contract`, `generators.format` v1 | The origin kept for every resolved value (E1.8). |
| `Example` | `OperationKey`, example name, request (parameters, optional body), response (status, media type, body), `Technique`, value origins | The example name is the technique's name (`nominal`): one nominal example per operation, so the name is unique within the operation. |
| `ExampleSet` | the examples of one contract | A first-class collection: one example per operation key and technique. |
| `ApiSlug` | the API's file-name stem, derived from the API name and version | Lower-case, words joined by `-`; for « API Pastry 2.0 » it is `api-pastry-2.0` (story #23, example 1). The scenarios pin the derivation. |
| `ExamplesFileName` | `examples/<ApiSlug>.examples.yaml` | The output layout of PRD §10. |

The technique cannot be written inside the APIExamples file: `v1alpha1` forbids extra properties on an example, its request and its response. It is carried by the example name in the file and by the review item's provenance in Proposal and decision, where the review shows it (AC-01).

## Domain service

| Domain service | Does | Rule |
| --- | --- | --- |
| `NominalExampleDesigner` | Designs one `nominal` example per operation of a `RestContract` and returns the `ExampleSet` | Pure and deterministic: no clock, randomness or I/O. Each value follows the resolution order of PRD §9: rank 1, the contract (a declared example of the operation or the media type, then the schema's `example`, then its first `enum` value); when the contract gives none, rank 5, `generators.format` v1 with a fixed seed until team configuration exists (E1.7). Ranks 2, 3, 4 and 6 are out of this story. The response conforms to the operation's response schema (AC-01). |

## Gateways

Interfaces the application calls, implemented in `foundry-infrastructure`, wired in `foundry-app` (AGENTS.md § Architecture rules). No external type in their signature.

| Gateway | Layer and package | Asks | Implementation |
| --- | --- | --- | --- |
| `ContractReader` | Application, `application.design.port` | « Read this contract document as a REST contract. » Returns a `RestContract`, or refuses with `ContractNotSupported` | `infrastructure.openapi`: the Anti-Corruption Layer over swagger-parser. It checks the root field first: only `openapi: 3.x` passes; `asyncapi`, `swagger: 2.0` and any other document are refused with the message naming the supported contracts, REST (OpenAPI 3.x) (E1.11, PRD scope). |
| `ApiExamplesWriter` | Application, `application.design.port` | « Write these examples as the APIExamples `v1alpha1` file of this API. » Returns the file content as text | `infrastructure.yaml`: `apiVersion: mocks.microcks.io/v1alpha1`, `kind: APIExamples`, `metadata.name` and `metadata.version` from the contract's API name and version, operations keyed by `OperationKey`, `response.status` written as a string, stable key order so the bytes are reproducible. |

`SubmitProposal` is not a gateway of this context: it is the open host service Proposal and decision publishes in `application.proposal.api`, which other contexts call directly (CONTRIBUTING.md § Where code belongs, row « Contract used by another context »).

## Refusals

| Refusal | Raised by | Message |
| --- | --- | --- |
| `ContractNotSupported` | `ContractReader` | Names the supported contracts, REST (OpenAPI 3.x); French text « seuls les contrats REST (OpenAPI 3.x) sont pris en charge » (AC-04). The core returns the reason; the text lives in the message files (CONTRIBUTING.md § Naming). |

## Components

```mermaid
flowchart LR
  InspectContract[InspectContract: Query] --> ContractReader[ContractReader: Gateway]
  GenerateExamples[GenerateExamples: Command] --> ContractReader
  GenerateExamples --> NominalExampleDesigner[NominalExampleDesigner: Domain Service]
  GenerateExamples --> ApiExamplesWriter[ApiExamplesWriter: Gateway]
  GenerateExamples --> SubmitProposal[SubmitProposal: Command]
  ContractReader --> RestContract[RestContract: Value Object]
  ContractReader --> ContractDocument[ContractDocument: Value Object]
  InspectContract --> ContractOverview[ContractOverview: Read Model]
  NominalExampleDesigner --> RestContract
  NominalExampleDesigner --> ExampleSet[ExampleSet: Value Object]
  ExampleSet --> Example[Example: Value Object]
  Example --> Technique[Technique: Value Object]
  Example --> ValueOrigin[ValueOrigin: Value Object]
  ApiExamplesWriter --> ExamplesFileName[ExamplesFileName: Value Object]
  ExamplesFileName --> ApiSlug[ApiSlug: Value Object]
  SubmitProposal --> ProposalSubmitted[ProposalSubmitted: Domain Event]
```

`SubmitProposal` and `ProposalSubmitted` belong to Proposal and decision; they appear here as the call that ends `GenerateExamples`.
