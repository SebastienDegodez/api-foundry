# Tactical design — Test design

Context: Test design (`design`, Core). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/design.md](../domain/event-model/design.md).

Test design is a pure, deterministic domain: the same contract gives the same examples and the same file bytes (E1.7, CONTRIBUTING.md § Domain changes). No identity changes state here, so the context holds **no aggregate and no repository**.

## Use cases

| Use case | Kind | Package | Calls | PRD |
| --- | --- | --- | --- | --- |
| `InspectContract` | Query | `application.design.query` | `ContractReader` | E1.1, E1.11 |
| `GenerateExamples` | Command | `application.design.command` | `RetrieveGenerationSeed` of `application.teamcontext.api`, `ContractReader`, `ExampleDesigner`, `ApiExamplesWriter`, `SubmitProposal` of `application.proposal.api` | E1.2, E1.4, E1.5, E1.7, E1.8, E1.17 |

`GenerateExamples` first asks Team context for the seed of the caller's team space (`RetrieveGenerationSeed`, [teamcontext.md](teamcontext.md) § Published contract): without a seed in `.foundry/config.yaml` the generation is refused with `SeedMissing` before the contract is read, and nothing is submitted (E1.7, story #32 AC-03). No value of story #23 comes from rank 5 of PRD §9, so the seed decides no byte yet: two generations of the same contract are identical by construction, and the byte-for-byte test of story #32 (AC-02) guards it. `generators.format` v1 will draw its values from this seed when its story builds rank 5.

`GenerateExamples` changes no aggregate of its own: it submits one proposal through Proposal and decision's open host service. It translates each `Example` into a `ReviewItemDraft` (operation: its `OperationKey`, item name: the example name, technique: its `Technique` as text), each `DesignNotice` into a `SubmittedNotice` (operation: its `OperationKey`, reason: its `DesignNoticeReason` as text, `NoDeclaredErrorResponse` or `StreamingNotDescribed`) and the written file into a `SubmittedFile` (repository path: the `ExamplesFileName`, content: the file text) before the call; the subject is the contract's API name and version and the `ApiSlug` text. `ReviewItemDraft`, `SubmittedNotice` and `SubmittedFile` are the published records of `application.proposal.api` ([proposal.md](proposal.md) § Published contract): Test design uses no type of `domain.proposal`. This translation is Test design's side of the Anti-Corruption Layer ([context-map.md](context-map.md) § Relationships).

## Value objects

Immutable records, equal by value, validated in their constructor (CONTRIBUTING.md § Where code belongs).

