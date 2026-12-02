# Event model — Test design

Context: Test design (`design`, Core). Tactical design: [docs/architecture/design.md](../../architecture/design.md).
Test design holds no aggregate: it reads a contract, designs examples and submits them to Proposal and decision through its open host service.

## Story #23 — nominal examples from an OpenAPI 3.x contract

```mermaid
timeline
  title Test design — story #23
  section Command
    InspectContract : Query, raises no event
    GenerateExamples : submits the examples for review
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ContractOverview : what the loaded contract holds
    ProposalReview : read in Proposal and decision
```

### Slice D1 — Inspect a contract (AC-04, load step of AC-05)

Trigger: a person loads a contract file. A pure read: nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `InspectContract` | `Contract: ContractDocument` |
| Outcome | Read Model | `ContractOverview` | `ApiName: text`, `ApiVersion: text`, `Operations: list of OperationKey` |

Refusal: a contract that is not OpenAPI 3.x (AsyncAPI, Swagger 2.0, anything else) returns the error result `ContractNotSupported`, whose message names the supported contracts: REST, OpenAPI 3.x (E1.11). An OpenAPI 3.x contract that declares no operation returns `ContractWithoutOperation`; one that declares the same `OperationKey` twice returns `DuplicateOperation`, naming that operation. Both are answered with HTTP 422 and a message. None of these refusals changes state or raises an event.

Observed: `ContractOverview.Operations`; the `ContractNotSupported`, `ContractWithoutOperation` and `DuplicateOperation` error results and their messages.

### Slice D2 — Generate nominal examples (AC-01)

Trigger: a person asks for the examples of the loaded contract. The caller creates the proposal identifier.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | defined in [proposal.md](proposal.md), slice P4 |

`GenerateExamples` designs one nominal example per operation, writes them into one APIExamples `v1alpha1` file and submits that file as a `SubmittedFile` and one `ReviewItemDraft` per example through `SubmitProposal` (Proposal and decision, slice P1), passing the `ProposalId` identifier it received. `ProposalSubmitted` is raised by the `Proposal` aggregate. A contract that is not OpenAPI 3.x returns `ContractNotSupported`, one without operation `ContractWithoutOperation`, one with an operation declared twice `DuplicateOperation` (HTTP 422), as in D1; no proposal is submitted.

