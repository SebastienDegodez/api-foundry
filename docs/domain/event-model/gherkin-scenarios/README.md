# Gherkin scenarios

The team's `.feature` files produce examples: each scenario is linked to an operation (tag, then reference, then step pattern) and each `Examples` row gives one example, its values at rank 2 of PRD §9. The feature files are only read, never written.

Contexts: [Test design](../design.md), [Team context](../teamcontext.md), [Proposal and decision](../proposal.md). Tactical design: [design.md](../../../architecture/design.md) § Examples from Gherkin. PRD: E1.3, §9 rank 2, §14, §19 Générer zone 5.

```mermaid
timeline
  title Gherkin scenarios
  section Command
    ITeamSpaceMappings.GherkinOf : Query from Test design, raises no event
    GenerateExamplesFromScenarios : links the scenarios, designs one example per Examples row and submits them
    TraceScenarios : Query, raises no event
    CheckScenarioFile : Query, raises no event
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    MappedScenarios : scenario references and step patterns of .foundry/mappings.yaml
    ProposalReview : each scenario item with its scenario, link origin, values and notes
    ScenarioCoverage : linked scenarios, orphan references, uncovered scenarios
    ScenarioFileSummary : one file, its scenarios and the operations they link to
```

## Give a Gherkin generation the team's mappings

Context: Team context. Trigger: Test design, through the open host service `Foundry.Application.Shared.TeamContext`, before it links scenarios.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ITeamSpaceMappings.GherkinOf` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `MappedScenarios` | `References: list of (Source: text, Operation: OperationKey)`, `Patterns: list of (Source: text, Operation: OperationKey)` |

A team space without `.foundry/mappings.yaml`, or without its section `gherkin`, has no mapping: its scenarios link by tag only. A file larger than 1 MiB, one whose real path leaves the team space's folder, or one that cannot be read reads as no mapping, logged (§11 Isolation; one bad file never fails a generation); an entry without source or operation is skipped alone. The same mappings give each step of a [workflow](../scenario-workflows/README.md) its operation.

Observed: through `ProposalReview.Items[].Scenario` and `ScenarioCoverage` (below).

## Generate examples from the Gherkin

Context: Test design. Trigger: a person asks for the examples of a contract from the team's feature files, through the API or at step 2 of the Generate screen. The contract is an uploaded file or an API Microcks imported, named by its name and version (`RetrieveChangeableImportedContract`: the owner of that named API decides before its contract is read). The caller creates the proposal identifier. Before designing, the command asks Team context for the [generation settings](../value-resolution/README.md#give-a-generation-its-settings) and the Gherkin mappings (above).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamplesFromScenarios` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Features: list of FeatureDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | `Items[].Technique` = `gherkin`, `Items[].Scenario: ScenarioProvenance` (`Reference: ScenarioReference`, `Link: one of tag \| reference \| pattern`), `Items[].Values` with `Origin` = `gherkin <reference>` where rank 2 answered, `Items[].Notes` with `Reason: one of NoRequiredField \| OutsideContract \| SharedIdentifier`, `Notes` with `UncoveredScenario` and the reference of each scenario nothing links ([coverage](../coverage/README.md)); the rest as in [Read a proposal for review](../proposal-review/README.md#read-a-proposal-for-review) |

Refusals: `TooManyScenarioFiles` (more than 20 files), `ScenarioFileTooLong` (a file of more than 256 Ki characters), both before any file is read; `ApiOwnedByAnotherTeam`, `ApiOwnerUnknown`, `ImportedApiNotFound`, `ContractNotReadable` (a contract that is not UTF-8 text), `SeedMissing`, `ExamplesModeNotSupported`, `ContractNotSupported`, `ContractWithoutOperation`, `DuplicateOperation`; no proposal is submitted. The feature files are never written.

Observed:

- `ProposalReview.Items[].Scenario.Reference` of the item a referenced scenario produced;
- `Items[].Scenario.Link` = `pattern` for the 7 scenarios a step pattern links, and the pattern's parameters among `Items[].Values`;
- `Link` = `tag` for a tagged scenario a pattern also matches;
- two items with `Technique` = `gherkin` for two valid rows, and a third noted `OutsideContract`, absent from `ProposalReview.Files`.

## Trace the scenarios

Context: Test design. Trigger: the same person with the same inputs. A pure read of the links: nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `TraceScenarios` | `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Features: list of FeatureDocument` |
| Outcome | Read Model | `ScenarioCoverage` | `Links: list of (Scenario: ScenarioReference, Operation: OperationKey, Origin: one of tag \| reference \| pattern)`, `OrphanReferences: list of ScenarioReference`, `UncoveredScenarios: list of ScenarioReference` |

Observed: `ScenarioCoverage.Links[].Origin`; `ScenarioCoverage.OrphanReferences` holding the renamed scenario's reference and `ScenarioCoverage.UncoveredScenarios` holding the scenario without correspondence, with no item produced for either.

## Check a scenario file before generating

Context: Test design. Trigger: a person attaches a `.feature` file at step 2 of Generate, once a contract is chosen; again for each attached file when the contract changes. A pure read: nothing is stored, no event is raised. Only a file the check accepts is sent with the generation.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `CheckScenarioFile` | `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Feature: FeatureDocument` |
| Outcome | Read Model | `ScenarioFileSummary` | `Path: text`, `Scenarios: count`, `LinkedOperations: count` |

Refusals: `ScenarioFileTooLong` (more than 256 Ki characters, not read), `ScenarioFileWithoutScenario` (no scenario the Gherkin reader can read: a file that is not Gherkin, or a feature without scenario); the entry point also refuses `ScenarioFileNotText` (not UTF-8 text) and `ScenarioFileMissing`. Each names the file.

Observed: `ScenarioFileSummary.Scenarios` and `ScenarioFileSummary.LinkedOperations` of an attached file; the refusal `ScenarioFileWithoutScenario` of a file that is not Gherkin, which the generation never receives.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Give a Gherkin generation the team's mappings | #18 AC-01, AC-02, AC-05 (E1.3, §14) |
| Generate examples from the Gherkin | #18 AC-01 (reference), AC-02 (pattern), AC-03 (tag wins), AC-04 (`OutsideContract`) (E1.3, §9 rank 2) |
| Trace the scenarios | #18 AC-03, AC-05 (E1.3) |
| Generate examples from the Gherkin (bounds, Microcks contract, step 2 of Generate) | #197 AC-01 (E1.3, §19 Générer zone 5) |
| Check a scenario file before generating | #197 AC-01, AC-02 (E1.3, §19 Générer zone 5) |
