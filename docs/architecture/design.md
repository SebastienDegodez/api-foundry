# Tactical design — Test design

Context: Test design (`design`, Core). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/design.md](../domain/event-model/design.md).

Test design is a pure, deterministic domain: the same contract gives the same examples and the same file bytes (E1.7, CONTRIBUTING.md § Domain changes). No identity changes state here, so the context holds **no aggregate and no repository**.

## Use cases

| Use case | Kind | Package | Calls | PRD |
| --- | --- | --- | --- | --- |
| `InspectContract` | Query | `application.design.query` | `ContractReader` | E1.1, E1.11 |
| `GenerateExamples` | Command | `application.design.command` | `RetrieveGenerationSeed` of `application.teamcontext.api`, `ContractReader`, `AlgorithmCatalog` (the `ExampleDesigner` of the selected techniques), `ApiExamplesWriter`, `SubmitProposal` of `application.proposal.api` | E1.2, E1.4, E1.5, E1.7, E1.8, E1.12, E1.17 |
| `LoadAlgorithmCatalog` | Query | `application.design.query` | `AlgorithmDeclarations` | E1.12, §8 |

`GenerateExamples` first asks Team context for the seed of the caller's team space (`RetrieveGenerationSeed`, [teamcontext.md](teamcontext.md) § Published contract): without a seed in `.foundry/config.yaml` the generation is refused with `SeedMissing` before the contract is read, and nothing is submitted (E1.7, story #32 AC-03). No value of story #23 comes from rank 5 of PRD §9, so the seed decides no byte yet: two generations of the same contract are identical by construction, and the byte-for-byte test of story #32 (AC-02) guards it. `generators.format` v1 will draw its values from this seed when its story builds rank 5.

`GenerateExamples` changes no aggregate of its own: it submits one proposal through Proposal and decision's open host service. It asks the `AlgorithmCatalog` for the `ExampleDesigner` of the selected techniques (§ Domain services), which returns one `ExampleDesign`. It translates each `Example` into a `ReviewItemDraft` (operation: its `OperationKey`, item name: the `ExampleName`, technique: its `Technique` code, algorithm: its `AlgorithmRef` when it has one), each `CoverageGap` into a `CoverageGapDraft` (operation, field, technique code, algorithm, reason code), each `DesignNotice` into a `SubmittedNotice` (operation: its `OperationKey`, reason: its `DesignNoticeReason` as text, `NoDeclaredErrorResponse` or `StreamingNotDescribed`) and the written file into a `SubmittedFile` (repository path: the `ExamplesFileName`, content: the file text) before the call; the subject is the contract's API name and version and the `ApiSlug` text. `ReviewItemDraft`, `CoverageGapDraft`, `SubmittedNotice` and `SubmittedFile` are the published records of `application.proposal.api` ([proposal.md](proposal.md) § Published contract): Test design uses no type of `domain.proposal`. This translation is Test design's side of the Anti-Corruption Layer ([context-map.md](context-map.md) § Relationships).

A `GenerateExamples` that selects no technique selects the standard techniques, `nominal` then `declared-error` (`Technique.standard()`), so stories #23 and #10 behave as before. The selection is a list of `Technique` codes; the entry point refuses an unknown code with `TechniqueNotSupported`.

