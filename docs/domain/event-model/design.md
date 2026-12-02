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

Same trigger, fields and outcome as D2. Before designing, `GenerateExamples` asks Team context for the seed of `TeamSpaceId` (`RetrieveGenerationSeed`, [teamcontext.md](teamcontext.md), slice T2; since story #16 `RetrieveGenerationSettings`, slice D3).

Refusal: a team configuration without seed returns the error result `SeedMissing` (`File: text`, `Key: text`); no proposal is submitted and no event is raised.

Observed: `ProposalReview.Files` of two generations of the same contract in the same team space, identical byte for byte (AC-02); the `SeedMissing` error result, its `File` and `Key` (AC-03).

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

### Slice D3 — Generate examples whose values are traced (AC-01, AC-02, AC-03, AC-04; E1.8, E1.16, §11 Reproductibilité)

Same trigger and fields as D2. `GenerateExamples` asks Team context for the generation settings (`RetrieveGenerationSettings`, [teamcontext.md](teamcontext.md), slice T4), builds the `ValueResolution` of the team space (rank 1 contract, rank 5 `generators.format` v1 from the `Seed`, the `ExamplesMode`, the `ValueLanguage`) and designs the examples with it. Each example carries its `ValueTraces`, submitted with its `ReviewItemDraft`.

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
