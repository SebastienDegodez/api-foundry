# Tactical design — Test design

Context: Test design (`design`, Core). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/design.md](../domain/event-model/design.md).

Test design is a pure, deterministic domain: the same contract gives the same examples and the same file bytes (E1.7, CONTRIBUTING.md § Domain changes). No identity changes state here, so the context holds **no aggregate and no repository**.

## Use cases

| Use case | Kind | Package | Calls | PRD |
| --- | --- | --- | --- | --- |
| `InspectContract` | Query | `application.design.query` | `ContractReader` | E1.1, E1.11 |
| `GenerateExamples` | Command | `application.design.command` | `RetrieveGenerationSettings` of `application.teamcontext.api`, `ContractReader`, `NominalExampleDesigner`, `ApiExamplesWriter`, `SubmitProposal` of `application.proposal.api` | E1.2, E1.5, E1.7, E1.8, E1.16 |

`GenerateExamples` first asks Team context for the generation settings of the caller's team space (`RetrieveGenerationSettings`, [teamcontext.md](teamcontext.md) § Published contract): the `Seed`, the `ExamplesMode` and the language of the space. Without a seed in `.foundry/config.yaml` the generation is refused with `SeedMissing` before the contract is read, and nothing is submitted (E1.7, story #32 AC-03). Test design translates the settings into a `ValueResolution` (§ Domain service): rank 1 the contract, rank 5 `generators.format` v1 drawing, keyed by the seed, from the `DrawSource` port (story #16, § Gateways). The same contract, seed and mode give the same values and the same bytes (§11 Reproductibilité, story #16 AC-04).

`GenerateExamples` changes no aggregate of its own: it submits one proposal through Proposal and decision's open host service. It translates each `Example` into a `ReviewItemDraft` (operation: its `OperationKey`, item name: the example name, technique: its `Technique` as text, values: one `ValueDraft` per `ValueTrace` — path, value, origin as text —, notes: one `NoteDraft` per `ValueNote`) and the written file into a `SubmittedFile` (repository path: the `ExamplesFileName`, content: the file text) before the call; the subject is the contract's API name and version and the `ApiSlug` text. `ReviewItemDraft` and `SubmittedFile` are the published records of `application.proposal.api` ([proposal.md](proposal.md) § Published contract): Test design uses no type of `domain.proposal`. This translation is Test design's side of the Anti-Corruption Layer ([context-map.md](context-map.md) § Relationships).

## Value objects

Immutable records, equal by value, validated in their constructor (CONTRIBUTING.md § Where code belongs).