`LoadAlgorithmCatalog` runs once, when Foundry starts: the composition root asks it for the `AlgorithmCatalog` that `GenerateExamples` uses. A duplicate `(identifier, version)` refuses it with `DuplicateAlgorithm` and Foundry does not start (§8, story #12 AC-04).

## Value objects

Immutable records, equal by value, validated in their constructor (CONTRIBUTING.md § Where code belongs).

| Value object | Holds | Rule it guards |
| --- | --- | --- |
| `ContractDocument` | document name, content as text | Neither is empty. Source-neutral: an uploaded file today, a contract read from Microcks later (#29). |
| `RestContract` | `ApiIdentity` (API name, API version), `ContractPaths` (the `ContractOperations` and the `UnresolvedReferences`) | Built only by `ContractReader`. `ContractOperations` is a first-class collection: at least one operation, else `ContractWithoutOperation`; operation keys unique, else `DuplicateOperation`. |
| `ContractOperation` | `OperationKey`, `OperationSpec`: a `RequestSpec` (`ParameterSpecs`, optional body `SchemaSpec`) and the `ResponseSpecs` (every response the contract declares, in contract order) | Its nominal response is the first declared success response (2xx); its validation error response is the first declared `400`, else the first declared `422`. |
| `ResponseSpec` | status, optional `DeclaredContent`: `MediaType` and `BodySpec` (optional schema, `DeclaredExamples`) of its first declared media type, and every `MediaType` it declares, in contract order | Status is kept as text, as APIExamples `v1alpha1` requires. The media types tell whether the contract describes a stream (`text/event-stream`, #83); a response built with its content alone declares that content's media type only. |
| `SchemaSpec` | `DeclaredValues` (example, `EnumeratedValues`), `SchemaStructure`: `SchemaType` (type, format) and `SchemaMembers` (`Properties` by name in contract order, each with its schema and whether it is required; optional items `SchemaSpec`), `SchemaConstraints` | What the techniques read to resolve a value, to vary it and to violate a constraint; no parser type. |
| `SchemaConstraints` | numeric range (minimum, maximum, each inclusive or exclusive), length range (minLength, maxLength), pattern | What the contract declares about a field's values, read by the ACL; none declared is a valid value (`SchemaConstraints.none()`). The catalogue algorithms vary them (#12); the pattern is kept as written and violated by the negatives (#10). |
| `RequestField` | where the field is (a parameter, or a property of the body), its `FieldPath`, its `SchemaSpec` | One scalar field of an operation's request: a parameter, or a property of an object body, nested properties written `customer.email`. Arrays are not walked. |
| `UnresolvedReference` | the reference as written (`#/components/schemas/Adress`), the `OperationKey` where it appears | A reference the reader could not resolve; the contract is still read. No scenario of story #23 reads it. |
| `Technique` | one of `nominal`, `declared-error`, `constraint-negative`, `boundary-values`, `equivalence-partitions`; each catalogue technique names the `AlgorithmRef` it runs | The technique that produced an example and the code a person selects (E1.2, E1.17). `declared-error` and `constraint-negative` select the same `ExampleTechnique`. Until team configuration exists, a catalogue technique runs version 1 of its algorithm. |
| `AlgorithmRef` | algorithm identifier, version (shared kernel, [context-map.md](context-map.md)) | Identifier not empty, version at least 1; written `boundary.values v1` (E1.12, §8). |
| `ExampleLabel` | the `Technique` and, for a catalogue technique, its `AlgorithmRef` | What every example and every coverage gap cites (E1.2, E1.12); its prefix (the algorithm identifier, else the technique code) starts the example names. |
| `ValueOrigin` | one of `contract`, `generators.format` v1 | The origin kept for every resolved value (E1.8). |
| `ExampleName` | the example's name within its operation | Prefixed by what produced it (§ Example names), so names are unique within an operation. The name also carries the technique in the APIExamples file. |
| `ExampleKey` | `OperationKey`, `ExampleName` | Identifies an example. Each technique names its examples with its own prefix (§ Example names), so two techniques never produce the same key. |
| `Example` | `ExampleKey`, `ExampleLabel`, request (parameters, optional body), response (status, media type, body), value origins | One example of an operation, produced by one technique. |
| `ExampleSet` | the examples of one contract | A first-class collection, in design order: no `ExampleKey` twice. |
| `FieldPath` | the property names from the request body root to a field (`customer.email`); empty for the body itself | Written with `.` between names. |
| `ConstraintViolation` | `FieldPath`, the violated `Constraint` (one of `type`, `format`, `pattern`, `required`), the violating value, or none for `required` (the field is omitted) | One negative example per violation (E1.17). |
| `DesignedValue` | a value (JSON text), its case (text used in the `ExampleName`), valid or invalid | What a catalogue algorithm answers for one field. |
| `CoverageGap` | `OperationKey`, field (`FieldPath` text, empty for the whole operation), `ExampleLabel`, `GapReason` | A field a catalogue technique could not cover (story #12 AC-03). |
| `GapReason` | one of `no-constraint`, `no-error-response` | `no-constraint`: the algorithm finds nothing to vary (« non couvert », AC-03); `no-error-response`: an invalid value exists but the operation declares no validation error response, so no invalid example is invented (E1.2). |
| `DesignNotice` | `OperationKey`, `DesignNoticeReason` (one of `NoDeclaredErrorResponse`, `StreamingNotDescribed`) | What the design reports about a whole operation instead of inventing: an operation that declares no error response gets no error example and one notice (E1.2, #10 AC-03); an operation offering a stream the contract does not describe gets no streaming example and one notice (E1.4, #83 AC-03). An operation may carry both, in that order. The core returns the reason; the entry point picks the message (« aucune réponse d'erreur déclarée », « réponse en streaming non prise en charge : le contrat ne décrit pas le flux »). |
| `ExampleDesign` | an `ExampleSet`, its `CoverageGap`s and its `DesignNotice`s, in design order | What techniques designed; two designs join in order (`plus`). |
| `DeclaredAlgorithm` | a `DesignAlgorithm` and its `AlgorithmSource` (the provider's class name) | One algorithm as `AlgorithmDeclarations` found it. |
| `ApiSlug` | the API's file-name stem, derived from the API name and version | Lower-case, words joined by `-`; for « API Pastry 2.0 » it is `api-pastry-2.0` (story #23, example 1). The scenarios pin the derivation. |
| `ExamplesFileName` | `examples/<ApiSlug>.examples.yaml` | The output layout of PRD §10. |

The technique cannot be written inside the APIExamples file: `v1alpha1` forbids extra properties on an example, its request and its response. It is carried by the prefix of the example name in the file (§ Example names) and by the review item's provenance in Proposal and decision, where the review shows it with its algorithm (story #23 AC-01, story #10 AC-01, story #12 AC-01, AC-02).

## Algorithm catalogue (story #12)

`AlgorithmCatalog` is built once at start-up and never changes while Foundry runs, so it is a first-class collection made by a factory, not an aggregate. It is the Read Model `LoadAlgorithmCatalog` answers, and `GenerateExamples` reads it.

| Element | Kind | Rule |
| --- | --- | --- |
| `DesignAlgorithm` | Domain interface (internal SPI) | A versioned algorithm of the catalogue: its `AlgorithmRef` and, for one field's `SchemaSpec`, the `DesignedValue`s to try, none when the field declares nothing it varies. Pure and deterministic. Implemented by public classes with a public no-argument constructor, declared explicitly in `META-INF/services/io.github.qa.foundry.domain.design.DesignAlgorithm` of the module that holds them. Not the public plugin contract: `foundry-plugin-api` (value generators) stays planned ([domain-model.md](../design/domain-model.md)). |
| `AlgorithmCatalog` | Read Model (first-class collection in `domain.design`), factory `of(declared algorithms)` | No two algorithms with the same `AlgorithmRef`: `DuplicateAlgorithm` names the reference and both sources (§8). Gives the `ExampleTechnique` of a `Technique` (`techniqueFor`) and the `ExampleDesigner` of a selection (`designerFor`: each technique once, in selection order); a technique whose algorithm is not declared is refused with `AlgorithmNotFound`. |
| `BoundaryValuesV1` | `DesignAlgorithm` `boundary.values v1` | For each declared minimum and maximum of a number or integer, the bound and the value one step outside it (`price` 0.01–999.99 → 0.01 and 999.99 valid, 0.00 and 1000.00 invalid); an exclusive bound gives the first value inside (valid) and the bound itself (invalid). The step is one unit of the bound's last decimal: 0.01 for 999.99, 1 for an integral bound. A valid value the other bound excludes (bounds a step or less apart: exclusive 0 and 1) is left out, so no value is both valid and invalid. For each declared minLength and maxLength of a string, strings of that length (valid) and of one character more outside (invalid), none below length 0 (`name` 2–30 → 2 and 30 valid, 1 and 31 invalid). Equal values appear once. No bound → no value. |
| `EquivalencePartitionsV1` | `DesignAlgorithm` `equivalence.partitions v1` | One representative per partition. An enumeration: its middle value (valid; S, M, L → M) and a value outside it (invalid): `X` before the last string value until it is outside (→ XL), the largest number plus one. A format among `email`, `uuid`, `date`, `date-time`: the field's nominal value when it has one (valid) and a fixed malformed value (invalid). A pattern: the field's nominal value when it matches (valid) and the first of a fixed list of candidates that does not match (invalid). Nothing of these → no value. |

## Domain services

| Domain service | Does | Rule |
| --- | --- | --- |
| `ExampleTechnique` | The one extension point of the test design techniques: for one `ContractOperation`, the `ExampleDesign` it designs (its examples, its coverage gaps, its notices) | Implemented by each technique; a technique prefixes the names of its examples (§ Example names). Pure and deterministic. |
| `ExampleDesigner` | Designs the examples of a `RestContract` with an ordered list of `ExampleTechnique` and returns the `ExampleDesign` | For each operation in contract order, each technique in list order adds its design; an example whose request asks for a stream the operation does not describe is left out, whatever technique designed it, and the operation gets the notice `StreamingNotDescribed` (§ OpenAI-compatible contracts and streaming). `ExampleDesigner.standard()` is `nominal`, then `declared-error`; `AlgorithmCatalog.designerFor` builds the list of a selection. Pure and deterministic. |
| `NominalExampleDesigner` | The `ExampleTechnique` of the `nominal` example: one per operation; also designs the nominal `ExampleSet` of a `RestContract` alone | Pure and deterministic: no clock, randomness or I/O. Each value follows the resolution order of PRD §9: rank 1, the contract (a declared example of the operation or the media type, then the schema's `example`, then its first `enum` value); when the contract gives none, no value (rank 5, `generators.format` v1 from the team's seed, comes with its own story; E1.7). Ranks 2 to 6 are out of stories #23, #32 and #10. The response conforms to the operation's response schema (AC-01). Reports nothing. |
| `DeclaredErrorDesigner` | The `ExampleTechnique` of declared error responses (E1.2) and of the negatives they receive (E1.17) | See § Declared errors and negatives. Never adds an example for a status the operation does not declare. |
| `ConstraintExampleDesigner` | The `ExampleTechnique` of a catalogue technique: its `ExampleLabel` and its `DesignAlgorithm`; walks every `RequestField` of the operation and makes one example per `DesignedValue` | The example's request is the nominal request with that one field set to the value (a body is rebuilt from its properties' nominal values); a valid value takes the nominal response, an invalid value the validation error response. A field without value → `CoverageGap` `no-constraint`; an invalid value without a validation error response → no example and one `CoverageGap` `no-error-response` for the field. A new catalogue technique is one more `DesignAlgorithm`, not a new designer. |

### Declared errors and negatives (story #10)

- **Error response:** a declared response whose status is three digits starting with `4` or `5`. `default` and ranges (`4XX`) are not error responses: they have no status an example can reproduce.
- **Validation error response:** the first declared `400`, else the first declared `422`. The invalid values of `boundary.values` and `equivalence.partitions` (#12) take the same response (PRD §8).
- **Negatives (`constraint-negative`, E1.17):** one `ConstraintViolation` per constraint of the request body schema, walked from the root through the object properties in contract order: for each field, `type` (a value of another JSON type), `format` (only for formats with a known invalid value: `email` gives `claire.martin`, `date`, `date-time`, `uuid`, `uri`, `ipv4`, `ipv6`), `pattern` (the first of `!`, `0`, `a`, empty text that the pattern does not match), then `required` for a property its object requires (the property is omitted). Each negative takes the nominal request with that one field changed, and the validation error response with its nominal payload.
- **Declared errors (`declared-error`, E1.2):** every other error response, in contract order, gets one example: the nominal request whose path parameters (named in the `OperationKey` path template) take a value absent from the contract, and that response with its nominal payload. A string takes `unknown-<parameter>-<status>`, an integer or number `999<status>`; when that value is declared for the parameter (example or enumeration), the next candidate is taken. The status in the value keeps two error examples of one operation distinct. The validation error response gets a `declared-error` example only when the request body has no constraint to violate.
- **Absence:** an operation without error response gets no `declared-error` and no `constraint-negative` example, and one `DesignNotice` `NoDeclaredErrorResponse` (AC-03). An operation with constraints but no validation error response gets no negative.
- **Out of this story:** constraints of the request parameters (their location and `required` flag are not read yet); `minimum`, `maximum` and lengths are varied by `boundary.values` (#12), not violated by negatives.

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
| `boundary-values`, `equivalence-partitions` | `<algorithm identifier> <FieldPath> <case>` | `boundary.values price 0.00`, `equivalence.partitions size XL` |

The name is the key of the example in the APIExamples file and the item name of its review item.

## Gateways

Interfaces the application calls, implemented in `foundry-infrastructure`, wired in `foundry-app` (AGENTS.md § Architecture rules). No external type in their signature.

| Gateway | Layer and package | Asks | Implementation |
| --- | --- | --- | --- |
| `ContractReader` | Application, `application.design.port` | « Read this contract document as a REST contract. » Takes a `ContractDocument`; returns a `RestContract`, or refuses with `ContractNotSupported`, `ContractWithoutOperation` or `DuplicateOperation` | `infrastructure.openapi`: the Anti-Corruption Layer over swagger-parser. It checks the root field first: only `openapi: 3.x` passes; `asyncapi`, `swagger: 2.0` and any other document are refused with the message naming the supported contracts, REST (OpenAPI 3.x) (E1.11, PRD scope). It reads minimum, maximum, `exclusiveMinimum` and `exclusiveMaximum` (OpenAPI 3.0 flags and 3.1 values), minLength, maxLength and pattern into `SchemaConstraints` (story #12). |
| `ApiExamplesWriter` | Application, `application.design.port` | « Write these examples as the APIExamples `v1alpha1` file of this API. » Returns the file content as text | `infrastructure.yaml`: `apiVersion: mocks.microcks.io/v1alpha1`, `kind: APIExamples`, `metadata.name` and `metadata.version` from the contract's API name and version, operations keyed by `OperationKey`, examples keyed by `ExampleName`, `response.status` written as a string, numbers written with their exact decimals (`0.00`, `1000.00`), stable key order so the bytes are reproducible. |
| `AlgorithmDeclarations` | Application, `application.design.port` | « Which algorithms are declared? » Returns the `DeclaredAlgorithm`s, in discovery order | `infrastructure.plugin`: `java.util.ServiceLoader` over `DesignAlgorithm`, reading the providers declared explicitly in `META-INF/services` (native-compatible: no classpath scan); the source of each is its provider class name. `ServiceLoader` appears nowhere else (`ArchitectureTest`). |

### Contract loading: inputs and outputs for its named consumers

The research names two later consumers of contract loading. `ContractReader` carries what they need now; nothing is built for them in this story.

| Consumer | Needs | Covered by |
| --- | --- | --- |
| #29 Microcks contracts | read a contract Microcks already imported, show its operations, generate from it | the input `ContractDocument` is source-neutral: #29 adds its own source of documents and passes what it reads to the same `ContractReader`; the output feeds `ContractOverview` and `GenerateExamples` unchanged |
| #25 contract audit | an unresolved reference with the operation that holds it (validity); every declared response of an operation (missing error responses); the declared examples (absent examples); the schema property names (inconsistent naming) | `RestContract` keeps every declared response of each `ContractOperation` (`ResponseSpec`: status, media type, schema, declared examples), the `SchemaSpec` properties, and the `UnresolvedReference` values, instead of refusing a contract with an unresolved reference |
| #10 declared errors and negatives | the declared error responses; type, format, pattern and required of each field | `ResponseSpecs` (every declared response), `SchemaSpec` type and format, `SchemaConstraints` pattern, `Properties` required names; its techniques plug in as `ExampleTechnique`s and report through `DesignNotice` |

**Layer:** Application, `application.design.port`, implemented in `infrastructure.openapi`. Both consumers read contracts inside Test design's contract model. A consumer placed in another context never calls `application.design.port`: it would reach contract loading through `application.design.api`, as published records with the same fields (CONTRIBUTING.md § Where code belongs, row « Contract used by another context »).
**Evolution rule:** additions only; a reader ignores what it does not know; no field changes meaning or is removed.

### Example model: one extension point for every technique

Stories #10 (declared errors, negatives per constraint) and #12 (boundary values, partitions) extend the example model the same way, so neither changes the other's code:

- a new `Technique` value, with its `AlgorithmRef` when it runs a catalogue algorithm;
- an `ExampleTechnique` for it, returning for each operation an `ExampleDesign` (its examples, its `CoverageGap`s, its `DesignNotice`s); a catalogue technique is a `ConstraintExampleDesigner` with a new `DesignAlgorithm`, found by `AlgorithmCatalog` through `ServiceLoader`;
- examples keyed by `ExampleKey` (`OperationKey`, `ExampleName`), the name prefixed by the technique, unique within an operation; labelled with `ExampleLabel`;
- what a technique cannot cover is a `CoverageGap` with a `GapReason` for a field, or a `DesignNotice` for a whole operation.

**Evolution rule:** additions only: a new technique, reason or algorithm never changes the meaning of an existing one; changing an algorithm's output requires a new version (CONTRIBUTING.md § Naming).

`SubmitProposal` is not a gateway of this context: it is the open host service Proposal and decision publishes in `application.proposal.api`, which other contexts call directly (CONTRIBUTING.md § Where code belongs, row « Contract used by another context »).

## Refusals

| Refusal | Raised by | Message |
| --- | --- | --- |
| `SeedMissing` | `RetrieveGenerationSeed` (Team context) | Passed on unchanged: names the file `.foundry/config.yaml` and the key `seed` ([teamcontext.md](teamcontext.md) § Refusals). |
| `ContractNotSupported` | `ContractReader` | Names the supported contracts, REST (OpenAPI 3.x); French text « seuls les contrats REST (OpenAPI 3.x) sont pris en charge » (story #23 AC-04). The core returns the reason; the text lives in the message files (CONTRIBUTING.md § Naming). |
| `ContractWithoutOperation` | `ContractOperations`, while `ContractReader` builds the `RestContract` | HTTP 422. « the contract declares no operation »; French text « le contrat ne déclare aucune opération ». |
| `DuplicateOperation` | `ContractOperations`, while `ContractReader` builds the `RestContract` | HTTP 422, with the `OperationKey` declared twice. « the contract declares the operation {0} twice »; French text « le contrat déclare deux fois l'opération {0} ». |
| `TechniqueNotSupported` | `Technique` (from a code) | Names the unknown technique code. |
| `DuplicateAlgorithm` | `AlgorithmCatalog` | Names the `AlgorithmRef` and both sources; Foundry does not start (§8, story #12 AC-04). The composition root writes the text from the message files. |
| `AlgorithmNotFound` | `AlgorithmCatalog` | Names the `AlgorithmRef` a technique needs and no declared algorithm provides. |

## Components

```mermaid
flowchart LR
  InspectContract[InspectContract: Query] --> ContractReader[ContractReader: Gateway]
  LoadAlgorithmCatalog[LoadAlgorithmCatalog: Query] --> AlgorithmDeclarations[AlgorithmDeclarations: Gateway]
  LoadAlgorithmCatalog --> AlgorithmCatalog[AlgorithmCatalog: Read Model]
  AlgorithmDeclarations --> DeclaredAlgorithm[DeclaredAlgorithm: Value Object]
  GenerateExamples[GenerateExamples: Command] --> ContractReader
  GenerateExamples --> AlgorithmCatalog
  AlgorithmCatalog --> ExampleDesigner[ExampleDesigner: Domain Service]
  ExampleDesigner --> ExampleTechnique[ExampleTechnique: Domain Service]
  NominalExampleDesigner[NominalExampleDesigner: Domain Service] --> ExampleTechnique
  DeclaredErrorDesigner[DeclaredErrorDesigner: Domain Service] --> ExampleTechnique
  ConstraintExampleDesigner[ConstraintExampleDesigner: Domain Service] --> ExampleTechnique
  DeclaredErrorDesigner --> ConstraintViolation[ConstraintViolation: Value Object]
  ConstraintViolation --> FieldPath[FieldPath: Value Object]
  ConstraintExampleDesigner --> DesignAlgorithm[DesignAlgorithm: Domain Service]
  DesignAlgorithm --> BoundaryValuesV1[BoundaryValuesV1: Domain Service]
  DesignAlgorithm --> EquivalencePartitionsV1[EquivalencePartitionsV1: Domain Service]
  DesignAlgorithm --> DesignedValue[DesignedValue: Value Object]
  GenerateExamples --> ApiExamplesWriter[ApiExamplesWriter: Gateway]
  GenerateExamples --> SubmitProposal[SubmitProposal: Command]
  GenerateExamples --> RetrieveGenerationSeed[RetrieveGenerationSeed: Query]
  ContractReader --> RestContract[RestContract: Value Object]
  ContractReader --> ContractDocument[ContractDocument: Value Object]
  RestContract --> ContractOperation[ContractOperation: Value Object]
  RestContract --> UnresolvedReference[UnresolvedReference: Value Object]
  ContractOperation --> ResponseSpec[ResponseSpec: Value Object]
  ContractOperation --> RequestField[RequestField: Value Object]
  RequestField --> SchemaConstraints[SchemaConstraints: Value Object]
  InspectContract --> ContractOverview[ContractOverview: Read Model]
  ExampleDesigner --> RestContract
  ExampleTechnique --> ExampleDesign[ExampleDesign: Value Object]
  ExampleDesign --> ExampleSet[ExampleSet: Value Object]
  ExampleDesign --> CoverageGap[CoverageGap: Value Object]
  ExampleDesign --> DesignNotice[DesignNotice: Value Object]
  ExampleSet --> Example[Example: Value Object]
  Example --> ExampleKey[ExampleKey: Value Object]
  ExampleKey --> ExampleName[ExampleName: Value Object]
  Example --> ExampleLabel[ExampleLabel: Value Object]
  ExampleLabel --> Technique[Technique: Value Object]
  ExampleLabel --> AlgorithmRef[AlgorithmRef: Value Object]
  CoverageGap --> GapReason[GapReason: Value Object]
  Example --> ValueOrigin[ValueOrigin: Value Object]
  ApiExamplesWriter --> ExamplesFileName[ExamplesFileName: Value Object]
  ExamplesFileName --> ApiSlug[ApiSlug: Value Object]
  GenerateExamples --> ReviewItemDraft[ReviewItemDraft: Value Object]
  GenerateExamples --> CoverageGapDraft[CoverageGapDraft: Value Object]
  GenerateExamples --> SubmittedFile[SubmittedFile: Value Object]
  GenerateExamples --> SubmittedNotice[SubmittedNotice: Value Object]
  SubmitProposal --> ProposalSubmitted[ProposalSubmitted: Domain Event]
```

`SubmitProposal`, its published records `ReviewItemDraft`, `CoverageGapDraft`, `SubmittedNotice` and `SubmittedFile`, and `ProposalSubmitted` belong to Proposal and decision; they appear here as the call that ends `GenerateExamples`. `ExampleTechnique` and `DesignAlgorithm` are drawn as domain services: they are interfaces whose implementations hold the rules. `AlgorithmCatalog` is the Read Model of `LoadAlgorithmCatalog`, immutable once built. `RetrieveGenerationSeed` belongs to Team context; it appears here as the call that opens `GenerateExamples`.
