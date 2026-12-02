# Tactical design — Test design

Context: Test design (`design`, Core). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/design.md](../domain/event-model/design.md).

Test design is a pure, deterministic domain: the same contract gives the same examples and the same file bytes (E1.7, CONTRIBUTING.md § Domain changes). No identity changes state here, so the context holds **no aggregate and no repository**.

## Use cases

| Use case | Kind | Package | Calls | PRD |
| --- | --- | --- | --- | --- |
| `InspectContract` | Query | `application.design.query` | `ContractReader` | E1.1, E1.11 |
| `GenerateExamples` | Command | `application.design.command` | `ContractReader`, `AlgorithmCatalog`, the `ExampleDesigner` of each selected `Technique`, `ApiExamplesWriter`, `SubmitProposal` of `application.proposal.api` | E1.2, E1.5, E1.8, E1.12 |
| `LoadAlgorithmCatalog` | Query | `application.design.query` | `AlgorithmDeclarations` | E1.12, §8 |

`GenerateExamples` changes no aggregate of its own: it submits one proposal through Proposal and decision's open host service. It runs the `ExampleDesigner` of each selected technique, in the order of the selection, and joins their `ExampleDesign`s. It translates each `Example` into a `ReviewItemDraft` (operation: its `OperationKey`, item name: the `ExampleName`, technique: its `Technique` code, algorithm: its `AlgorithmRef` when it has one), each `CoverageGap` into a `CoverageGapDraft` (operation, field, technique code, algorithm, reason code) and the written file into a `SubmittedFile` (repository path: the `ExamplesFileName`, content: the file text) before the call; the subject is the contract's API name and version and the `ApiSlug` text. `ReviewItemDraft`, `CoverageGapDraft` and `SubmittedFile` are the published records of `application.proposal.api` ([proposal.md](proposal.md) § Published contract): Test design uses no type of `domain.proposal`. This translation is Test design's side of the Anti-Corruption Layer ([context-map.md](context-map.md) § Relationships).

A `GenerateExamples` that selects no technique selects `nominal` alone, so story #23 behaves as before. The selection is a list of `Technique` codes; the entry point refuses an unknown code with `TechniqueNotSupported`.