Observed: `ProposalReview.Items` (one per operation, `Technique` = `nominal`), `ProposalReview.Files` (one APIExamples file whose example responses conform to their operation's response schema).

## Story #32 — generation with the team's seed

### Slice D2 (extended) — Generate with the team's seed (AC-02, AC-03; E1.7)

Same trigger, fields and outcome as D2. Before designing, `GenerateExamples` asks Team context for the seed of `TeamSpaceId` (`RetrieveGenerationSeed`, [teamcontext.md](teamcontext.md), slice T2; since story #16 `RetrieveGenerationSettings`, slice D8).

Refusal: a team configuration without seed returns the error result `SeedMissing` (`File: text`, `Key: text`); no proposal is submitted and no event is raised.

Observed: `ProposalReview.Files` of two generations of the same contract in the same team space, identical byte for byte (AC-02); the `SeedMissing` error result, its `File` and `Key` (AC-03).

## Story #10 — declared errors and one negative per constraint

```mermaid
timeline
  title Test design — story #10
  section Command
    GenerateExamples : submits nominal, declared-error and constraint-negative examples, and the design notices
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ProposalReview : items with their technique, notices
```

### Slice D3 — Generate the examples of declared errors and constraint negatives (AC-01, AC-02, AC-03)

Trigger: the same `GenerateExamples` command as D2, no technique selected (story #12 adds the selection, slice D5). The design now runs the techniques `nominal` then `declared-error` ([design.md](../../architecture/design.md) § Declared errors and negatives).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | defined in [proposal.md](proposal.md), slice P4: `Items` (with `Technique`), `Notices: list of (Operation: OperationKey, Reason: one of NoDeclaredErrorResponse)` |

`GenerateExamples` submits, besides the files and the review item drafts of D2, one `SubmittedNotice` per `DesignNotice`. No error example is invented: an operation without error response gets only its nominal example and one notice.

Observed: `ProposalReview.Items` (`ItemName` `declared-error-404` with `Technique` = `declared-error`; `negative-format-customer.email` and `negative-required-customer.email` with `Technique` = `constraint-negative`), the examples of `ProposalReview.Files` (response status, request values), `ProposalReview.Notices` (`NoDeclaredErrorResponse` for the operation without error response, message « aucune réponse d'erreur déclarée »).

## Story #12 — boundary values and labelled equivalence partitions

```mermaid
timeline
  title Test design — story #12
  section Command
    LoadAlgorithmCatalog : Query at start-up, raises no event
    GenerateExamples : with the selected techniques
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    AlgorithmCatalog : the versioned algorithms Foundry runs
    ProposalReview : items with technique and algorithm, coverage report
```

### Slice D4 — Load the algorithm catalogue at start-up (AC-04)

Trigger: the application start (the composition root of `foundry-app`). A pure read of the declared algorithms: nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `LoadAlgorithmCatalog` | none |
| Outcome | Read Model | `AlgorithmCatalog` | `Algorithms: list of AlgorithmRef` |

Refusal: two declared algorithms with the same `AlgorithmRef` return the error result `DuplicateAlgorithm` with `Algorithm: AlgorithmRef`, `FirstSource: text`, `SecondSource: text`; Foundry does not start and its message names both sources (§8).

Observed: the `DuplicateAlgorithm` error result, its `Algorithm`, `FirstSource` and `SecondSource`; Foundry not started.

### Slice D5 — Generate boundary values (AC-01, AC-03)

Trigger: a person asks for the examples of the loaded contract with the technique « valeurs limites ».

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Techniques: list of Technique?` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | defined in [proposal.md](proposal.md), slice P4 |

`Techniques` absent or empty means the standard techniques, `nominal` then `declared-error` (stories #23 and #10, slices D2 and D3); `declared-error` and `constraint-negative` select the same technique, and each selected technique runs once, in selection order, for each operation in contract order. With `boundary-values`, each bounded field of a request gives its bounds and the values just outside them, each an example labelled `boundary.values v1`: a valid value on the nominal response, an invalid value on the declared validation error response. A field without bound gives no example and a `CoverageGap` `no-constraint`. An unknown technique code returns `TechniqueNotSupported`; a contract that is not OpenAPI 3.x returns `ContractNotSupported`, as in D1.

Observed: `ProposalReview.Items` (`Technique` = `boundary-values`, `Algorithm` = `boundary.values v1`), the APIExamples file (each example's field value and response status), `ProposalReview.Uncovered`.

### Slice D6 — Generate equivalence partitions (AC-02)

Trigger and steps as D5, with the technique « partitions d'équivalence » (`equivalence-partitions`).

Each constrained field (an enumeration, a supported format, a pattern) gives one valid representative and one invalid value, each an example labelled `equivalence.partitions v1`; the invalid value takes the declared validation error response.

Observed: `ProposalReview.Items` (`Algorithm` = `equivalence.partitions v1`), the APIExamples file (field value and response status of each example).

## Story #83 — simulate the LLM of an application with APIExamples

```mermaid
timeline
  title Test design — story #83
  section Command
    GenerateExamples : submits the examples of an OpenAI-compatible contract and the streaming notice
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ProposalReview : items with their technique, files, notices
```

### Slice D7 — Generate the examples of an OpenAI-compatible contract (AC-01, AC-02, AC-03)

Trigger: the same `GenerateExamples` command as D2 and D3, with no technique selected; no new field, no new command (E1.4). The contract is an OpenAI-compatible OpenAPI 3.x contract; the techniques are those of D3 ([design.md](../../architecture/design.md) § OpenAI-compatible contracts and streaming).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | defined in [proposal.md](proposal.md), slice P4: `Items` (with `Technique`), `Files`, `Notices: list of (Operation: OperationKey, Reason: one of NoDeclaredErrorResponse \| StreamingNotDescribed)` |

Every operation of the contract gets its `nominal` example, whose values the contract declares; a declared `429` gets its `declared-error-429` example; an operation offering a stream it does not describe gets the notice `StreamingNotDescribed` and no example asking for the stream.

Observed: `ProposalReview.Items` (`nominal` for `POST /chat/completions`, `POST /embeddings`, `GET /models`, `GET /models/{model}`; `declared-error-429` with `Technique` = `declared-error`), the examples of `ProposalReview.Files` (request messages and roles, response role, `finish_reason`, embedding of 1536 numbers, model `gpt-4o-mini`, status `429`), `ProposalReview.Notices` (`StreamingNotDescribed` for `POST /chat/completions`, message « réponse en streaming non prise en charge : le contrat ne décrit pas le flux »).

## Story #16 — values resolved in the order of §9, traced to their origin

```mermaid
timeline
  title Test design — story #16
  section Command
    GenerateExamples : resolves each value through the chain of §9 and submits the examples
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ProposalReview : each item's values with their origin, and its notes
```

### Slice D8 — Generate examples whose values are traced (AC-01, AC-02, AC-03, AC-04; E1.8, E1.16, §11 Reproductibilité)

Same trigger and fields as D2, D3, D5, D6 and D7; the error, boundary and partition examples carry their values the same way (the field a technique sets is not traced). `GenerateExamples` asks Team context for the generation settings (`RetrieveGenerationSettings`, [teamcontext.md](teamcontext.md), slice T4), builds the `ValueResolution` of the team space (rank 1 contract, rank 5 `generators.format` v1 from the `Seed`, the `ExamplesMode`, the `ValueLanguage`) and designs the examples with it. Each example carries its `ValueTraces`, submitted with its `ReviewItemDraft`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | `Items[].Values: list of (Path: text, Value: text, Origin: text)`, `Items[].Notes: list of (Path: text, Reason: one of NoRequiredField)`; the rest as in [proposal.md](proposal.md), slice P4 |

Refusals: as D2, plus `ExamplesModeNotSupported` from Team context; no proposal is submitted.

Observed: `ProposalReview.Items[].Values` — the value and `Origin` = `contract` of a field the contract declares (AC-01); `Origin` = `generators.format v1`, an `example.com` email and an IBAN with a valid key (AC-02); only the required fields in required-only mode, every field in complete mode (AC-03); the same generated values for the same seed (AC-04). `ProposalReview.Items[].Notes` — `NoRequiredField` for an object that requires nothing (AC-03, example 3).

## Story #18 — Gherkin scenarios linked to the examples they produce

```mermaid
timeline
  title Test design — story #18
  section Command
    GenerateExamplesFromScenarios : links the scenarios, designs one example per Examples row and submits them
    TraceScenarios : Query, raises no event
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ProposalReview : each scenario item with its scenario, link origin, values and notes
    ScenarioCoverage : linked scenarios, orphan references, uncovered scenarios
```

### Slice D4 — Generate examples from the Gherkin (AC-01, AC-02, AC-03, AC-04; E1.3, §9 rank 2)

Trigger: a person asks for the examples of a contract from the team's feature files. The caller creates the proposal identifier. Before designing, the command asks Team context for the generation settings (slice T4) and the Gherkin mappings (`RetrieveGherkinMappings`, [teamcontext.md](teamcontext.md), slice T5).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamplesFromScenarios` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Features: list of FeatureDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | `Items[].Technique` = `gherkin`, `Items[].Scenario: ScenarioProvenance` (`Reference: ScenarioReference`, `Link: one of tag \| reference \| pattern`), `Items[].Values` with `Origin` = `gherkin <reference>` where rank 2 answered, `Items[].Notes` with `Reason: one of NoRequiredField \| OutsideContract`; the rest as in [proposal.md](proposal.md), slice P4 |

Refusals: as D3 (`SeedMissing`, `ExamplesModeNotSupported`, `ContractNotSupported`, `ContractWithoutOperation`, `DuplicateOperation`); no proposal is submitted. The feature files are never written.

Observed: `ProposalReview.Items[].Scenario.Reference` of the item a referenced scenario produced (AC-01); `Items[].Scenario.Link` = `pattern` for the 7 scenarios a step pattern links and the pattern's parameters among `Items[].Values` (AC-02); `Link` = `tag` for a tagged scenario a pattern also matches (AC-03); two items with `Technique` = `gherkin` for two valid rows and a third noted `OutsideContract`, absent from `ProposalReview.Files` (AC-04).

### Slice D5 — Trace the scenarios (AC-03, AC-05; E1.3)

Trigger: the same person, the same inputs: a pure read of the links; nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `TraceScenarios` | `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Features: list of FeatureDocument` |
| Outcome | Read Model | `ScenarioCoverage` | `Links: list of (Scenario: ScenarioReference, Operation: OperationKey, Origin: one of tag \| reference \| pattern)`, `OrphanReferences: list of ScenarioReference`, `UncoveredScenarios: list of ScenarioReference` |

Observed: `ScenarioCoverage.Links[].Origin` (AC-03); `ScenarioCoverage.OrphanReferences` holding the renamed scenario's reference and `ScenarioCoverage.UncoveredScenarios` holding the scenario without correspondence, with no item produced for either (AC-05).

## Story #55 — values from the team's dictionaries

```mermaid
timeline
  title Test design — story #55
  section Command
    GenerateExamples : resolves rank 3 from the team's dictionaries and reports the unused ones
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ProposalReview : values citing their dictionary, and the unused dictionaries
```

### Slice D6 — Generate with the team's dictionaries (AC-01, AC-02, AC-03; E1.1, E1.8)

Same trigger and fields as D3. `GenerateExamples` (and `GenerateExamplesFromScenarios`, slice D4) asks Team context for the generation settings (slice T4 extended, [teamcontext.md](teamcontext.md)), which now hold the team's dictionaries, adds them to the `ValueResolution` at rank 3 (`TeamDictionaries`) and designs the examples. It submits one proposal note `UnusedDictionary` per dictionary whose targeted field the contract does not have.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | `Items[].Values: list of (Path: text, Value: text, Origin: text)`, `Notes: list of (Reason: one of UnusedDictionary, Parameters: list of text)`; the rest as in [proposal.md](proposal.md), slice P4 |

Refusals: as D3, plus `DictionaryNotReadable` from Team context; no proposal is submitted.

Observed: `ProposalReview.Items[].Values` — a value of the dictionary and `Origin` = `dictionary pastry-names.csv` for a field the contract gives no value (AC-01); `Origin` = `contract` for a field the contract gives a value, even when a dictionary targets it (story #16 AC-01, 4.4 over 9.90); the new values after the dictionary changed (AC-02). `ProposalReview.Notes` — `UnusedDictionary` with `vat-numbers.yaml` and `vatNumber` (AC-03).