| Value object | Holds | Rule it guards |
| --- | --- | --- |
| `ContractDocument` | document name, content as text | Neither is empty. Source-neutral: an uploaded file today, a contract read from Microcks later (#29). |
| `RestContract` | `ApiIdentity` (API name, API version), `ContractPaths` (the `ContractOperations` and the `UnresolvedReferences`) | Built only by `ContractReader`. `ContractOperations` is a first-class collection: at least one operation, else `ContractWithoutOperation`; operation keys unique, else `DuplicateOperation`. |
| `ContractOperation` | `OperationKey`, `OperationSpec`: a `RequestSpec` (`ParameterSpecs`, optional body `SchemaSpec`) and the `ResponseSpecs` (every response the contract declares, in contract order) | Its nominal response is the first declared success response (2xx). |
| `ResponseSpec` | status, optional `DeclaredContent`: `MediaType` and `BodySpec` (optional schema, `DeclaredExamples`) of its first declared media type, and every `MediaType` it declares, in contract order | Status is kept as text, as APIExamples `v1alpha1` requires. The media types tell whether the contract describes a stream (`text/event-stream`, #83); a response built with its content alone declares that content's media type only. |
| `SchemaSpec` | `DeclaredValues` (example, `EnumeratedValues`), `SchemaStructure`: `SchemaType` (type, format, pattern) and `SchemaMembers` (`Properties` by name in contract order, each with its schema and whether it is required; optional items `SchemaSpec`) | What the designer reads to resolve a value and to violate a constraint; no parser type. The pattern is kept as written in the contract (#10). |
| `UnresolvedReference` | the reference as written (`#/components/schemas/Adress`), the `OperationKey` where it appears | A reference the reader could not resolve; the contract is still read. No scenario of story #23 reads it. |
| `Technique` | one of `nominal`, `declared-error`, `constraint-negative` | The technique that produced an example (E1.2, E1.17). Later techniques (boundaries, partitions, #12) add values. |
| `ValueOrigin` | one of `contract`, `generators.format` v1 | The origin kept for every resolved value (E1.8). |
| `ExampleKey` | `OperationKey`, example name | Identifies an example. The name is unique within the operation; each technique names its examples with its own prefix (§ Example names), so two techniques never produce the same name. |
| `Example` | `ExampleKey`, `Technique`, request (parameters, optional body), response (status, media type, body), value origins | One example of an operation, produced by one technique. |
| `ExampleSet` | the examples of one contract | A first-class collection: no `ExampleKey` twice. |
| `FieldPath` | the property names from the request body root to a field (`customer.email`); empty for the body itself | Written with `.` between names. |
| `ConstraintViolation` | `FieldPath`, the violated `Constraint` (one of `type`, `format`, `pattern`, `required`), the violating value, or none for `required` (the field is omitted) | One negative example per violation (E1.17). |
| `DesignNotice` | `OperationKey`, `DesignNoticeReason` (one of `NoDeclaredErrorResponse`, `StreamingNotDescribed`) | What the design reports instead of inventing: an operation that declares no error response gets no error example and one notice (E1.2, #10 AC-03); an operation offering a stream the contract does not describe gets no streaming example and one notice (E1.4, #83 AC-03). An operation may carry both, in that order. The core returns the reason; the entry point picks the message (« aucune réponse d'erreur déclarée », « réponse en streaming non prise en charge : le contrat ne décrit pas le flux »). |
| `ExampleDesign` | an `ExampleSet` and the `DesignNotice` values, in contract order | The outcome of one design of a contract. |
| `ApiSlug` | the API's file-name stem, derived from the API name and version | Lower-case, words joined by `-`; for « API Pastry 2.0 » it is `api-pastry-2.0` (story #23, example 1). The scenarios pin the derivation. |
| `ExamplesFileName` | `examples/<ApiSlug>.examples.yaml` | The output layout of PRD §10. |

The technique cannot be written inside the APIExamples file: `v1alpha1` forbids extra properties on an example, its request and its response. It is carried by the prefix of the example name in the file (§ Example names) and by the review item's provenance in Proposal and decision, where the review shows it (story #23 AC-01, story #10 AC-01).

## Domain services

| Domain service | Does | Rule |
| --- | --- | --- |
| `ExampleDesigner` | Designs the examples of a `RestContract` with an ordered list of `ExampleTechnique` and returns the `ExampleDesign` | For each operation in contract order, each technique in list order adds its examples; an example whose request asks for a stream the operation does not describe is left out, whatever technique designed it (§ OpenAI-compatible contracts and streaming). The standard list is `nominal`, then `declared-error`; #12 appends `boundary.values` and `equivalence.partitions` to the list, with no other change to the designer. Pure and deterministic. |
| `ExampleTechnique` | The extension point of the test design techniques: « design the examples of this operation », zero or more | Implemented by each technique; a technique prefixes the names of its examples (§ Example names). Pure and deterministic. |
| `DeclaredErrorDesigner` | The `ExampleTechnique` of declared error responses (E1.2) and of the negatives they receive (E1.17) | See § Declared errors and negatives. Never adds an example for a status the operation does not declare. |
| `NominalExampleDesigner` | The `ExampleTechnique` of the `nominal` example: one per operation; also designs the nominal `ExampleSet` of a `RestContract` alone | Pure and deterministic: no clock, randomness or I/O. Each value follows the resolution order of PRD §9: rank 1, the contract (a declared example of the operation or the media type, then the schema's `example`, then its first `enum` value); when the contract gives none, no value (rank 5, `generators.format` v1 from the team's seed, comes with its own story; E1.7). Ranks 2 to 6 are out of stories #23, #32 and #10. The response conforms to the operation's response schema (AC-01). |

### Declared errors and negatives (story #10)

- **Error response:** a declared response whose status is three digits starting with `4` or `5`. `default` and ranges (`4XX`) are not error responses: they have no status an example can reproduce.
- **Validation error response:** the first declared `400`, else the first declared `422`. #12 attaches its invalid partitions and out-of-bound values to the same response (PRD §8, `equivalence.partitions`).
- **Negatives (`constraint-negative`, E1.17):** one `ConstraintViolation` per constraint of the request body schema, walked from the root through the object properties in contract order: for each field, `type` (a value of another JSON type), `format` (only for formats with a known invalid value: `email` gives `claire.martin`, `date`, `date-time`, `uuid`, `uri`, `ipv4`, `ipv6`), `pattern` (the first of `!`, `0`, `a`, empty text that the pattern does not match), then `required` for a property its object requires (the property is omitted). Each negative takes the nominal request with that one field changed, and the validation error response with its nominal payload.
- **Declared errors (`declared-error`, E1.2):** every other error response, in contract order, gets one example: the nominal request whose path parameters (named in the `OperationKey` path template) take a value absent from the contract, and that response with its nominal payload. A string takes `unknown-<parameter>-<status>`, an integer or number `999<status>`; when that value is declared for the parameter (example or enumeration), the next candidate is taken. The status in the value keeps two error examples of one operation distinct. The validation error response gets a `declared-error` example only when the request body has no constraint to violate.
- **Absence:** an operation without error response gets no `declared-error` and no `constraint-negative` example, and one `DesignNotice` `NoDeclaredErrorResponse` (AC-03). An operation with constraints but no validation error response gets no negative.
- **Out of this story:** constraints of the request parameters (their location and `required` flag are not read yet); `minimum`, `maximum`, lengths (#12).

### OpenAI-compatible contracts and streaming (story #83)

An OpenAI-compatible contract (chat completions, embeddings, models: the whole contract provided, PRD §14) is an OpenAPI 3.x contract like any other: `GenerateExamples` reads it with the same `ContractReader` and designs it with the same techniques; no technique is specific to a model provider (E1.4).

- **Nominal (E1.2, E1.8):** each operation gets its `nominal` example. A coherent completion (a `user` message in, an `assistant` message out, `finish_reason` `stop`) comes from the request and response examples the contract declares, rank 1 of PRD §9: Foundry writes no role, message or `finish_reason` of its own.
- **Provider errors (E1.2):** a declared `429` « quota exceeded » is an error response like any other and gets its `declared-error-429` example (§ Declared errors and negatives).
- **Offers streaming:** the operation's request body is an object whose property `stream` is a `boolean` (the OpenAI-compatible convention).
- **Describes the stream:** one of its responses declares the media type `text/event-stream`.
- **Streaming not described:** an operation that offers streaming without describing the stream gets one `DesignNotice` `StreamingNotDescribed`, and no example whose request body sets `stream` to `true` is designed for it, whatever the technique: a declared request example asking for the stream yields no example rather than a rewritten one (AC-03, « aucun comportement inventé »). Its other examples, whose request does not ask for the stream, are kept.
- **Out of this story:** an operation that describes the stream: its examples are designed as before and no notice is given; serving an event stream is not part of APIExamples `v1alpha1`.

### Example names

| Technique | Name | Example |
| --- | --- | --- |
| `nominal` | `nominal` | `nominal` |
| `declared-error` | `declared-error-<status>` | `declared-error-404` |
| `constraint-negative` | `negative-<constraint>-<FieldPath>`, `negative-<constraint>` for the body itself | `negative-format-customer.email`, `negative-required-customer.email` |

The name is the key of the example in the APIExamples file and the item name of its review item.

## Gateways

Interfaces the application calls, implemented in `foundry-infrastructure`, wired in `foundry-app` (AGENTS.md § Architecture rules). No external type in their signature.

| Gateway | Layer and package | Asks | Implementation |
| --- | --- | --- | --- |
| `ContractReader` | Application, `application.design.port` | « Read this contract document as a REST contract. » Takes a `ContractDocument`; returns a `RestContract`, or refuses with `ContractNotSupported`, `ContractWithoutOperation` or `DuplicateOperation` | `infrastructure.openapi`: the Anti-Corruption Layer over swagger-parser. It checks the root field first: only `openapi: 3.x` passes; `asyncapi`, `swagger: 2.0` and any other document are refused with the message naming the supported contracts, REST (OpenAPI 3.x) (E1.11, PRD scope). |
| `ApiExamplesWriter` | Application, `application.design.port` | « Write these examples as the APIExamples `v1alpha1` file of this API. » Returns the file content as text | `infrastructure.yaml`: `apiVersion: mocks.microcks.io/v1alpha1`, `kind: APIExamples`, `metadata.name` and `metadata.version` from the contract's API name and version, operations keyed by `OperationKey`, `response.status` written as a string, stable key order so the bytes are reproducible. |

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
| `SeedMissing` | `RetrieveGenerationSeed` (Team context) | Passed on unchanged: names the file `.foundry/config.yaml` and the key `seed` ([teamcontext.md](teamcontext.md) § Refusals). |
| `ContractNotSupported` | `ContractReader` | Names the supported contracts, REST (OpenAPI 3.x); French text « seuls les contrats REST (OpenAPI 3.x) sont pris en charge » (AC-04). The core returns the reason; the text lives in the message files (CONTRIBUTING.md § Naming). |
| `ContractWithoutOperation` | `ContractOperations`, while `ContractReader` builds the `RestContract` | HTTP 422. « the contract declares no operation »; French text « le contrat ne déclare aucune opération ». |
| `DuplicateOperation` | `ContractOperations`, while `ContractReader` builds the `RestContract` | HTTP 422, with the `OperationKey` declared twice. « the contract declares the operation {0} twice »; French text « le contrat déclare deux fois l'opération {0} ». |

## Components

```mermaid
flowchart LR
  InspectContract[InspectContract: Query] --> ContractReader[ContractReader: Gateway]
  GenerateExamples[GenerateExamples: Command] --> ContractReader
  GenerateExamples --> ExampleDesigner[ExampleDesigner: Domain Service]
  ExampleDesigner --> ExampleTechnique[ExampleTechnique: Domain Service]
  NominalExampleDesigner[NominalExampleDesigner: Domain Service] --> ExampleTechnique
  DeclaredErrorDesigner[DeclaredErrorDesigner: Domain Service] --> ExampleTechnique
  DeclaredErrorDesigner --> ConstraintViolation[ConstraintViolation: Value Object]
  ConstraintViolation --> FieldPath[FieldPath: Value Object]
  ExampleDesigner --> ExampleDesign[ExampleDesign: Value Object]
  ExampleDesign --> DesignNotice[DesignNotice: Value Object]
  GenerateExamples --> ApiExamplesWriter[ApiExamplesWriter: Gateway]
  GenerateExamples --> SubmitProposal[SubmitProposal: Command]
  GenerateExamples --> RetrieveGenerationSeed[RetrieveGenerationSeed: Query]
  ContractReader --> RestContract[RestContract: Value Object]
  ContractReader --> ContractDocument[ContractDocument: Value Object]
  RestContract --> ContractOperation[ContractOperation: Value Object]
  RestContract --> UnresolvedReference[UnresolvedReference: Value Object]
  ContractOperation --> ResponseSpec[ResponseSpec: Value Object]
  InspectContract --> ContractOverview[ContractOverview: Read Model]
  ExampleDesigner --> RestContract
  ExampleDesign --> ExampleSet[ExampleSet: Value Object]
  ExampleSet --> Example[Example: Value Object]
  Example --> ExampleKey[ExampleKey: Value Object]
  Example --> Technique[Technique: Value Object]
  Example --> ValueOrigin[ValueOrigin: Value Object]
  ApiExamplesWriter --> ExamplesFileName[ExamplesFileName: Value Object]
  ExamplesFileName --> ApiSlug[ApiSlug: Value Object]
  GenerateExamples --> ReviewItemDraft[ReviewItemDraft: Value Object]
  GenerateExamples --> SubmittedFile[SubmittedFile: Value Object]
  GenerateExamples --> SubmittedNotice[SubmittedNotice: Value Object]
  SubmitProposal --> ProposalSubmitted[ProposalSubmitted: Domain Event]
```

`SubmitProposal`, its published records `ReviewItemDraft`, `SubmittedFile` and `SubmittedNotice`, and `ProposalSubmitted` belong to Proposal and decision; they appear here as the call that ends `GenerateExamples`. `RetrieveGenerationSeed` belongs to Team context; it appears here as the call that opens `GenerateExamples`.