`LoadAlgorithmCatalog` runs once, when Foundry starts: the composition root asks it for the `AlgorithmCatalog` that `GenerateExamples` uses. A duplicate `(identifier, version)` refuses it with `DuplicateAlgorithm` and Foundry does not start (§8, story #12 AC-04).

## Value objects

Immutable records, equal by value, validated in their constructor (CONTRIBUTING.md § Where code belongs).

| Value object | Holds | Rule it guards |
| --- | --- | --- |
| `ContractDocument` | document name, content as text | Neither is empty. Source-neutral: an uploaded file today, a contract read from Microcks later (#29). |
| `RestContract` | API name, API version, operations, unresolved references | A first-class collection: at least one operation, operation keys unique. Built only by `ContractReader`. |
| `ContractOperation` | `OperationKey`, parameters, optional request body, declared responses (every one the contract declares, in contract order) | Its nominal response is the first declared success response (2xx); its validation error response is the declared `400`, else the declared `422`. |
| `ResponseSpec` | status, media type, schema, declared examples | Status is kept as text, as APIExamples `v1alpha1` requires. |
| `SchemaSpec` | type, format, enumeration, example, properties, required properties, items, `SchemaConstraints` | What the designers read to resolve a value; no parser type. |
| `SchemaConstraints` | numeric range (minimum, maximum, each inclusive or exclusive), length range (minLength, maxLength), pattern | What the contract declares about a field's values, read by the ACL; none declared is a valid value (`SchemaConstraints.none()`). Story #10 reads the same constraints for its negatives. |
| `RequestField` | where the field is (a parameter, or a property of the body), its `FieldPath`, its `SchemaSpec` | One scalar field of an operation's request: a parameter, or a property of an object body, nested properties written `customer.email`. Arrays are not walked. |
| `UnresolvedReference` | the reference as written (`#/components/schemas/Adress`), the `OperationKey` where it appears | A reference the reader could not resolve; the contract is still read. No scenario of story #23 reads it. |
| `Technique` | one of `nominal`, `boundary-values`, `equivalence-partitions`; each but `nominal` names the `AlgorithmRef` it runs | The technique that produced an example (E1.2). Story #10 adds its techniques as new values. Until team configuration exists, a technique runs version 1 of its algorithm. |
| `AlgorithmRef` | algorithm identifier, version (shared kernel, [context-map.md](context-map.md)) | Identifier not empty, version at least 1; written `boundary.values v1` (E1.12, §8). |
| `ExampleLabel` | the `Technique` and, for a catalogue technique, its `AlgorithmRef` | What every example and every coverage gap cites (E1.2, E1.12). |
| `ValueOrigin` | one of `contract`, `generators.format` v1 | The origin kept for every resolved value (E1.8). |
| `ExampleName` | the example's name within its operation | `nominal` for the nominal example; `<algorithm identifier> <field> <case>` for a catalogue technique, e.g. `boundary.values price 0.00`, `equivalence.partitions size XL`, so names are unique within an operation. The name also carries the technique in the APIExamples file. |
| `Example` | `ExampleKey` (`OperationKey`, `ExampleName`), `ExampleLabel`, request (parameters, optional body), response (status, media type, body), value origins | A valid value takes the operation's nominal response; an invalid value takes its validation error response. |
| `ExampleSet` | the examples of one contract | A first-class collection, in design order. |
| `DesignedValue` | a value (JSON text), its case (text used in the `ExampleName`), valid or invalid | What a catalogue algorithm answers for one field. |
| `CoverageGap` | `OperationKey`, field (`FieldPath` text, empty for the whole operation), `ExampleLabel`, `GapReason` | A field or operation a technique could not cover (story #12 AC-03; story #10 AC-03 reports a missing error response the same way). |
| `GapReason` | one of `no-constraint`, `no-error-response` | `no-constraint`: the algorithm finds nothing to vary (« non couvert », AC-03); `no-error-response`: an invalid value exists but the operation declares no validation error response, so no invalid example is invented (E1.2). |
| `ExampleDesign` | an `ExampleSet` and its `CoverageGap`s | What one designer produced; two designs join in order. |
| `DeclaredAlgorithm` | a `DesignAlgorithm` and its `AlgorithmSource` (the provider's class name) | One algorithm as `AlgorithmDeclarations` found it. |
| `ApiSlug` | the API's file-name stem, derived from the API name and version | Lower-case, words joined by `-`; for « API Pastry 2.0 » it is `api-pastry-2.0` (story #23, example 1). The scenarios pin the derivation. |
| `ExamplesFileName` | `examples/<ApiSlug>.examples.yaml` | The output layout of PRD §10. |

The technique cannot be written inside the APIExamples file: `v1alpha1` forbids extra properties on an example, its request and its response. It is carried by the example name in the file and by the review item's provenance in Proposal and decision, where the review shows it with its algorithm (story #23 AC-01, story #12 AC-01, AC-02).

## Algorithm catalogue (story #12)

`AlgorithmCatalog` is built once at start-up and never changes while Foundry runs, so it is a first-class collection made by a factory, not an aggregate. It is the Read Model `LoadAlgorithmCatalog` answers, and `GenerateExamples` reads it.

| Element | Kind | Rule |
| --- | --- | --- |
| `DesignAlgorithm` | Domain interface (internal SPI) | A versioned algorithm of the catalogue: its `AlgorithmRef` and, for one field's `SchemaSpec`, the `DesignedValue`s to try, none when the field declares nothing it varies. Pure and deterministic. Implemented by public classes with a public no-argument constructor, declared explicitly in `META-INF/services/io.github.qa.foundry.domain.design.DesignAlgorithm` of the module that holds them. Not the public plugin contract: `foundry-plugin-api` (value generators) stays planned ([domain-model.md](../design/domain-model.md)). |
| `AlgorithmCatalog` | Read Model (first-class collection in `domain.design`), factory `of(declared algorithms)` | No two algorithms with the same `AlgorithmRef`: `DuplicateAlgorithm` names the reference and both sources (§8). Gives the `ExampleDesigner` of a `Technique`; a technique whose algorithm is not declared is refused with `AlgorithmNotFound`. |
| `BoundaryValuesV1` | `DesignAlgorithm` `boundary.values v1` | For each declared minimum and maximum of a number or integer, the bound and the value one step outside it (`price` 0.01–999.99 → 0.01 and 999.99 valid, 0.00 and 1000.00 invalid); an exclusive bound gives the first value inside (valid) and the bound itself (invalid). The step is one unit of the bound's last decimal: 0.01 for 999.99, 1 for an integral bound. For each declared minLength and maxLength of a string, strings of that length (valid) and of one character more outside (invalid), none below length 0 (`name` 2–30 → 2 and 30 valid, 1 and 31 invalid). Equal values appear once. No bound → no value. |
| `EquivalencePartitionsV1` | `DesignAlgorithm` `equivalence.partitions v1` | One representative per partition. An enumeration: its middle value (valid; S, M, L → M) and a value outside it (invalid): `X` before the last string value until it is outside (→ XL), the largest number plus one. A format among `email`, `uuid`, `date`, `date-time`: the field's nominal value when it has one (valid) and a fixed malformed value (invalid). A pattern: the field's nominal value when it matches (valid) and the first of a fixed list of candidates that does not match (invalid). Nothing of these → no value. |

## Domain services

| Domain service | Does | Rule |
| --- | --- | --- |
| `ExampleDesigner` | Interface: designs the examples of one technique for a `RestContract` and returns an `ExampleDesign` | One implementation per technique; story #10 adds its own. |
| `NominalExampleDesigner` | Designs one `nominal` example per operation of a `RestContract` | Pure and deterministic: no clock, randomness or I/O. Each value follows the resolution order of PRD §9: rank 1, the contract (a declared example of the operation or the media type, then the schema's `example`, then its first `enum` value); when the contract gives none, rank 5, `generators.format` v1 with a fixed seed until team configuration exists (E1.7). Ranks 2, 3, 4 and 6 are out of this story. The response conforms to the operation's response schema (story #23 AC-01). Reports no gap. |
| `ConstraintExampleDesigner` | For one catalogue technique and its `DesignAlgorithm`, walks every `RequestField` of every operation and makes one example per `DesignedValue` | The example's request is the nominal request with that one field set to the value (a body is rebuilt from its properties' nominal values); a valid value takes the nominal response, an invalid value the validation error response. A field without value → `CoverageGap` `no-constraint`; an invalid value without a validation error response → no example and one `CoverageGap` `no-error-response` for the field. |

## Gateways

Interfaces the application calls, implemented in `foundry-infrastructure`, wired in `foundry-app` (AGENTS.md § Architecture rules). No external type in their signature.

| Gateway | Layer and package | Asks | Implementation |
| --- | --- | --- | --- |
| `ContractReader` | Application, `application.design.port` | « Read this contract document as a REST contract. » Takes a `ContractDocument`; returns a `RestContract`, or refuses with `ContractNotSupported` | `infrastructure.openapi`: the Anti-Corruption Layer over swagger-parser. It checks the root field first: only `openapi: 3.x` passes; `asyncapi`, `swagger: 2.0` and any other document are refused with the message naming the supported contracts, REST (OpenAPI 3.x) (E1.11, PRD scope). It reads minimum, maximum, `exclusiveMinimum` and `exclusiveMaximum` (OpenAPI 3.0 flags and 3.1 values), minLength, maxLength and pattern into `SchemaConstraints` (story #12). |
| `ApiExamplesWriter` | Application, `application.design.port` | « Write these examples as the APIExamples `v1alpha1` file of this API. » Returns the file content as text | `infrastructure.yaml`: `apiVersion: mocks.microcks.io/v1alpha1`, `kind: APIExamples`, `metadata.name` and `metadata.version` from the contract's API name and version, operations keyed by `OperationKey`, examples keyed by `ExampleName`, `response.status` written as a string, numbers written with their exact decimals (`0.00`, `1000.00`), stable key order so the bytes are reproducible. |
| `AlgorithmDeclarations` | Application, `application.design.port` | « Which algorithms are declared? » Returns the `DeclaredAlgorithm`s, in discovery order | `infrastructure.plugin`: `java.util.ServiceLoader` over `DesignAlgorithm`, reading the providers declared explicitly in `META-INF/services` (native-compatible: no classpath scan); the source of each is its provider class name. `ServiceLoader` appears nowhere else (`ArchitectureTest`). |

### Contract loading: inputs and outputs for its named consumers

The research names two later consumers of contract loading. `ContractReader` carries what they need now; nothing is built for them in this story.

| Consumer | Needs | Covered by |
| --- | --- | --- |
| #29 Microcks contracts | read a contract Microcks already imported, show its operations, generate from it | the input `ContractDocument` is source-neutral: #29 adds its own source of documents and passes what it reads to the same `ContractReader`; the output feeds `ContractOverview` and `GenerateExamples` unchanged |
| #25 contract audit | an unresolved reference with the operation that holds it (validity); every declared response of an operation (missing error responses); the declared examples (absent examples); the schema property names (inconsistent naming) | `RestContract` keeps every declared response of each `ContractOperation` (`ResponseSpec`: status, media type, schema, declared examples), the `SchemaSpec` properties, and the `UnresolvedReference` values, instead of refusing a contract with an unresolved reference |
| #10 declared errors and negatives | the declared error responses; type, format, pattern and required of each field | `ResponseSpecs` (every declared response), `SchemaSpec` type and format, `SchemaConstraints` pattern, `Properties` required names; its techniques plug in as `ExampleDesigner`s and report through `CoverageGap` |

**Layer:** Application, `application.design.port`, implemented in `infrastructure.openapi`. Both consumers read contracts inside Test design's contract model. A consumer placed in another context never calls `application.design.port`: it would reach contract loading through `application.design.api`, as published records with the same fields (CONTRIBUTING.md § Where code belongs, row « Contract used by another context »).
**Evolution rule:** additions only; a reader ignores what it does not know; no field changes meaning or is removed.

### Example model: extension point shared with story #10

Story #10 (declared errors, negatives per constraint) and story #12 extend the example model the same way, so neither changes the other's code:

- a new `Technique` value, with its `AlgorithmRef` when it runs a catalogue algorithm;
- an `ExampleDesigner` for it, returning an `ExampleDesign` (its examples and its `CoverageGap`s); a catalogue technique reuses `ConstraintExampleDesigner` with a new `DesignAlgorithm`;
- examples keyed by `ExampleName`, unique within an operation; labelled with `ExampleLabel`;
- what a technique cannot cover is a `CoverageGap` with a `GapReason`; story #10 adds its reasons.

**Evolution rule:** additions only: a new technique, reason or algorithm never changes the meaning of an existing one; changing an algorithm's output requires a new version (CONTRIBUTING.md § Naming).

`SubmitProposal` is not a gateway of this context: it is the open host service Proposal and decision publishes in `application.proposal.api`, which other contexts call directly (CONTRIBUTING.md § Where code belongs, row « Contract used by another context »).

## Refusals

| Refusal | Raised by | Message |
| --- | --- | --- |
| `ContractNotSupported` | `ContractReader` | Names the supported contracts, REST (OpenAPI 3.x); French text « seuls les contrats REST (OpenAPI 3.x) sont pris en charge » (story #23 AC-04). The core returns the reason; the text lives in the message files (CONTRIBUTING.md § Naming). |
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
  ExampleDesigner --> NominalExampleDesigner[NominalExampleDesigner: Domain Service]
  ExampleDesigner --> ConstraintExampleDesigner[ConstraintExampleDesigner: Domain Service]
  ConstraintExampleDesigner --> DesignAlgorithm[DesignAlgorithm: Domain Service]
  DesignAlgorithm --> BoundaryValuesV1[BoundaryValuesV1: Domain Service]
  DesignAlgorithm --> EquivalencePartitionsV1[EquivalencePartitionsV1: Domain Service]
  DesignAlgorithm --> DesignedValue[DesignedValue: Value Object]
  GenerateExamples --> ApiExamplesWriter[ApiExamplesWriter: Gateway]
  GenerateExamples --> SubmitProposal[SubmitProposal: Command]
  ContractReader --> RestContract[RestContract: Value Object]
  ContractReader --> ContractDocument[ContractDocument: Value Object]
  RestContract --> ContractOperation[ContractOperation: Value Object]
  RestContract --> UnresolvedReference[UnresolvedReference: Value Object]
  ContractOperation --> ResponseSpec[ResponseSpec: Value Object]
  ContractOperation --> RequestField[RequestField: Value Object]
  RequestField --> SchemaConstraints[SchemaConstraints: Value Object]
  InspectContract --> ContractOverview[ContractOverview: Read Model]
  NominalExampleDesigner --> RestContract
  ConstraintExampleDesigner --> RestContract
  ExampleDesigner --> ExampleDesign[ExampleDesign: Value Object]
  ExampleDesign --> ExampleSet[ExampleSet: Value Object]
  ExampleDesign --> CoverageGap[CoverageGap: Value Object]
  ExampleSet --> Example[Example: Value Object]
  Example --> ExampleName[ExampleName: Value Object]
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
  SubmitProposal --> ProposalSubmitted[ProposalSubmitted: Domain Event]
```

`SubmitProposal`, its published records `ReviewItemDraft`, `CoverageGapDraft` and `SubmittedFile`, and `ProposalSubmitted` belong to Proposal and decision; they appear here as the call that ends `GenerateExamples`. `ExampleDesigner` and `DesignAlgorithm` are drawn as domain services: they are interfaces whose implementations hold the rules. `AlgorithmCatalog` is the Read Model of `LoadAlgorithmCatalog`, immutable once built.
