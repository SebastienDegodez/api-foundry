# Tactical design — Test design

Context: Test design (`design`, Core). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/design.md](../domain/event-model/design.md).

Test design is a pure, deterministic domain: the same contract gives the same examples and the same file bytes (E1.7, CONTRIBUTING.md § Domain changes). No identity changes state here, so the context holds **no aggregate and no repository**.

## Use cases

| Use case | Kind | Package | Calls | PRD |
| --- | --- | --- | --- | --- |
| `InspectContract` | Query | `application.design.query` | `ContractReader` | E1.1, E1.11 |
| `GenerateExamples` | Command | `application.design.command` | `RetrieveGenerationSettings` of `application.teamcontext.api`, `ContractReader`, `NominalExampleDesigner`, `ApiExamplesWriter`, `SubmitProposal` of `application.proposal.api` | E1.2, E1.5, E1.7, E1.8, E1.16 |
| `GenerateExamplesFromScenarios` | Command | `application.design.command` | `RetrieveGenerationSettings` and `RetrieveGherkinMappings` of `application.teamcontext.api`, `ContractReader`, `ScenarioReader`, `ScenarioLinker`, `ScenarioExampleDesigner`, `ApiExamplesWriter`, `SubmitProposal` of `application.proposal.api` | E1.3, E1.5, E1.8, §9 rank 2 |
| `TraceScenarios` | Query, Read Model `ScenarioCoverage` | `application.design.query` | `RetrieveGherkinMappings`, `ContractReader`, `ScenarioReader`, `ScenarioLinker` | E1.3 |

`GenerateExamples` first asks Team context for the generation settings of the caller's team space (`RetrieveGenerationSettings`, [teamcontext.md](teamcontext.md) § Published contract): the `Seed`, the `ExamplesMode` and the language of the space. Without a seed in `.foundry/config.yaml` the generation is refused with `SeedMissing` before the contract is read, and nothing is submitted (E1.7, story #32 AC-03). Test design translates the settings into a `ValueResolution` (§ Domain service): rank 1 the contract, rank 5 `generators.format` v1 drawing from the seed (story #16). The same contract, seed and mode give the same values and the same bytes (§11 Reproductibilité, story #16 AC-04).

`GenerateExamples` changes no aggregate of its own: it submits one proposal through Proposal and decision's open host service. It translates each `Example` into a `ReviewItemDraft` (operation: its `OperationKey`, item name: the example name, technique: its `Technique` as text, values: one `ValueDraft` per `ValueTrace` — path, value, origin as text —, notes: one `NoteDraft` per `ValueNote`) and the written file into a `SubmittedFile` (repository path: the `ExamplesFileName`, content: the file text) before the call; the subject is the contract's API name and version and the `ApiSlug` text. `ReviewItemDraft` and `SubmittedFile` are the published records of `application.proposal.api` ([proposal.md](proposal.md) § Published contract): Test design uses no type of `domain.proposal`. This translation is Test design's side of the Anti-Corruption Layer ([context-map.md](context-map.md) § Relationships).

### Examples from Gherkin (story #18)

`GenerateExamplesFromScenarios` takes the contract and the team's feature documents (`FeatureDocument`: the repository path, `features/pastry.feature`, and the text). It asks Team context for the generation settings and for the section `gherkin` of `.foundry/mappings.yaml` (`RetrieveGherkinMappings`, [teamcontext.md](teamcontext.md) § Published contract), translates the published mappings into its own `ScenarioMappings`, reads the scenarios of each feature (`ScenarioReader`) and links each scenario to an operation (`ScenarioLinker`). For each link whose operation the contract declares, `ScenarioExampleDesigner` designs one example per row of the scenario's `Examples` tables (one example for a scenario without table), with the `ValueResolution` of the team space plus one more source: `GherkinValues` of rank 2 holding that row's values and the pattern's parameters (`with`, § Domain service). The `.feature` files are only read, never written (AC-01).

Each scenario example is submitted as a review item whose technique is `gherkin`, whose name is the scenario's reference slug followed by the row number for an outline (`commander-une-patisserie-1`), suffixed `-2`, `-3` when another scenario of the same name already gave it within the operation (one example per name), whose values cite the origin `gherkin <scenario reference>` where rank 2 answered, and which carries its scenario reference and the origin of its link (`tag`, `reference`, `pattern`) in a published `ScenarioDraft` ([proposal.md](proposal.md) § Published contract). A row whose value the contract rejects for a request field it names (a parameter or a body property of the same normalized name, as `GherkinValues` matches it) (not in the `enum`, not matching the `pattern`, not a number for a `number` or `integer`, outside `minimum`/`maximum`) gives an example noted `OutsideContract` on that value's path: shown in the review, never written into the APIExamples file, never `nominal` (AC-04). The examples file holds the valid scenario examples only.