| Value object | Holds | Rule it guards |
| --- | --- | --- |
| `ContractDocument` | document name, content as text | Neither is empty. Source-neutral: an uploaded file today, a contract read from Microcks later (#29). |
| `RestContract` | `ApiIdentity` (API name, API version), `ContractPaths` (the `ContractOperations` and the `UnresolvedReferences`) | Built only by `ContractReader`. `ContractOperations` is a first-class collection: at least one operation, else `ContractWithoutOperation`; operation keys unique, else `DuplicateOperation`. |
| `ContractOperation` | `OperationKey`, `OperationSpec`: a `RequestSpec` (`ParameterSpecs`, optional body `SchemaSpec`) and the `ResponseSpecs` (every response the contract declares, in contract order) | Its nominal response is the first declared success response (2xx). |
| `ResponseSpec` | status, optional `DeclaredContent`: `MediaType` and `BodySpec` (optional schema, `DeclaredExamples`) | Status is kept as text, as APIExamples `v1alpha1` requires. |
| `SchemaSpec` | `DeclaredValues` (example, `EnumeratedValues`), `SchemaStructure`: `SchemaType` (type, format) and `SchemaMembers` (`Properties` by name in contract order with their required names, optional items `SchemaSpec`), `SchemaConstraints` | What the designer reads to resolve a value; no parser type. |
| `UnresolvedReference` | the reference as written (`#/components/schemas/Adress`), the `OperationKey` where it appears | A reference the reader could not resolve; the contract is still read. No scenario of story #23 reads it. |
| `Technique` | one of `nominal` | The technique that produced an example (E1.2). Later techniques (declared errors, boundaries, partitions) add values. |
| `ValueRank` | one of the six ranks of PRD §9: `contract` 1, `gherkin` 2, `dictionary` 3, `memory` 4, `generators` 5, `ai` 6 | The order of the resolution: a lower rank wins (E1.8). |
| `ValueOrigin` | its `ValueRank` and the source as text: `contract`, `generators.format v1` (the `AlgorithmRef` text) | The origin kept for every resolved value (E1.8, E1.12). Later ranks add their source (`dictionary pastry-names.csv` with #55, the scenario with #18). |
| `ValuePath` | where a value sits in an example: `request.parameters.name`, `request.body.customer.email`, `response.body[0].price` | Built by the designer from the parameter, body and property names; an array element is written with its index. |
| `ValueField` | the `OperationKey`, the `ValuePath`, the field name, its `SchemaSpec`, the value an enclosing declared example gives it | What a `ValueSource` is asked about. |
| `ResolvedValue` | `ExampleValue`, `ValueOrigin` | The answer of one source. |
| `ValueTrace` | `ValuePath`, `ExampleValue`, `ValueOrigin` | One resolved value of an example and where it came from (E1.8): what the review shows (story #16 mock-up, Review zones 3 and 5). |
| `ValueNote` | `ValuePath`, a reason: `NoRequiredField` | Something the generation reports about a value instead of hiding it: in required-only mode an object without required property gives `{}` (story #16, example 3). |
| `ValueTraces` | the `ValueTrace` and `ValueNote` values of one example, in the order the designer met them | Equal by value: two generations with the same seed give equal traces (AC-04). |
| `ValueLanguage` | one of `fr` (country `FR`, currency `EUR`), `en` (country `US`, currency `USD`) | The language and country the name, postal code, phone, country and currency generators follow; translated from the space's language (§9 table). |
| `SchemaConstraints` | `NumericRange` (minimum, maximum, each with its exclusive flag; `multipleOf`), optional pattern | What a generator must respect (§9: « Respecte toutes les contraintes déclarées »). |
| `Properties` | the property schemas by name, in contract order, and the names the object requires | A required-only example keeps only the required names (E1.16). |
| `Example` | `ExampleKey`, `ExampleExchange` (request: parameters, optional body; response: status, media type, body), `ValueTraces` | The example name is the technique's name (`nominal`): one nominal example per operation, so the name is unique within the operation. |
| `ExampleSet` | the examples of one contract | A first-class collection: one example per operation key and technique. |
| `ApiSlug` | the API's file-name stem, derived from the API name and version | Lower-case, words joined by `-`; for « API Pastry 2.0 » it is `api-pastry-2.0` (story #23, example 1). The scenarios pin the derivation. |
| `ExamplesFileName` | `examples/<ApiSlug>.examples.yaml` | The output layout of PRD §10. |

The technique cannot be written inside the APIExamples file: `v1alpha1` forbids extra properties on an example, its request and its response. It is carried by the example name in the file and by the review item's provenance in Proposal and decision, where the review shows it (AC-01).

## Domain service

| Domain service | Does | Rule |
| --- | --- | --- |
| `NominalExampleDesigner` | Designs one `nominal` example per operation of a `RestContract` with a `ValueResolution` and returns the `ExampleSet` | Pure and deterministic: no clock, randomness or I/O. Each value follows the `ValueResolution`; the response conforms to the operation's response schema (story #23 AC-01). |
| `ValueResolution` | The chain of PRD §9 for one generation: the `ExamplesMode` and the `ValueSource` of each available rank, asked in rank order; the first answer wins and its `ValueOrigin` is kept in the example's `ValueTraces` (E1.8) | One source per rank. Built from the seed, the mode, the `ValueLanguage` and the `DrawSource`: today `ContractValues` (rank 1) and `FormatGenerators` (rank 5). A later rank is one more `ValueSource` added to the chain (`with`): #18 adds rank 2, #55 rank 3; the chain sorts by rank, so no caller changes. |
| `ValueSource` | One rank of PRD §9: its `ValueRank` and the `ResolvedValue` it gives a `ValueField`, or none | Public in `domain.design` so that the stories of ranks 2, 3, 4 and 6 implement it; pure: what a source needs (a dictionary, a scenario) is given to it when the chain is built. Consumers: #18 (rank 2), #55 (rank 3). **Evolution rule:** additions only; `ValueField` gains fields, never changes one. |
| `ContractValues` | `ValueSource` of rank 1, origin `contract` | The value an enclosing declared example gives the field (the operation's or media type's example, then a member of the enclosing object's or array's example), then the schema's `example`, then its first `enum` value. |
| `FormatGenerators` | `ValueSource` of rank 5, `generators.format` v1, origin `generators.format v1` | The v1 table of PRD §9, first match wins: a declared `pattern`; format `email`, `uuid`, `date`, `date-time`, `uri`, `ipv4`; name `*email*`, `iban`, `siret`, `siren`, `phone`/`telephone`, `firstName`, `lastName`, `zip`/`postalCode`, `country`, `currency` (strings only); a `number` or `integer` within its `SchemaConstraints`. Fictitious values only: `example.com`, `192.0.2.0/24`, ARCEP `01 99 00` and US `555-01xx` phone ranges. Each value is made of `Draws` keyed (`FieldDraws`, `DrawKey`) by the seed, the `AlgorithmRef` and the field (operation key and `ValuePath`) and taken from the `DrawSource` port, never from a clock nor from `java.util.Random`: same seed, same values (NFR-007). A pattern it cannot generate, or a range without a multiple, gives no value: the next rank is asked. |

Objects and arrays are composed by the designer, not by a source: an object without a value of its own is made of its properties' values, an array of its items' values. In complete mode a declared example of an object is taken whole (story #23 behaviour, bytes unchanged). In required-only mode (`ExamplesMode`, E1.16) an object is always composed from its required properties only, each taking the member of the enclosing declared example as its contract value; an object that requires nothing gives `{}` and a `ValueNote` `NoRequiredField`. Splitting a declared example into members reads its JSON text inside the domain (`JsonText`), with no library.

## Gateways

Interfaces the application calls, implemented in `foundry-infrastructure`, wired in `foundry-app` (AGENTS.md § Architecture rules). No external type in their signature.

| Gateway | Layer and package | Asks | Implementation |
| --- | --- | --- | --- |
| `ContractReader` | Application, `application.design.port` | « Read this contract document as a REST contract. » Takes a `ContractDocument`; returns a `RestContract`, or refuses with `ContractNotSupported`, `ContractWithoutOperation` or `DuplicateOperation` | `infrastructure.openapi`: the Anti-Corruption Layer over swagger-parser. It checks the root field first: only `openapi: 3.x` passes; `asyncapi`, `swagger: 2.0` and any other document are refused with the message naming the supported contracts, REST (OpenAPI 3.x) (E1.11, PRD scope). |
| `ApiExamplesWriter` | Application, `application.design.port` | « Write these examples as the APIExamples `v1alpha1` file of this API. » Returns the file content as text | `infrastructure.yaml`: `apiVersion: mocks.microcks.io/v1alpha1`, `kind: APIExamples`, `metadata.name` and `metadata.version` from the contract's API name and version, operations keyed by `OperationKey`, `response.status` written as a string, stable key order so the bytes are reproducible. |
| `DrawSource` | Domain, `domain.design` (passed by `GenerateExamplesHandler` to `ValueResolution`) | « Give me the draws of this key. » Takes a `DrawKey` (the `Seed` and a subject: the `AlgorithmRef`, operation key and `ValuePath` of one field); returns `Draws`: `below(bound)`, a whole number from 0 to the bound excluded, every one as likely; `anyLong()`, 64 drawn bits; `oneOf(choices)`. The same key always gives the same draws (§11 Reproductibilité, E1.7) | `infrastructure.draws.DigestDrawSource`: SHA-256 in counter mode, block `n` = `SHA-256(n as 8 bytes ‖ key text in UTF-8)`, read as unsigned 32-bit words; `below` rejects the words at or above the largest multiple of the bound (no modulo bias). Stable across platforms and Java versions. The domain and the application never use `java.util.Random`, `ThreadLocalRandom`, `SplittableRandom`, `SecureRandom`, `java.util.random` or `Math.random`: `ArchitectureTest.theCoreDrawsOnlyThroughTheDrawSourcePort` fails the build otherwise. Tests of the core use a SplitMix64 test double (`SeededDrawSource`). |

### Contract loading: inputs and outputs for its named consumers

The research names two later consumers of contract loading. `ContractReader` carries what they need now; nothing is built for them in this story.

| Consumer | Needs | Covered by |
| --- | --- | --- |
| #29 Microcks contracts | read a contract Microcks already imported, show its operations, generate from it | the input `ContractDocument` is source-neutral: #29 adds its own source of documents and passes what it reads to the same `ContractReader`; the output feeds `ContractOverview` and `GenerateExamples` unchanged |
| #25 contract audit | an unresolved reference with the operation that holds it (validity); every declared response of an operation (missing error responses); the declared examples (absent examples); the schema property names (inconsistent naming) | `RestContract` keeps every declared response of each `ContractOperation` (`ResponseSpec`: status, media type, schema, declared examples), the `SchemaSpec` properties, and the `UnresolvedReference` values, instead of refusing a contract with an unresolved reference |

**Layer:** Application, `application.design.port`, implemented in `infrastructure.openapi`. Both consumers read contracts inside Test design's contract model. A consumer placed in another context never calls `application.design.port`: it would reach contract loading through `application.design.api`, as published records with the same fields (CONTRIBUTING.md § Where code belongs, row « Contract used by another context »).
**Evolution rule:** additions only; a reader ignores what it does not know; no field changes meaning or is removed.

`SubmitProposal` is not a gateway of this context: it is the open host service Proposal and decision publishes in `application.proposal.api`, which other contexts call directly (CONTRIBUTING.md § Where code belongs, row « Contract used by another context »).

## Refusals

| Refusal | Raised by | Message |
| --- | --- | --- |
| `SeedMissing` | `RetrieveGenerationSettings` (Team context) | Passed on unchanged: names the file `.foundry/config.yaml` and the key `seed` ([teamcontext.md](teamcontext.md) § Refusals). |
| `ContractNotSupported` | `ContractReader` | Names the supported contracts, REST (OpenAPI 3.x); French text « seuls les contrats REST (OpenAPI 3.x) sont pris en charge » (AC-04). The core returns the reason; the text lives in the message files (CONTRIBUTING.md § Naming). |
| `ContractWithoutOperation` | `ContractOperations`, while `ContractReader` builds the `RestContract` | HTTP 422. « the contract declares no operation »; French text « le contrat ne déclare aucune opération ». |
| `DuplicateOperation` | `ContractOperations`, while `ContractReader` builds the `RestContract` | HTTP 422, with the `OperationKey` declared twice. « the contract declares the operation {0} twice »; French text « le contrat déclare deux fois l'opération {0} ». |

## Components

```mermaid
flowchart LR
  InspectContract[InspectContract: Query] --> ContractReader[ContractReader: Gateway]
  GenerateExamples[GenerateExamples: Command] --> ContractReader
  GenerateExamples --> NominalExampleDesigner[NominalExampleDesigner: Domain Service]
  GenerateExamples --> ApiExamplesWriter[ApiExamplesWriter: Gateway]
  GenerateExamples --> SubmitProposal[SubmitProposal: Command]
  GenerateExamples --> RetrieveGenerationSettings[RetrieveGenerationSettings: Query]
  ContractReader --> RestContract[RestContract: Value Object]
  ContractReader --> ContractDocument[ContractDocument: Value Object]
  RestContract --> ContractOperation[ContractOperation: Value Object]
  RestContract --> UnresolvedReference[UnresolvedReference: Value Object]
  ContractOperation --> ResponseSpec[ResponseSpec: Value Object]
  InspectContract --> ContractOverview[ContractOverview: Read Model]
  NominalExampleDesigner --> RestContract
  NominalExampleDesigner --> ExampleSet[ExampleSet: Value Object]
  ExampleSet --> Example[Example: Value Object]
  Example --> Technique[Technique: Value Object]
  Example --> ValueTraces[ValueTraces: Value Object]
  ValueTraces --> ValueTrace[ValueTrace: Value Object]
  ValueTraces --> ValueNote[ValueNote: Value Object]
  ValueTrace --> ValueOrigin[ValueOrigin: Value Object]
  NominalExampleDesigner --> ValueResolution[ValueResolution: Domain Service]
  ValueResolution --> ContractValues[ContractValues: Domain Service]
  ValueResolution --> FormatGenerators[FormatGenerators: Domain Service]
  FormatGenerators --> ValueLanguage[ValueLanguage: Value Object]
  ApiExamplesWriter --> ExamplesFileName[ExamplesFileName: Value Object]
  ExamplesFileName --> ApiSlug[ApiSlug: Value Object]
  GenerateExamples --> ReviewItemDraft[ReviewItemDraft: Value Object]
  GenerateExamples --> SubmittedFile[SubmittedFile: Value Object]
  SubmitProposal --> ProposalSubmitted[ProposalSubmitted: Domain Event]
```

`SubmitProposal`, its published records `ReviewItemDraft` and `SubmittedFile`, and `ProposalSubmitted` belong to Proposal and decision; they appear here as the call that ends `GenerateExamples`. `RetrieveGenerationSettings` belongs to Team context; it appears here as the call that opens `GenerateExamples`.
