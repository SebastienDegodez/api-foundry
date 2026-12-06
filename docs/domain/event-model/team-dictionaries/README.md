# Team dictionaries

A team keeps value dictionaries in `.foundry/dictionaries/`; generations draw from them at rank 3 of PRD §9 and report the ones they cannot use.

Contexts: [Team context](../teamcontext.md), [Test design](../design.md), [Proposal and decision](../proposal.md). Tactical design: [teamcontext.md](../../../architecture/teamcontext.md) § Gateway (`ITeamFolderGateway`), [design.md](../../../architecture/design.md) § Domain services (`TeamDictionaries`). PRD: E1.1, E1.8, §11 Isolation.

```mermaid
timeline
  title Team dictionaries
  section Command
    ListDictionaries : Query, raises no event
    RetrieveGenerationSettings : Query from Test design, raises no event
    GenerateExamples : resolves rank 3 from the team's dictionaries and reports the unused ones
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    DictionaryList : the dictionaries of the caller's team space
    GenerationSettings : with the content of the team's dictionaries
    ProposalReview : values citing their dictionary, and the unused dictionaries
```

## List the dictionaries of a team space

Context: Team context. Trigger: a member of a team space opens its dictionaries.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListDictionaries` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `DictionaryList` | `Names: list of text` |

Only the dictionaries of that team space are listed; a dictionary of another team space never appears (§11 Isolation).

Observed: `DictionaryList.Names`.

## Give a generation the team's dictionaries

Context: Team context. Same trigger as [Give a generation its settings](../value-resolution/README.md#give-a-generation-its-settings). `RetrieveGenerationSettings` reads the `.csv`, `.yaml` and `.yml` files of `.foundry/dictionaries/` of the caller's team space, in file-name order, every time it is asked: the next generation reads a dictionary changed in the repository. `links.yaml` is left out: it holds the links the team declares between its operations ([Workflows from Gherkin scenarios](../scenario-workflows/README.md#read-the-links-the-team-declares)), not values.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveGenerationSettings` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `GenerationSettings` | `Seed: Seed`, `Examples: ExamplesMode`, `Language: one of fr \| en`, `Dictionaries: list of DictionaryValues (Name: text, Field: text, Values: list of text)` |

Refusals (none changes state or raises an event): those of [Give a generation its settings](../value-resolution/README.md#give-a-generation-its-settings), plus `DictionaryNotReadable` (`Name: text`) for a dictionary without targeted field, without value, or of another shape than one CSV column or one YAML key holding a list.

Observed: `GenerationSettings.Dictionaries` (`pastry-names.csv`, field `name`, Millefeuille, Eclair, Paris-Brest; the values of the file as it is now); the `DictionaryNotReadable` error result and its `Name`.

## Generate with the team's dictionaries

Context: Test design. Same trigger and fields as [Generate nominal examples](../nominal-examples/README.md#generate-nominal-examples). `GenerateExamples` (and `GenerateExamplesFromScenarios`, [Gherkin scenarios](../gherkin-scenarios/README.md)) asks Team context for the generation settings, which hold the team's dictionaries, adds them to the `ValueResolution` at rank 3 (`TeamDictionaries`) and designs the examples. It submits one proposal note `UnusedDictionary` per dictionary whose targeted field the contract does not have.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | `Items[].Values: list of (Path: text, Value: text, Origin: text)`, `Notes: list of (Reason: one of UnusedDictionary, Parameters: list of text)`; the rest as in [Read a proposal for review](../proposal-review/README.md#read-a-proposal-for-review) |

Proposal and decision carries the notes as `ProposalNoteDraft` in `SubmitProposal` and `ProposalNote` in `ProposalReview.Notes`; a note takes no decision and does not block approval.

Refusals: those of [Generate nominal examples](../nominal-examples/README.md#generate-nominal-examples), plus `DictionaryNotReadable` from Team context; no proposal is submitted.

Observed in `ProposalReview.Items[].Values`:

- a field the contract gives no value: a value of the dictionary and `Origin` = `dictionary pastry-names.csv`;
- a field the contract gives a value, even when a dictionary targets it: `Origin` = `contract` (4.4 over 9.90: rank 1 wins, see [value resolution](../value-resolution/README.md));
- the new values after the dictionary changed.

Observed in `ProposalReview.Notes`: `UnusedDictionary` with `vat-numbers.yaml` and `vatNumber`.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| List the dictionaries of a team space | #32 AC-01 (§11 Isolation) |
| Give a generation the team's dictionaries | #55 AC-01, AC-02 (E1.1) |
| Generate with the team's dictionaries | #55 AC-01, AC-02, AC-03 (E1.1, E1.8); contract value over dictionary: #16 AC-01 |