`TraceScenarios` answers the same linking as a read: the `ScenarioCoverage` lists each linked scenario with its operation and link origin, the **orphan references** (a mapping `ref` into one of the given feature files that names none of its scenarios, a renamed scenario for instance; a `ref` into a file not given is not judged) and the **uncovered scenarios** (no tag, reference or pattern links them, or their operation is not in this contract). Nothing is invented for either (AC-05). The HTTP entry point returns the proposal review and this coverage together.

**Rank 1 still wins (PRD §9).** In a scenario example a field the contract gives a value (its declared example, its first `enum` value) keeps the contract's value; the row's value fills the fields the contract leaves open. The validity check of a row is independent of the resolution: a row value outside the contract marks the example `OutsideContract` whatever value wins.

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
| `Technique` | one of `nominal`, `gherkin` | The technique that produced an example (E1.2); `gherkin`: an example a scenario produced (E1.3, story #18). Later techniques (declared errors, boundaries, partitions) add values. |
| `ValueRank` | one of the six ranks of PRD §9: `contract` 1, `gherkin` 2, `dictionary` 3, `memory` 4, `generators` 5, `ai` 6 | The order of the resolution: a lower rank wins (E1.8). |
| `ValueOrigin` | its `ValueRank` and the source as text: `contract`, `gherkin features/pastry.feature#commander-une-patisserie`, `generators.format v1` (the `AlgorithmRef` text) | The origin kept for every resolved value (E1.8, E1.12). Later ranks add their source (`dictionary pastry-names.csv` with #55, the scenario with #18). |
| `ValuePath` | where a value sits in an example: `request.parameters.name`, `request.body.customer.email`, `response.body[0].price` | Built by the designer from the parameter, body and property names; an array element is written with its index. |
| `ValueField` | the `OperationKey`, the `ValuePath`, the field name, its `SchemaSpec`, the value an enclosing declared example gives it | What a `ValueSource` is asked about. |
| `ResolvedValue` | `ExampleValue`, `ValueOrigin` | The answer of one source. |
| `ValueTrace` | `ValuePath`, `ExampleValue`, `ValueOrigin` | One resolved value of an example and where it came from (E1.8): what the review shows (story #16 mock-up, Review zones 3 and 5). |
| `ValueNote` | `ValuePath`, a reason: `NoRequiredField`, `OutsideContract` | Something the generation reports about a value instead of hiding it: in required-only mode an object without required property gives `{}` (story #16, example 3); a scenario row value the contract rejects (story #18, AC-04). |
| `ValueTraces` | the `ValueTrace` and `ValueNote` values of one example, in the order the designer met them | Equal by value: two generations with the same seed give equal traces (AC-04). |
| `ValueLanguage` | one of `fr` (country `FR`, currency `EUR`), `en` (country `US`, currency `USD`) | The language and country the name, postal code, phone, country and currency generators follow; translated from the space's language (§9 table). |
| `SchemaConstraints` | `NumericRange` (minimum, maximum, each with its exclusive flag; `multipleOf`), optional pattern | What a generator must respect (§9: « Respecte toutes les contraintes déclarées »). |
| `Properties` | the property schemas by name, in contract order, and the names the object requires | A required-only example keeps only the required names (E1.16). |
| `ExampleKey` | the `OperationKey`, the `Technique`, the example name | The name is the technique's name for `nominal` (one per operation); a scenario example is named after its scenario (and row), so the name stays unique within the operation. |
| `Example` | `ExampleKey`, `ExampleExchange` (request: parameters, optional body; response: status, media type, body), `ValueTraces`, an optional `ScenarioTrace` | Valid unless a value is noted `OutsideContract`; only valid examples are written into the APIExamples file. |
| `ExampleSet` | the examples of one contract | A first-class collection: one example per operation key and example name. Its valid examples (none noted `OutsideContract`) are what the writer writes. |
| `ApiSlug` | the API's file-name stem, derived from the API name and version | Lower-case, words joined by `-`; for « API Pastry 2.0 » it is `api-pastry-2.0` (story #23, example 1). The scenarios pin the derivation. |
| `ExamplesFileName` | `examples/<ApiSlug>.examples.yaml` | The output layout of PRD §10. |
| `FeatureDocument` | the repository path of a `.feature` file (`features/pastry.feature`), its text | Neither is blank. Source-neutral like `ContractDocument`: an uploaded file today, a file read from the forge later. |
| `ScenarioReference` | the feature's path and the scenario's normalized name, written `features/pastry.feature#commander-un-millefeuille` | The name, not the line, so that it survives edits (story #18 notes): lower case, accents removed, every run of characters other than letters and digits (of any script) one `-`, no `-` at either end; a name with none of them is `scenario`. Parsed from a mapping `ref`: a path, `#`, a name; a `ref` without both links nothing. |
| `Scenario` | its `ScenarioReference`, its name, the operation its `@operation:VERB_/path` tag names if any, its step texts, its `ScenarioRows` | Built only by `ScenarioReader` (E1.3). |
| `ScenarioRows` | the rows of the scenario's `Examples` tables, each a map column → cell text, in file order | Empty for a plain scenario. |
| `StepPattern` | a step expression in the Cucumber Expressions style, `Claire commande un {name} taille {size}` | Each `{parameter}` captures text for the field of that name; an anonymous `{}`, `{int}`, `{float}`, `{word}` or `{string}` captures without naming a field. The whole step must match. A captured `<column>` stands for that column of the row. |
| `ScenarioMappings` | the reference mappings (`ScenarioReference` → `OperationKey`) and the pattern mappings (`StepPattern` → `OperationKey`) of the team, in file order | Test design's translation of the published `MappedScenarios`. |
| `LinkOrigin` | one of `tag`, `reference`, `pattern` | The strongest link wins: tag, then reference, then pattern (§14 decision, AC-03). |
| `ScenarioLink` | the `Scenario`, the `OperationKey`, the `LinkOrigin`, the pattern's captured values | One linked scenario. |
| `ScenarioCoverage` | the `ScenarioLink` values, the orphan `ScenarioReference` values, the uncovered `ScenarioReference` values | What `TraceScenarios` returns; the order of the features and of the mappings. |
| `ScenarioTrace` | the `ScenarioReference` and the `LinkOrigin` of the scenario an example comes from | Carried by a scenario example: the traceability requirement → example (E1.3). |

The technique cannot be written inside the APIExamples file: `v1alpha1` forbids extra properties on an example, its request and its response. It is carried by the example name in the file and by the review item's provenance in Proposal and decision, where the review shows it (AC-01).

## Domain service

| Domain service | Does | Rule |
| --- | --- | --- |
| `NominalExampleDesigner` | Designs one `nominal` example per operation of a `RestContract` with a `ValueResolution` and returns the `ExampleSet` | Pure and deterministic: no clock, randomness or I/O. Each value follows the `ValueResolution`; the response conforms to the operation's response schema (story #23 AC-01). |
| `ValueResolution` | The chain of PRD §9 for one generation: the `ExamplesMode` and the `ValueSource` of each available rank, asked in rank order; the first answer wins and its `ValueOrigin` is kept in the example's `ValueTraces` (E1.8) | One source per rank. Built from the seed, the mode and the `ValueLanguage`: today `ContractValues` (rank 1) and `FormatGenerators` (rank 5). A later rank is one more `ValueSource` added to the chain (`with`): #18 adds rank 2, #55 rank 3; the chain sorts by rank, so no caller changes. |
| `ValueSource` | One rank of PRD §9: its `ValueRank` and the `ResolvedValue` it gives a `ValueField`, or none | Public in `domain.design` so that the stories of ranks 2, 3, 4 and 6 implement it; pure: what a source needs (a dictionary, a scenario) is given to it when the chain is built. Consumers: #18 (rank 2, `GherkinValues`), #55 (rank 3). **Evolution rule:** additions only; `ValueField` gains fields, never changes one. |
| `ContractValues` | `ValueSource` of rank 1, origin `contract` | The value an enclosing declared example gives the field (the operation's or media type's example, then a member of the enclosing object's or array's example), then the schema's `example`, then its first `enum` value. |
| `ScenarioLinker` | Links each `Scenario` of the features to an operation with the `ScenarioMappings` and returns the `ScenarioCoverage` | Its tag first, then a reference mapping naming it, then the first pattern mapping one of its steps matches; a mapping `ref` into a given feature that names none of its scenarios is an orphan; a scenario none links is uncovered. The `.feature` text is never changed. |
| `ScenarioExampleDesigner` | Designs the examples of the linked scenarios whose operation the contract declares: one per row (one without table), technique `gherkin` | Pure. Each example's values follow the `ValueResolution` with `GherkinValues` of that row added at rank 2; a row value the request schema of the field it names rejects is noted `OutsideContract`. |
| `GherkinValues` | `ValueSource` of rank 2, origin `gherkin <ScenarioReference>` | The value a scenario row (or a pattern parameter) gives a scalar field of the same normalized name: a number (written as JSON writes it: `+5` is `5`) or boolean as such where the schema asks for it, else a JSON string; the first cell in file order when two names normalize alike. Built per example; asks nothing else. |
| `FormatGenerators` | `ValueSource` of rank 5, `generators.format` v1, origin `generators.format v1` | The v1 table of PRD §9, first match wins: a declared `pattern`; format `email`, `uuid`, `date`, `date-time`, `uri`, `ipv4`; name `*email*`, `iban`, `siret`, `siren`, `phone`/`telephone`, `firstName`, `lastName`, `zip`/`postalCode`, `country`, `currency` (strings only); a `number` or `integer` within its `SchemaConstraints`. Fictitious values only: `example.com`, `192.0.2.0/24`, ARCEP `01 99 00` and US `555-01xx` phone ranges. Each value is drawn from a random derived from the seed, the `AlgorithmRef` and the field (operation key and `ValuePath`), never from a clock: same seed, same values (NFR-007). A pattern it cannot generate, or a range without a multiple, gives no value: the next rank is asked. |

Objects and arrays are composed by the designer, not by a source: an object without a value of its own is made of its properties' values, an array of its items' values. In complete mode a declared example of an object is taken whole (story #23 behaviour, bytes unchanged). In required-only mode (`ExamplesMode`, E1.16) an object is always composed from its required properties only, each taking the member of the enclosing declared example as its contract value; an object that requires nothing gives `{}` and a `ValueNote` `NoRequiredField`. Splitting a declared example into members reads its JSON text inside the domain (`JsonText`), with no library.

## Gateways

Interfaces the application calls, implemented in `foundry-infrastructure`, wired in `foundry-app` (AGENTS.md § Architecture rules). No external type in their signature.

| Gateway | Layer and package | Asks | Implementation |
| --- | --- | --- | --- |
| `ContractReader` | Application, `application.design.port` | « Read this contract document as a REST contract. » Takes a `ContractDocument`; returns a `RestContract`, or refuses with `ContractNotSupported`, `ContractWithoutOperation` or `DuplicateOperation` | `infrastructure.openapi`: the Anti-Corruption Layer over swagger-parser. It checks the root field first: only `openapi: 3.x` passes; `asyncapi`, `swagger: 2.0` and any other document are refused with the message naming the supported contracts, REST (OpenAPI 3.x) (E1.11, PRD scope). |
| `ApiExamplesWriter` | Application, `application.design.port` | « Write these examples as the APIExamples `v1alpha1` file of this API. » Returns the file content as text | `infrastructure.yaml`: `apiVersion: mocks.microcks.io/v1alpha1`, `kind: APIExamples`, `metadata.name` and `metadata.version` from the contract's API name and version, operations keyed by `OperationKey`, `response.status` written as a string, stable key order so the bytes are reproducible. |

| `ScenarioReader` | Application, `application.design.port` | « Read the scenarios of this feature document. » Takes a `FeatureDocument`; returns its `Scenario` values in file order (Scenario, Scenario Outline, those under a `Rule`) | `infrastructure.gherkin`: the Anti-Corruption Layer over `io.cucumber:gherkin` (PRD §18): names, tags, step texts and `Examples` rows become the design's own values; no Cucumber message type leaves it. |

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
  GenerateExamplesFromScenarios[GenerateExamplesFromScenarios: Command] --> ScenarioReader[ScenarioReader: Gateway]
  GenerateExamplesFromScenarios --> RetrieveGherkinMappings[RetrieveGherkinMappings: Query]
  GenerateExamplesFromScenarios --> ScenarioLinker[ScenarioLinker: Domain Service]
  GenerateExamplesFromScenarios --> ScenarioExampleDesigner[ScenarioExampleDesigner: Domain Service]
  GenerateExamplesFromScenarios --> SubmitProposal
  TraceScenarios[TraceScenarios: Query] --> ScenarioReader
  TraceScenarios --> ScenarioLinker
  TraceScenarios --> ScenarioCoverage[ScenarioCoverage: Read Model]
  ScenarioReader --> Scenario[Scenario: Value Object]
  ScenarioLinker --> ScenarioMappings[ScenarioMappings: Value Object]
  ScenarioLinker --> ScenarioLink[ScenarioLink: Value Object]
  ScenarioExampleDesigner --> ValueResolution
  ScenarioExampleDesigner --> GherkinValues[GherkinValues: Domain Service]
  Example --> ScenarioTrace[ScenarioTrace: Value Object]
```

`SubmitProposal`, its published records `ReviewItemDraft` and `SubmittedFile`, and `ProposalSubmitted` belong to Proposal and decision; they appear here as the call that ends `GenerateExamples`. `RetrieveGenerationSettings` and `RetrieveGherkinMappings` belong to Team context; they appear here as the calls that open the generations.
