# Tactical design — Test design

Context: Test design (`design`, Core). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/design.md](../domain/event-model/design.md), an index of the features (one folder each).

Test design is a pure, deterministic domain: the same contract gives the same examples and the same file bytes (E1.7, CONTRIBUTING.md § Domain changes). No identity changes state here, so the context holds **no aggregate and no repository**.

## Use cases

| Use case | Kind | Package | Calls | PRD |
| --- | --- | --- | --- | --- |
| `InspectContract` | Query | `application.design.query` | `ContractReader` | E1.1, E1.11 |
| `GenerateExamples` | Command | `application.design.command` | `RetrieveGenerationSettings` of `application.teamcontext.api`, `ContractReader`, `AlgorithmCatalog` (the `ExampleDesigner` of the selected techniques), `TeamDictionaries`, `ApiExamplesWriter`, `SubmitProposal` of `application.proposal.api` | E1.1, E1.2, E1.4, E1.5, E1.7, E1.8, E1.12, E1.16, E1.17 |
| `LoadAlgorithmCatalog` | Query | `application.design.query` | `AlgorithmDeclarations` | E1.12, §8 |
| `ListImportedApis` | Query, Read Model `ImportedApis` (each `OwnedApi`: API, owner, labels) | `application.design.query` | `ApiOwnership` (`MicrocksContracts`, `IdentifyRepositoryOwner`) | E1.1, §11 Isolation |
| `ProposeImportedApiExamples` | Command (through `GenerateExamples`), refused with `ApiOwnedByAnotherTeam` for another team's API | `application.design.command` | `ApiOwnership`, `RetrieveImportedContract`, `GenerateExamples` | E1.1, E1.5, §11 Isolation |
| `ProposeContractExamples`, `ProposeScenarioExamples` | Commands (through `GenerateExamples`, `GenerateExamplesFromScenarios`), refused with `ApiOwnedByAnotherTeam` when Microcks holds the contract's API and another team owns it | `application.design.command` | `ApiChangeRights` (`ApiOwnership`, `ContractReader`) | E1.1, E1.3, §11 Isolation |
| `ProposeRepositoryContractExamples` | Command (through `RetrieveRepositoryContract`, `ProposeContractExamples`), refused with `RepositoryOwnedByAnotherTeam` for a repository bound to another team | `application.design.command` | `IdentifyRepositoryOwner` (Team context) | E1.1, §11 Isolation |
| `RetrieveImportedContract` | Query, answers the `ContractDocument` value object | `application.design.query` | `MicrocksContracts` | E1.1 |
| `RetrieveRepositoryContract` | Query, answers the `ContractDocument` value object | `application.design.query` | `RepositoryContracts`, `RepositoryAccess` (Team context) | E1.1, §11 Isolation |
| `GenerateExamplesFromScenarios` | Command | `application.design.command` | `RetrieveGenerationSettings` and `RetrieveGherkinMappings` of `application.teamcontext.api`, `ContractReader`, `DrawSource`, `ScenarioReader`, `ScenarioLinker`, `ScenarioExampleDesigner`, `ApiExamplesWriter`, `SubmitProposal` of `application.proposal.api` | E1.3, E1.5, E1.8, §9 rank 2 |
| `FindRepositoryContracts` | Query, Read Model `FoundContracts` | `application.design.query` | `RepositoryContractFiles`, `RepositoryDeclaration` (Team context) | E5.6, §11 Isolation |
| `ListTeamContracts` | Query (published to Contract governance), Read Model `TeamContracts` (plain records: source, artifact, text; the sources that did not answer) | `application.design.api` | `MicrocksContracts`; `RetrieveDeclaredContractFiles` and `RepositoryDeclaration` (Team context), then `RepositoryContractFiles` and `RepositoryContracts` on the branch `main` | E1.9, E1.1, §11 Isolation |
| `RetrieveTeamContract` | Query (published to Contract governance), Read Model `LocatedTeamContract` (optional: the `TeamContract` and, for git, its `RepositoryBranch`) | `application.design.api` | `MicrocksContracts` (the API's contract, when Microcks still names it with that artifact); `RetrieveDeclaredContractFiles` and `RepositoryDeclaration` (Team context), then `RepositoryContracts` on the branch `main` (only a path the team's pattern matches, of a repository an administrator bound) | E1.9, E1.15, §11 Isolation |
| `TraceScenarios` | Query, Read Model `ScenarioCoverage` | `application.design.query` | `RetrieveGherkinMappings`, `ContractReader`, `ScenarioReader`, `ScenarioLinker` | E1.3 |
| `ListTrafficCandidates` | Query, Read Model `TrafficCandidateList` | `application.design.query` | `ListObservedExchanges` of `application.traffic.api` (Traffic observation), `ListTeamContracts`, `ContractReader` | E2.3 |
| `ProposeTrafficExamples` | Command | `application.design.command` | `ListTrafficCandidates`, `ApiExamplesWriter`, `SubmitProposal` (Proposal and decision) | E2.3, E2.7 |
| `ListPathPatterns` | Query, Read Model `PathPatternList` | `application.design.query` | `ListObservedExchanges` (Traffic observation), `ListTeamContracts`, `ContractReader`, `RetrieveTeamDictionaries` (Team context), `PathDecisionJournal` | E2.8, E2.12 |
| `ConfirmPathPattern`, `CorrectPathPattern` | Command, Domain Event `PathPatternDecided` (appended to the `PathDecisionJournal`), Read Model `PathPatternList` | `application.design.command` | `ListPathPatterns`, `PathDecisionJournal`, `PathDecisionClock` | E2.12 |

`GenerateExamples` first asks Team context for the generation settings of the caller's team space (`RetrieveGenerationSettings`, [teamcontext.md](teamcontext.md) § Published contract): the `Seed`, the `ExamplesMode` and the language of the space. Without a seed in `.foundry/config.yaml` the generation is refused with `SeedMissing` before the contract is read, and nothing is submitted (E1.7, story #32 AC-03). Test design translates the settings into a `ValueResolution` (§ Domain service): rank 1 the contract, rank 3 the team's dictionaries (`TeamDictionaries`, story #55), rank 5 `generators.format` v1; ranks 3 and 5 draw, keyed by the seed, from the `DrawSource` port (story #16, § Gateways). The same contract, dictionaries, seed and mode give the same values and the same bytes (E1.7, §11 Reproductibilité, story #16 AC-04). The settings are read again on every generation, so a dictionary changed in the team's repository is used by the next one (story #55 AC-02).

Before submitting, `GenerateExamples` asks `TeamDictionaries` which dictionaries target a field the contract does not have (`UnusedDictionary`) and submits one proposal note `UnusedDictionary` per such dictionary, with the dictionary's file name and its targeted field as parameters (story #55 AC-03, E1.8: the generation reports instead of hiding).

`GenerateExamples` changes no aggregate of its own: it submits one proposal through Proposal and decision's open host service. It asks Team context for the generation settings, builds the `ValueResolution` of the team space, and asks the `AlgorithmCatalog` for the `ExampleDesigner` of the selected techniques (§ Domain services), which designs with that resolution and returns one `ExampleDesign`. It translates each `Example` into a `ReviewItemDraft` (operation: its `OperationKey`, item name: the `ExampleName`, technique: its `Technique` code, algorithm: its `AlgorithmRef` when it has one, values: one `ValueDraft` per `ValueTrace` — path, value, origin as text —, notes: one `NoteDraft` per `ValueNote`), each `CoverageGap` into a `CoverageGapDraft` (operation, field, technique code, algorithm, reason code), each `DesignNotice` into a `SubmittedNotice` (operation: its `OperationKey`, reason: its `DesignNoticeReason` as text, `NoDeclaredErrorResponse` or `StreamingNotDescribed`), each `UnusedDictionary` into a `ProposalNoteDraft` (reason `UnusedDictionary`, parameters: file name, field) and the written file into a `SubmittedFile` (repository path: the `ExamplesFileName`, content: the file text) before the call; the subject is the contract's API name and version and the `ApiSlug` text. `ReviewItemDraft`, `CoverageGapDraft`, `SubmittedNotice`, `ProposalNoteDraft` and `SubmittedFile` are the published records of `application.proposal.api` ([proposal.md](proposal.md) § Published contract): Test design uses no type of `domain.proposal`. This translation is Test design's side of the Anti-Corruption Layer ([context-map.md](context-map.md) § Relationships).

A `GenerateExamples` that selects no technique selects the standard techniques, `nominal` then `declared-error` (`Technique.standard()`), so stories #23 and #10 behave as before. The selection is a list of `Technique` codes; the entry point refuses an unknown code with `TechniqueNotSupported`.

`LoadAlgorithmCatalog` runs once, when Foundry starts: the composition root asks it for the `AlgorithmCatalog` that `GenerateExamples` uses. A duplicate `(identifier, version)` refuses it with `DuplicateAlgorithm` and Foundry does not start (§8, story #12 AC-04).

### Contracts imported in Microcks

Event model: [Contracts imported in Microcks](../domain/event-model/microcks-contracts/README.md).

An API Microcks already imported is an input contract like an uploaded file (E1.1). `ListImportedApis` answers every REST API Microcks holds, each an `OwnedApi`: its `ApiIdentity`, its `ApiOwner` (shared kernel) and its Microcks labels. `ApiOwnership` (`application.design.api`) applies the API ownership rule ([API ownership](../domain/event-model/api-ownership/README.md)): the owner of an API is the team Team context binds to the repository of its main artifact's importer (`IdentifyRepositoryOwner`); without one the API is common. `ListTeamContracts` and `RetrieveTeamContract` give each `TeamContract` its owner the same way, a git contract the owner of its repository; generating the examples of an API goes through `ProposeImportedApiExamples`, which refuses another team's API. A contract the team brings goes through the same rule: an uploaded file (`ProposeContractExamples`) and a contract with its scenarios (`ProposeScenarioExamples`) are checked by `ApiChangeRights` against the owner Microcks gives their API (none when Microcks does not hold it, or does not answer), and a contract read in a repository (`ProposeRepositoryContractExamples`) against the owner of that repository (`RepositoryOwnedByAnotherTeam`). The check of an upload is a courtesy, not the barrier: a team can always rename the API in a file it uploads. What keeps another team's API unchanged is that a proposal lives only in its team's space (P-I4), so nothing reaches another team's proposals or Microcks without that team, and that `OpenPullRequest` refuses a repository bound to another team. The repository may be on GitHub or on Azure DevOps (each bound by its own setting, its names compared regardless of case); an importer of any other host names none. Several active main-artifact importers of one API give it to every team owning one of their repositories; an API whose main-artifact importers are all switched off keeps the owners of their repositories (stopping a refresh never makes an API common). `RetrieveImportedContract` answers the `ContractDocument` of one of them; the entry point then passes it to `InspectContract` and `GenerateExamples`, unchanged: neither knows where a contract comes from. Microcks is instance-wide: the same Microcks and service account serve every team space, so neither query takes a `TeamSpaceId`; the generation still belongs to the caller's team space. A Microcks that does not answer refuses both queries with `MicrocksUnavailable`; no other source depends on Microcks, so an uploaded contract is inspected and generated from as before (§11 Innocuité).

### Contracts read in git repositories

Event model: [Contracts read in git repositories](../domain/event-model/repository-contracts/README.md).

A file on a branch of a git repository is an input contract like an uploaded file (E1.1). `RetrieveRepositoryContract` takes a `ContractLocation` (the shared-kernel `RepositoryBranch` and a `ContractPath`) and answers the file as a `ContractDocument` named by its path; the entry point then passes it to `InspectContract` and `GenerateExamples`, unchanged. The repository is reached through one identity of Foundry per forge (a GitHub App installed by the organisation, an Azure DevOps personal access token or service principal), as Microcks is through one service account; the team space only decides which repositories it may name (§11 Isolation). A file the branch does not hold, or a repository the forge's identity does not reach, is refused with `RepositoryContractNotFound`; a forge that does not answer with `RepositoryUnavailable`; no other source depends on it.

### Contract files of a repository

Event model: [First launch](../domain/event-model/first-launch/README.md).

At the first launch the step « Contracts » shows how many contract files a pattern finds (« 3 contracts found »). `FindRepositoryContracts` takes the `RepositoryBranch` and the shared-kernel `ContractFilePattern`, asks Team context's `RepositoryDeclaration` whether the team space may read that repository, then the `RepositoryContractFiles` gateway for the paths of the branch's files, and keeps those the pattern matches, in the forge's order. A repository outside those an administrator bound to the team space is refused with `RepositoryNotReached` (404) before the forge is asked, exactly like one the forge does not know, and no path is listed (§11 Isolation). The gateway reads at most 10,000 tree entries and answers `truncated` when GitHub's tree was truncated or that bound was reached; `FoundContracts` carries it so the screen says the count may be short. `ContractFilePattern` is bounded (200 characters, 8 wildcards, 16 alternatives once its groups are expanded) and compiled once into globs matched without backtracking, so no pattern costs more than the length of a path times its own; a path longer than 1,024 characters is never counted.

### Examples from Gherkin

Event model: [Gherkin scenarios](../domain/event-model/gherkin-scenarios/README.md).

`GenerateExamplesFromScenarios` takes the contract and the team's feature documents (`FeatureDocument`: the repository path, `features/pastry.feature`, and the text). It asks Team context for the generation settings and for the section `gherkin` of `.foundry/mappings.yaml` (`RetrieveGherkinMappings`, [teamcontext.md](teamcontext.md) § Published contract), translates the published mappings into its own `ScenarioMappings`, reads the scenarios of each feature (`ScenarioReader`) and links each scenario to an operation (`ScenarioLinker`). For each link whose operation the contract declares, `ScenarioExampleDesigner` designs one example per row of the scenario's `Examples` tables (one example for a scenario without table), with the `ValueResolution` of the team space plus one more source: `GherkinValues` of rank 2 holding that row's values and the pattern's parameters (`with`, § Domain service). The `.feature` files are only read, never written (AC-01).

Each scenario example is submitted as a review item whose technique is `gherkin`, whose name is the scenario's reference slug followed by the row number for an outline (`commander-une-patisserie-1`), suffixed `-2`, `-3` when another scenario of the same name already gave it within the operation (one example per name), whose values cite the origin `gherkin <scenario reference>` where rank 2 answered, and which carries its scenario reference and the origin of its link (`tag`, `reference`, `pattern`) in a published `ScenarioDraft` ([proposal.md](proposal.md) § Published contract). A row whose value the contract rejects for a request field it names (a parameter or a body property of the same normalized name, as `GherkinValues` matches it) (not in the `enum`, not matching the `pattern`, not a number for a `number` or `integer`, outside `minimum`/`maximum`) gives an example noted `OutsideContract` on that value's path: shown in the review, never written into the APIExamples file, never `nominal` (AC-04). The examples file holds the valid scenario examples only.

`TraceScenarios` answers the same linking as a read: the `ScenarioCoverage` lists each linked scenario with its operation and link origin, the **orphan references** (a mapping `ref` into one of the given feature files that names none of its scenarios, a renamed scenario for instance; a `ref` into a file not given is not judged) and the **uncovered scenarios** (no tag, reference or pattern links them, or their operation is not in this contract). Nothing is invented for either (AC-05). The HTTP entry point returns the proposal review and this coverage together.

**Rank 1 still wins (PRD §9).** In a scenario example a field the contract gives a value (its declared example, its first `enum` value) keeps the contract's value; the row's value fills the fields the contract leaves open. The validity check of a row is independent of the resolution: a row value outside the contract marks the example `OutsideContract` whatever value wins.

### Candidates from traffic

Event model: [Traffic reception](../domain/event-model/traffic-reception/README.md).

Test design is Traffic observation's customer (E2.3): it reads the exchanges of a team space through `ListObservedExchanges` and translates each `ObservedExchange` into its own `ObservedCall` (`ObservedRequest`: `CallTarget` and `ObservedInput`; `ObservedResponse`), so no type of `domain.traffic` enters the Core. `ObservedCalls.candidatesFor(RestContract)` matches each call against the contract's operations (`OperationTemplates`: segment by segment, a `{name}` takes one non-empty segment, URL-decoded; the template with the fewest parameters wins) and answers an `ExampleSet` of the technique `traffic`, its examples named `traffic-1`, `traffic-2`… (`CandidateNumbers`) in the order received. The request headers are never copied into an example. A call whose response has no body gives an example noted `IncompleteExchange` on its response body.

`TrafficCandidates` reads the contracts of the team space (`ListTeamContracts`), those of its bound repository first, one per `ApiIdentity`, and keeps the APIs some call matches, at most 100 candidates each (`ObservedCalls.CANDIDATE_LIMIT`). Each API carries its owner (`ApiTrafficCandidates.owner()`, from `TeamContract.owner()`): `ProposeTrafficExamples` refuses another team's API with `ApiOwnedByAnotherTeam` and proposes the team's own and the common ones (API ownership rule). Paths and queries are percent-decoded leniently (`PercentDecoding`): a bad escape stays as observed, a `+` is a space only in a query. The technique `traffic` is never selected by a code (`Technique.withText`): only traffic produces it.

### Path patterns

Event model: [Path patterns](../domain/event-model/path-patterns/README.md).

`path.naming v1` (`PathNamingV1`, E2.8, PRD §8) names the variable part of each observed path (`ObservedPath`, split into `PathSegments` of `PathSegment`): the path template of a team contract that fits it first (`ContractPathTemplates`, built from the `RestContract`s `TrafficCandidates` also reads, origin « contract »), else segment by segment, a segment holding a digit and not a version (`v1`) being variable: named after the field of the first team dictionary holding its value (`NamingDictionaries`, `NamingDictionary`, origin « dictionary »), else after the nearest fixed segment before it, singular, lower camel case, `Id` appended (`ParameterName.after`, origin « previous segment »), `id` with none. The result is a `PathPattern` of `PatternSegment`s (`FixedSegment`, `NamedSegment` with its `ParameterName` and `NamingOrigin`). It is pure and deterministic, and never names a parameter generically.

A person's decisions (E2.12) are `PathDecision`s: `PathConfirmation` of a pattern, `PathCorrection` from a proposed pattern to a corrected one of the same shape (each parameter renamed or written as the fixed segment it is; `PathCorrectionInvalid` otherwise, or for a generic name). `PathDecisions.decide(proposed, path)` answers the `DecidedPattern` of a path (its `PathPattern` and `PatternStatus`: proposed, confirmed or corrected): the correction of that proposed pattern whose corrected pattern fits the path, fewest parameters first, then the latest; else the proposed pattern, confirmed or not. `ObservedPaths.grouped` groups the paths by decided pattern (`PathPatternGroup`), in arrival order. Decisions are kept as `PathPatternDecided` events (the decision and its `PathDecisionStamp`: `Decider`, time) in the team space's `PathDecisionJournal`, append-only: no aggregate, the patterns are recomputed from the traffic, the contracts, the dictionaries and the journal on every read.

A path a person kept fixed (`PathDecisions.fixedPaths()`) matches only an operation of that exact path in `ObservedCalls.candidatesFor`: `TrafficCandidates` reads the journal too, so the calls to `/orders/history` no longer become candidates of `GET /orders/{orderId}`.

## Value objects

Immutable records, equal by value, validated in their constructor (CONTRIBUTING.md § Where code belongs).

| Value object | Holds | Rule it guards |
| --- | --- | --- |
| `ContractDocument` | document name, content as text | Neither is empty. Source-neutral: an uploaded file, or the contract of an API imported in Microcks (`RetrieveImportedContract`). |
| `ContractLocation` | the shared-kernel `RepositoryBranch` (repository and branch) and a `ContractPath` | Where a contract file lives in a git repository (E1.1). |
| `ContractPath` | the path of a file relative to the repository root (`openapi.yaml`, `contracts/order-api.yaml`) | Not blank; `/`-separated segments, none empty, `.` or `..`, no `\\`: a path never leaves the repository (`RepositoryLocationInvalid`). |
| `RestContract` | `ApiIdentity` (API name, API version), `ContractPaths` (the `ContractOperations` and the `UnresolvedReferences`) | Built only by `ContractReader`. `ContractOperations` is a first-class collection: at least one operation, else `ContractWithoutOperation`; operation keys unique, else `DuplicateOperation`. |
| `ContractOperation` | `OperationKey`, `OperationSpec`: a `RequestSpec` (`ParameterSpecs`, optional body `SchemaSpec`) and the `ResponseSpecs` (every response the contract declares, in contract order) | Its nominal response is the first declared success response (2xx); its validation error response is the first declared `400`, else the first declared `422`. |
| `ResponseSpec` | status, optional `DeclaredContent`: `MediaType` and `BodySpec` (optional schema, `DeclaredExamples`) of its first declared media type, and every `MediaType` it declares, in contract order | Status is kept as text, as APIExamples `v1alpha1` requires. The media types tell whether the contract describes a stream (`text/event-stream`, #83); a response built with its content alone declares that content's media type only. |
| `SchemaSpec` | `DeclaredValues` (example, `EnumeratedValues`), `SchemaStructure`: `SchemaType` (type, format) and `SchemaMembers` (`Properties` by name in contract order with their required names, optional items `SchemaSpec`), `SchemaConstraints` | What the techniques read to resolve a value, to vary it and to violate a constraint; no parser type. |
| `SchemaConstraints` | `NumericRange` (minimum, maximum, each inclusive or exclusive; `multipleOf`), `LengthRange` (minLength, maxLength), pattern | What the contract declares about a field's values, read by the ACL; none declared is a valid value (`SchemaConstraints.none()`). The generators respect them (§9, #16); the catalogue algorithms vary them (#12); the pattern is kept as written and violated by the negatives (#10). |
| `RequestField` | where the field is (a parameter, or a property of the body), its `FieldPath`, its `SchemaSpec` | One scalar field of an operation's request: a parameter, or a property of an object body, nested properties written `customer.email`. Arrays are not walked. |
| `UnresolvedReference` | the reference as written (`#/components/schemas/Adress`), the `OperationKey` where it appears | A reference the reader could not resolve; the contract is still read. No scenario of story #23 reads it. |
| `Technique` | one of `nominal`, `declared-error`, `constraint-negative`, `boundary-values`, `equivalence-partitions`, `gherkin`; each catalogue technique names the `AlgorithmRef` it runs | The technique that produced an example and the code a person selects (E1.2, E1.17). `declared-error` and `constraint-negative` select the same `ExampleTechnique`. Until team configuration exists, a catalogue technique runs version 1 of its algorithm. `gherkin`: an example a linked scenario produced (E1.3, story #18); no code selects it, the scenarios do. |
| `AlgorithmRef` | algorithm identifier, version (shared kernel, [context-map.md](context-map.md)) | Identifier not empty, version at least 1; written `boundary.values v1` (E1.12, §8). |
| `ExampleLabel` | the `Technique`, for a catalogue technique its `AlgorithmRef` and, for a `gherkin` example, its `ScenarioTrace` | What every example and every coverage gap cites (E1.2, E1.12, E1.3); its prefix (the algorithm identifier, else the technique code) starts the example names, but a scenario example is named after its scenario (and row). |
| `ValueRank` | one of the six ranks of PRD §9: `contract` 1, `gherkin` 2, `dictionary` 3, `memory` 4, `generators` 5, `ai` 6; and `technique`, before them, for the value a technique sets on the field it varies | The order of the resolution: a lower rank wins (E1.8). No source has rank `technique`: that value is set, not resolved (E1.2). |
| `ValueOrigin` | its `ValueRank` and the source as text: `contract`, `gherkin features/pastry.feature#commander-une-patisserie` (story #18), `dictionary pastry-names.csv` (the word `dictionary` and the file name, story #55), `generators.format v1` (the `AlgorithmRef` text), `technique boundary.values v1` (the value a catalogue technique sets), `dispatch key` (a path parameter numbered so that each example of its operation has its own) | The origin kept for every value (E1.8, E1.12). The core stores and publishes the text untranslated; the review page of `foundry-app` shows each kind in the person's language (E1.21). |
| `ValueDictionary` | the dictionary's file name (`pastry-names.csv`), the field it targets (`name`), its values as text, in file order | One dictionary of the team (E1.1), as Test design reads it from `GenerationSettings`. It targets a field whose name, lower-cased with letters and digits only, equals its own field's (`postal_code` targets `postalCode`, as `generators.format` v1 matches names). |
| `UnusedDictionary` | the dictionary's file name, the field it targets | A dictionary whose targeted field is no parameter and no property of the contract, at any depth of any request or response (story #55 AC-03). |
| `ValuePath` | where a value sits in an example: `request.parameters.name`, `request.body.customer.email`, `response.body[0].price` | Built by the designer from the parameter, body and property names; an array element is written with its index. |
| `ValueField` | the `OperationKey`, the `ValuePath`, the field name, its `SchemaSpec`, the value an enclosing declared example gives it | What a `ValueSource` is asked about. |
| `ResolvedValue` | `ExampleValue`, `ValueOrigin` | The answer of one source. |
| `ValueTrace` | `ValuePath`, `ExampleValue`, `ValueOrigin` | One resolved value of an example and where it came from (E1.8): what the review shows (story #16 mock-up, Review zones 3 and 5). |
| `ValueNote` | `ValuePath`, a reason: `NoRequiredField`, `OutsideContract` | Something the generation reports about a value instead of hiding it: in required-only mode an object without required property gives `{}` (story #16, example 3); a scenario row value the contract rejects (story #18, AC-04). |
| `ValueTraces` | the `ValueTrace` and `ValueNote` values of one example, in the order the designer met them | Equal by value: two generations with the same seed give equal traces (AC-04). |
| `ValueLanguage` | one of `fr` (country `FR`, currency `EUR`), `en` (country `US`, currency `USD`) | The language and country the name, postal code, phone, country and currency generators follow; translated from the space's language (§9 table). |
| `Properties` | the property schemas by name, in contract order, and the names the object requires | A required-only example keeps only the required names (E1.16). |
| `ExampleName` | the example's name within its operation | Prefixed by what produced it (§ Example names), so names are unique within an operation. The name also carries the technique in the APIExamples file. |
| `ExampleKey` | `OperationKey`, `ExampleName` | Identifies an example. Each technique names its examples with its own prefix (§ Example names), so two techniques never produce the same key. |
| `Example` | `ExampleKey`, `ExampleLabel`, `ExampleExchange` (request: parameters, optional body; response: status, media type, body), `ValueTraces` | One example of an operation, produced by one technique; its values traced to their origin (E1.8). The field a `boundary-values` or `equivalence-partitions` example sets is traced to its technique (`technique boundary.values v1`); the field a `constraint-negative` example violates is not traced. A response field reuses the value its request gave the field of the same name, with its origin (§ Domain services, `ValueResolution`). Valid unless a value is noted `OutsideContract` (a scenario row value the contract rejects, E1.3); only valid scenario examples are written into the APIExamples file. |
| `ExampleSet` | the examples of one contract | A first-class collection, in design order: no `ExampleKey` twice. Its valid examples (none noted `OutsideContract`) are what the scenario generation writes. |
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
| `CallTarget` | an observed method and path, as received | Neither blank. |
| `ObservedInput` | the observed query and the `ObservedBody` of the request, when there is one | Its query parameters decoded, the first value of a name kept. |
| `ObservedBody` | an observed body and its `MediaType` | JSON when the media type says so and the text parses, else the text as a string. |
| `ObservedRequest`, `ObservedResponse`, `ObservedCall` | one exchange as Test design reads it: the `CallTarget` and `ObservedInput`; the status and the `ObservedBody` | An `ObservedCall` gives one candidate `Example` for an `OperationMatch`. |
| `OperationTemplate`, `OperationTemplates` | the path template of an `OperationKey`; those of one contract | Method case-insensitive; one segment per segment; a `{name}` matches one non-empty segment. Several match: the fewest parameters wins, then contract order. |
| `OperationMatch`, `PathValues` | the `OperationKey` a call matched and the path parameter values it gave | — |
| `ObservedCalls` | the calls of a team space, a first-class collection | `candidatesFor(RestContract)`: one `traffic-N` example per call that matches. |
| `ObservedPath`, `PathSegments`, `PathSegment` | a path as observed, its segments | A segment holding a digit and not a version (`v1`, `v2.1`) is variable; one without a digit is a word. |
| `ParameterName` | the name of a path parameter | Not blank, no `/`, `{` or `}`; `after(word)`: singular, lower camel case, `Id` appended (`order-lines` → `orderLineId`); `generic()` for `param`, `param1`, `arg2`… |
| `NamingOrigin` (`NamingSource`) | where a name comes from: contract, dictionary, previous segment or person, and its detail (the API, the dictionary, the segment) | — |
| `PathPattern`, `PatternSegment` (`FixedSegment`, `NamedSegment`) | a path pattern (`/orders/{orderId}`) | Parsed from text (`PathPatternInvalid` otherwise); fits a path segment by segment; distinct names. |
| `PathConfirmation`, `PathCorrection` (`PathDecision`), `PathDecisions` | the decisions of a team space, in the order taken | A correction keeps the proposed shape and names nothing generically (`PathCorrectionInvalid`); `decide` and `fixedPaths` as above. |
| `PatternStatus`, `DecidedPattern`, `PathPatternGroup`, `ObservedPaths` | the status of a pattern; a pattern and its status; the paths it holds | Grouped in arrival order. |
| `PathPatternDecided`, `PathDecisionStamp`, `Decider` | one decision as journaled: who and when | `Decider` not blank. |

The technique cannot be written inside the APIExamples file: `v1alpha1` forbids extra properties on an example, its request and its response. It is carried by the prefix of the example name in the file (§ Example names) and by the review item's provenance in Proposal and decision, where the review shows it with its algorithm (story #23 AC-01, story #10 AC-01, story #12 AC-01, AC-02).

## Algorithm catalogue

Event model: [boundary values and equivalence partitions](../domain/event-model/boundary-values-and-partitions/README.md).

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
| `ExampleTechnique` | The one extension point of the test design techniques: for one `ContractOperation` and the generation's `ValueResolution`, the `ExampleDesign` it designs (its examples, its coverage gaps, its notices) | Implemented by each technique; a technique prefixes the names of its examples (§ Example names). Pure and deterministic. |
| `ExampleDesigner` | Designs the examples of a `RestContract` with an ordered list of `ExampleTechnique` and returns the `ExampleDesign` | For each operation in contract order, each technique in list order adds its design; an example whose request asks for a stream the operation does not describe is left out, whatever technique designed it, and the operation gets the notice `StreamingNotDescribed` (§ OpenAI-compatible contracts and streaming). `ExampleDesigner.standard()` is `nominal`, then `declared-error`; `AlgorithmCatalog.designerFor` builds the list of a selection. Pure and deterministic. |
| `NominalExampleDesigner` | The `ExampleTechnique` of the `nominal` example: one per operation | Pure and deterministic: no clock, randomness or I/O. Each value follows the `ValueResolution`; the response conforms to the operation's response schema (story #23 AC-01). Reports nothing. |
| `DeclaredErrorDesigner` | The `ExampleTechnique` of declared error responses (E1.2) and of the negatives they receive (E1.17) | See § Declared errors and negatives. Never adds an example for a status the operation does not declare. |
| `ConstraintExampleDesigner` | The `ExampleTechnique` of a catalogue technique: its `ExampleLabel` and its `DesignAlgorithm`; walks every `RequestField` of the operation and makes one example per `DesignedValue` | The example's request is the nominal request with that one field set to the value (its other values resolved by the `ValueResolution` as in the nominal example; the set field traced to the technique, in place of its resolved value); a valid value takes the nominal response, an invalid value the validation error response. A field without value → `CoverageGap` `no-constraint`; an invalid value without a validation error response → no example, and one `CoverageGap` `no-error-response` for the field only when none of its values gave an example. A `DesignReport` holds each `CoverageGap` once (a path parameter and a body field of the same name make one). A new catalogue technique is one more `DesignAlgorithm`, not a new designer. |
| `ValueResolution` | The chain of PRD §9 for one generation: the `ExamplesMode` and the `ValueSource` of each available rank, asked in rank order; the first answer wins and its `ValueOrigin` is kept in the example's `ValueTraces` (E1.8) | One source per rank. Built from the seed, the mode, the `ValueLanguage` and the `DrawSource`: `ContractValues` (rank 1) and `FormatGenerators` (rank 5); both `GenerateExamples` and `GenerateExamplesFromScenarios` add `TeamDictionaries` (rank 3, #55) with `with`, and `ScenarioExampleDesigner` adds `GherkinValues` (rank 2, #18) per example. The chain sorts by rank, so no caller changes. Before the chain, a response field reuses the value already recorded for the request field of the same path (`request.body.<path>`), else for a property of the response body, the request parameter of that name, when its schema accepts it (`SchemaSpec.accepts`: type, enumeration, range, known format, pattern, length) (E1.8). Each `ExampleDesigner` or `ScenarioExampleDesigner` design starts `renewed`: a path parameter of an operation takes the first value no earlier example of that operation took — the resolved one, then the other values of the sources (`alternativesOf`: the team dictionaries' values in the order their draws give), then a numbered one, origin `dispatch key`, each besides the resolved one only if the schema accepts it, else the resolved value is kept; a value a technique sets on a path parameter is taken as it is — so Microcks, which dispatches on the path (URI_PARTS), serves every example (PRD §5). |
| `ValueSource` | One rank of PRD §9: its `ValueRank` and the `ResolvedValue` it gives a `ValueField`, or none | Public in `domain.design` so that the stories of ranks 2, 3, 4 and 6 implement it; pure: what a source needs (a dictionary, a scenario) is given to it when the chain is built. Consumers: #18 (rank 2, `GherkinValues`), #55 (rank 3, `TeamDictionaries`). `alternativesOf` (default none) gives its other values for a path parameter whose first value is taken. **Evolution rule:** additions only; `ValueField` gains fields, never changes one. |
| `ContractValues` | `ValueSource` of rank 1, origin `contract` | The value an enclosing declared example gives the field (the operation's or media type's example, then a member of the enclosing object's or array's example), then the schema's `example`, then its first `enum` value. |
| `TeamDictionaries` | `ValueSource` of rank 3, the team's dictionaries (E1.1, E1.8), origin `dictionary <file name>`; answers which dictionaries are unused for a contract | Built from the `Seed`, the `ValueDictionary` values, in file-name order, and the `DrawSource`. For a field, the first dictionary that targets it and holds a value of the field's type answers; the value is drawn among those values with `Draws` keyed (`FieldDraws`, `DrawKey`) by the seed, the text `dictionary <file name>` and the field (operation key and `ValuePath`) and taken from the `DrawSource` port, as for the generators: same contract, same dictionary, same seed, same value (E1.7). A value fits its field's type: any text for a `string` or a schema without type, written as a JSON string; a JSON integer for an `integer`; a JSON number for a `number` (`9.90` stays `9.90`); `true` or `false` for a `boolean`; never an object or an array, which the designer composes. A dictionary with no value of the field's type gives none: the next rank is asked. |
| `ScenarioLinker` | Links each `Scenario` of the features to an operation with the `ScenarioMappings` and returns the `ScenarioCoverage` | Its tag first, then a reference mapping naming it, then the first pattern mapping one of its steps matches; a mapping `ref` into a given feature that names none of its scenarios is an orphan; a scenario none links is uncovered. The `.feature` text is never changed. |
| `ScenarioExampleDesigner` | Designs the examples of the linked scenarios whose operation the contract declares: one per row (one without table), technique `gherkin` | Pure. Each example's values follow the `ValueResolution` with `GherkinValues` of that row added at rank 2; a row value the request schema of the field it names rejects is noted `OutsideContract`. |
| `GherkinValues` | `ValueSource` of rank 2, origin `gherkin <ScenarioReference>` | The value a scenario row (or a pattern parameter) gives a scalar field of the same normalized name: a number (written as JSON writes it: `+5` is `5`) or boolean as such where the schema asks for it, else a JSON string; the first cell in file order when two names normalize alike. Built per example; asks nothing else. |
| `FormatGenerators` | `ValueSource` of rank 5, `generators.format` v1, origin `generators.format v1` | The v1 table of PRD §9, first match wins: a declared `pattern`; format `email`, `uuid`, `date`, `date-time`, `uri`, `ipv4`; name `*email*`, `iban`, `siret`, `siren`, `phone`/`telephone`, `firstName`, `lastName`, `zip`/`postalCode`, `country`, `currency` (strings only); a `number` or `integer` within its `SchemaConstraints`. Fictitious values only: `example.com`, `192.0.2.0/24`, ARCEP `01 99 00` and US `555-01xx` phone ranges. Each value is made of `Draws` keyed (`FieldDraws`, `DrawKey`) by the seed, the `AlgorithmRef` and the field (operation key and `ValuePath`) and taken from the `DrawSource` port, never from a clock nor from `java.util.Random`: same seed, same values (NFR-007). A pattern it cannot generate, or a range without a multiple, gives no value: the next rank is asked. |

Objects and arrays are composed by the designer, not by a source: an object without a value of its own is made of its properties' values, an array of its items' values. In complete mode a declared example of an object is taken whole (story #23 behaviour, bytes unchanged). In required-only mode (`ExamplesMode`, E1.16) an object is always composed from its required properties only, each taking the member of the enclosing declared example as its contract value; an object that requires nothing gives `{}` and a `ValueNote` `NoRequiredField`. Splitting a declared example into members reads its JSON text inside the domain (`JsonText`), with no library.

### Declared errors and negatives

Event model: [declared errors and constraint negatives](../domain/event-model/declared-errors/README.md).

- **Error response:** a declared response whose status is three digits starting with `4` or `5`. `default` and ranges (`4XX`) are not error responses: they have no status an example can reproduce.
- **Validation error response:** the first declared `400`, else the first declared `422`. The invalid values of `boundary.values` and `equivalence.partitions` (#12) take the same response (PRD §8).
- **Negatives (`constraint-negative`, E1.17):** one `ConstraintViolation` per constraint of the request body schema, walked from the root through the object properties in contract order: for each field, `type` (a value of another JSON type), `format` (only for formats with a known invalid value: `email` gives `claire.martin`, `date`, `date-time`, `uuid`, `uri`, `ipv4`, `ipv6`), `pattern` (the first of `!`, `0`, `a`, empty text that the pattern does not match), then `required` for a property its object requires (the property is omitted). Each negative takes the nominal request with that one field changed, and the validation error response with its nominal payload.
- **Declared errors (`declared-error`, E1.2):** every other error response, in contract order, gets one example: the nominal request whose path parameters (named in the `OperationKey` path template) take a value absent from the contract, and that response with its nominal payload. A string takes `unknown-<parameter>-<status>`, an integer or number `999<status>`; when that value is declared for the parameter (example or enumeration), the next candidate is taken. The status in the value keeps two error examples of one operation distinct. The validation error response gets a `declared-error` example only when the request body has no constraint to violate.
- **Absence:** an operation without error response gets no `declared-error` and no `constraint-negative` example, and one `DesignNotice` `NoDeclaredErrorResponse` (AC-03). An operation with constraints but no validation error response gets no negative.
- **Out of this story:** constraints of the request parameters (their location and `required` flag are not read yet); `minimum`, `maximum` and lengths are varied by `boundary.values` (#12), not violated by negatives.

### OpenAI-compatible contracts and streaming

Event model: [LLM simulation](../domain/event-model/llm-simulation/README.md).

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
| `DrawSource` | Domain, `domain.design` (passed by `GenerateExamplesHandler` to `ValueResolution`) | « Give me the draws of this key. » Takes a `DrawKey` (the `Seed` and a subject: the `AlgorithmRef`, operation key and `ValuePath` of one field); returns `Draws`: `below(bound)`, a whole number from 0 to the bound excluded, every one as likely; `anyLong()`, 64 drawn bits; `oneOf(choices)`. The same key always gives the same draws (§11 Reproductibilité, E1.7) | `infrastructure.draws.DigestDrawSource`: SHA-256 in counter mode, block `n` = `SHA-256(n as 8 bytes ‖ key text in UTF-8)`, read as unsigned 32-bit words; `below` rejects the words at or above the largest multiple of the bound (no modulo bias). Stable across platforms and Java versions. The domain and the application never use `java.util.Random`, `ThreadLocalRandom`, `SplittableRandom`, `SecureRandom`, `java.util.random` or `Math.random`: `ArchitectureTest.theCoreDrawsOnlyThroughTheDrawSourcePort` fails the build otherwise. Tests of the core use a SplitMix64 test double (`SeededDrawSource`). |

| `MicrocksContracts` | Application, `application.design.port` | « Which REST APIs has Microcks imported? » Returns their `ApiIdentity` values. « Give me the contract of this imported API. » Takes an `ApiIdentity`; returns its `ContractDocument`, or none when Microcks holds no such REST API. Refuses with `MicrocksUnavailable`, or `ContractNotSupported` when the API has no OpenAPI contract | `infrastructure.microcks`: the Anti-Corruption Layer over the Microcks REST API, reads only (`GET`). It lists the services (`/api/services`) and keeps those of type `REST`; it reads a service's resources (`/api/resources/service/{id}`) and answers its main `OPEN_API_SPEC` resource, name and content unchanged. It keeps the base path of `foundry.microcks.url` (`https://tools.example/microcks`). Authentication: with a configured token endpoint (`foundry.microcks.token-url`, never taken from Microcks, so a Microcks that is not the expected one cannot make Foundry send its secret elsewhere; HTTPS whenever a secret is set, plain HTTP only on the loopback interface), it takes a token with the client-credentials grant of the read-only service account (`foundry.microcks.client-id`, secret read from the file `foundry.microcks.client-secret-path`) and keeps it until shortly before it expires; without one, it reads anonymously. Every exchange, body included, is bounded by `foundry.microcks.timeout` and no lock is held while waiting. No answer within the timeout, an error status, a refused token or no `foundry.microcks.url` → `MicrocksUnavailable`. An API Microcks does not hold gives no contract, and `RetrieveImportedContract` refuses it with `ImportedApiNotFound`. The repository of each API comes from its main-artifact importer jobs (`/api/jobs`, `repositoryUrl`), read by `ImporterRepositories`: a GitHub file (`github.com`, `raw.githubusercontent.com`, the REST API of `foundry.github.url`, a GitHub Enterprise Server's web host) names a GitHub repository; an Azure DevOps file (`dev.azure.com/{organization}/{project}/_apis/git/repositories/{name}/items…` or `…/_git/{name}…`, the legacy `{organization}.visualstudio.com/{project}/…`, and the same forms under the Azure DevOps Server of `foundry.azure-devops.url`) names an Azure DevOps repository (`AzureDevOpsImporterRepositories`); hosts in lower case, `www.` and the default port dropped, the path normalized (a `.` or `..` segment left over names none) and each segment percent-decoded apart (an encoded `/` is no git name), a repository given by its id naming none. An importer that names no repository is logged once as a warning, by its name and why, never its URL. A URL names a repository of its own forge only; any other host (GitLab, a plain HTTP server) names none, so its API is common. Proven against a real Microcks in a container (§11 Tests). |
| `RepositoryContracts` | Application, `application.design.port` | « Give me the content of this file on this branch. » Takes a `ContractLocation`; returns its `ContractDocument`, or none when the branch holds no such file or the forge's App does not reach the repository. Refuses with `RepositoryUnavailable` | `infrastructure.github.GitHubContracts`: the Anti-Corruption Layer over the GitHub REST API, reads only. As the GitHub App (`foundry.github-app.id`, key from the file `foundry.github-app.private-key-path`), it finds the repository's installation (`GET /repos/{owner}/{repo}/installation`), takes an installation token limited to that repository, and reads the file (`GET /repos/{owner}/{repo}/contents/{path}?ref={branch}`, base64 content). Explicit API URL `foundry.github.url` (`https://api.github.com`, the base path of a GitHub Enterprise Server kept); tokens travel over HTTPS only, plain HTTP on the loopback interface only; every exchange bounded by `foundry.github.timeout`. No App configured, no answer within the timeout or an error status → `RepositoryUnavailable`. Proven against GitHub simulated by a real Microcks in a container (§11 Tests). `infrastructure.azuredevops.AzureDevOpsContracts`: the same gateway over the Azure DevOps REST API, reads only: `GET {organization}/{project}/_apis/git/repositories/{repository}/items?path={path}&versionDescriptor.version={branch}&includeContent=true`, the file's text as its content; a project, repository or file it does not reach (404) → none. Token from the file `foundry.azure-devops.token-path` (a personal access token sent as Basic, or a service principal's bearer token, `foundry.azure-devops.token-kind`), read again at each exchange so a rotated Secret is taken; explicit URL `foundry.azure-devops.url` (`https://dev.azure.com`, or an Azure DevOps Server's `https://server/tfs`), HTTPS only, plain HTTP on the loopback interface only; every exchange bounded by `foundry.azure-devops.timeout`. Proven against Azure DevOps simulated by a real Microcks. `infrastructure.forge.ForgeRoutes` routes each location to the gateway of its repository's forge. |
| `RepositoryContractFiles` | Application, `application.design.port` | « Which files does this branch hold? » Takes a `RepositoryBranch`; returns their paths, none when the forge's identity does not reach the repository or the branch. Refuses with `RepositoryUnavailable` | `infrastructure.github.GitHubContracts`: as the GitHub App, with an installation token that may read contents, `GET /repos/{owner}/{repo}/git/trees/{branch}?recursive=1`, the paths of its `blob` entries; same URL, timeout and HTTPS rules as `RepositoryContracts`. Azure DevOps has no implementation yet: `ForgeRoutes` answers `RepositoryUnavailable` for it. |
| `ScenarioReader` | Application, `application.design.port` | « Read the scenarios of this feature document. » Takes a `FeatureDocument`; returns its `Scenario` values in file order (Scenario, Scenario Outline, those under a `Rule`) | `infrastructure.gherkin`: the Anti-Corruption Layer over `io.cucumber:gherkin` (PRD §18): names, tags, step texts and `Examples` rows become the design's own values; no Cucumber message type leaves it. |
| `PathDecisionJournal` | Application, `application.design.port` | « Keep this path decision » and « Which path decisions has this team space taken? », in the order kept | `infrastructure.persistence.design.FilePathDecisionJournal`: one JSON object per line in `<foundry.decisions.directory>/<team space>/path-decisions.jsonl`, appended under an exclusive file lock, read under a shared one; a line it cannot read is skipped with a warning; a team space reads only its own file (§11 Isolation). |
| `PathDecisionClock` | Application, `application.design.port` | « What time is it? » for a decision | The system clock, wired in `foundry-app`. |

### Contract loading: inputs and outputs for its named consumers

The research names two later consumers of contract loading. `ContractReader` carries what they need now; nothing is built for them in this story.

| Consumer | Needs | Covered by |
| --- | --- | --- |
| #29 Microcks contracts | read a contract Microcks already imported, show its operations, generate from it | built: the input `ContractDocument` is source-neutral; `RetrieveImportedContract` reads it through `MicrocksContracts` and the entry point passes it to the same `InspectContract` and `GenerateExamples` (§ Contracts imported in Microcks) |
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
| `SeedMissing` | `RetrieveGenerationSettings` (Team context) | Passed on unchanged: names the file `.foundry/config.yaml` and the key `seed` ([teamcontext.md](teamcontext.md) § Refusals). |
| `DictionaryNotReadable` | `RetrieveGenerationSettings` (Team context) | Passed on unchanged: names the dictionary file ([teamcontext.md](teamcontext.md) § Refusals); nothing is submitted. |
| `ContractNotSupported` | `ContractReader` | Names the supported contracts, REST (OpenAPI 3.x); French text « seuls les contrats REST (OpenAPI 3.x) sont pris en charge » (story #23 AC-04). The core returns the reason; the text lives in the message files (CONTRIBUTING.md § Naming). |
| `ContractWithoutOperation` | `ContractOperations`, while `ContractReader` builds the `RestContract` | HTTP 422. « the contract declares no operation »; French text « le contrat ne déclare aucune opération ». |
| `DuplicateOperation` | `ContractOperations`, while `ContractReader` builds the `RestContract` | HTTP 422, with the `OperationKey` declared twice. « the contract declares the operation {0} twice »; French text « le contrat déclare deux fois l'opération {0} ». |
| `TechniqueNotSupported` | `Technique` (from a code) | Names the unknown technique code. |
| `MicrocksUnavailable` | `MicrocksContracts` | HTTP 503. « Microcks unavailable »; French text « Microcks indisponible ». The other contract sources stay usable. |
| `ImportedApiNotFound` | `RetrieveImportedContract`, when `MicrocksContracts` holds no such API | HTTP 404, with the API name and version. « no API {0} imported in Microcks »; French text « aucune API {0} importée dans Microcks ». |
| `RepositoryContractNotFound` | `RetrieveRepositoryContract`, when the team space does not allow the repository (before the forge is asked, so another team's repository is never revealed) or `RepositoryContracts` finds no such file | HTTP 404, with the path, branch and repository. « no contract {0} on the branch {1} of {2} »; French text « aucun contrat {0} sur la branche {1} de {2} ». |
| `RepositoryUnavailable` | `RepositoryContracts` | HTTP 503, naming the forge. « GitHub unavailable », « Azure DevOps unavailable »; French text « GitHub indisponible », « Azure DevOps indisponible ». The other contract sources stay usable. |
| `RepositoryLocationInvalid` | `RepositoryName`, `BranchName` (shared kernel), `ContractPath` | HTTP 400, naming the text refused. |
| `DuplicateAlgorithm` | `AlgorithmCatalog` | Names the `AlgorithmRef` and both sources; Foundry does not start (§8, story #12 AC-04). The composition root writes the text from the message files. |
| `AlgorithmNotFound` | `AlgorithmCatalog` | Names the `AlgorithmRef` a technique needs and no declared algorithm provides. |
| `ApiOwnedByAnotherTeam` (shared kernel) | `ProposeTrafficExamples`, `ProposeImportedApiExamples`, `ProposeContractExamples`, `ProposeScenarioExamples`, `CorrectContract`, for an API another team owns | HTTP 403, with the API and its owner teams. « {0} belongs to the team {1}: only its team changes it ». |
| `RepositoryOwnedByAnotherTeam` (shared kernel) | `ProposeRepositoryContractExamples`, `OpenPullRequest`, for a repository bound to another team | HTTP 403, with the repository and its owner teams. « The repository {0} belongs to the team {1}: only its team proposes examples of its contracts and opens pull requests onto it ». |
| `TrafficCandidatesNotFound` | `ProposeTrafficExamples`, when traffic gave the API no candidate | HTTP 404, with the API name and version. « traffic gave no candidate for {0} »; French text « le trafic n'a donné aucun candidat pour {0} ». |
| `PathPatternNotFound` | `ConfirmPathPattern`, `CorrectPathPattern`, when the pattern is not one of the team space's patterns now | HTTP 404, with the pattern. « no path pattern {0} in the traffic of this team space »; French text « aucun motif de chemin {0} dans le trafic de cet espace ». |
| `PathPatternInvalid` | `PathPattern` | HTTP 400, with the text refused. « {0} is not a path pattern: write it /orders/{orderId} »; French text « {0} n'est pas un motif de chemin : écrivez-le /orders/{orderId} ». |
| `PathCorrectionInvalid` | `PathCorrection` | HTTP 400, with both patterns. « {1} does not correct {0}: keep its segments, rename a parameter or write the fixed segment, never a generic name »; French text « {1} ne corrige pas {0} : gardez ses segments, renommez un paramètre ou écrivez le segment fixe, jamais un nom générique ». |

## Components

```mermaid
flowchart LR
  InspectContract[InspectContract: Query] --> ContractReader[ContractReader: Gateway]
  ListImportedApis[ListImportedApis: Query] --> MicrocksContracts[MicrocksContracts: Gateway]
  ListImportedApis --> ImportedApis[ImportedApis: Read Model]
  RetrieveImportedContract[RetrieveImportedContract: Query] --> MicrocksContracts
  RetrieveImportedContract --> ContractDocument
  MicrocksContracts --> ApiIdentity[ApiIdentity: Value Object]
  RetrieveRepositoryContract[RetrieveRepositoryContract: Query] --> RepositoryContracts[RepositoryContracts: Gateway]
  RetrieveRepositoryContract --> ContractDocument
  RepositoryContracts --> ContractLocation[ContractLocation: Value Object]
  ContractLocation --> RepositoryBranch[RepositoryBranch: Value Object]
  ContractLocation --> ContractPath[ContractPath: Value Object]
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
  GenerateExamples --> RetrieveGenerationSettings[RetrieveGenerationSettings: Query]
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
  Example --> ValueTraces[ValueTraces: Value Object]
  ValueTraces --> ValueTrace[ValueTrace: Value Object]
  ValueTraces --> ValueNote[ValueNote: Value Object]
  ValueTrace --> ValueOrigin[ValueOrigin: Value Object]
  ExampleDesigner --> ValueResolution[ValueResolution: Domain Service]
  NominalExampleDesigner --> ValueResolution
  ValueResolution --> ContractValues[ContractValues: Domain Service]
  ValueResolution --> TeamDictionaries[TeamDictionaries: Domain Service]
  TeamDictionaries --> ValueDictionary[ValueDictionary: Value Object]
  TeamDictionaries --> UnusedDictionary[UnusedDictionary: Value Object]
  ValueResolution --> FormatGenerators[FormatGenerators: Domain Service]
  FormatGenerators --> ValueLanguage[ValueLanguage: Value Object]
  ApiExamplesWriter --> ExamplesFileName[ExamplesFileName: Value Object]
  ExamplesFileName --> ApiSlug[ApiSlug: Value Object]
  GenerateExamples --> ReviewItemDraft[ReviewItemDraft: Value Object]
  GenerateExamples --> CoverageGapDraft[CoverageGapDraft: Value Object]
  GenerateExamples --> SubmittedFile[SubmittedFile: Value Object]
  GenerateExamples --> SubmittedNotice[SubmittedNotice: Value Object]
  GenerateExamples --> ProposalNoteDraft[ProposalNoteDraft: Value Object]
  GenerateExamples --> TeamDictionaries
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

`SubmitProposal`, its published records `ReviewItemDraft`, `CoverageGapDraft`, `SubmittedNotice`, `ProposalNoteDraft` and `SubmittedFile`, and `ProposalSubmitted` belong to Proposal and decision; they appear here as the call that ends `GenerateExamples` and `GenerateExamplesFromScenarios`. `ExampleTechnique` and `DesignAlgorithm` are drawn as domain services: they are interfaces whose implementations hold the rules. `AlgorithmCatalog` is the Read Model of `LoadAlgorithmCatalog`, immutable once built. `RetrieveGenerationSettings` and `RetrieveGherkinMappings` belong to Team context; they appear here as the calls that open the generations.
