# Value resolution

Every value of an example is resolved in the order of PRD §9 and traced to its origin; the same seed gives the same values.

Contexts: [Team context](../teamcontext.md), [Test design](../design.md), [Proposal and decision](../proposal.md). Tactical design: [design.md](../../../architecture/design.md) § Domain services (`ValueResolution`), [teamcontext.md](../../../architecture/teamcontext.md) § Published contract. PRD: E1.7, E1.8, E1.16, §9, §11 Reproductibilité.

```mermaid
timeline
  title Value resolution
  section Command
    RetrieveGenerationSettings : Query from Test design, raises no event
    GenerateExamples : resolves each value through the chain of §9 and submits the examples
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    GenerationSettings : seed, examples mode, language of a generation
    ProposalReview : each item's values with their origin, and its notes
```

## Give a generation its settings

Context: Team context. Trigger: Test design, through the open host service `application.teamcontext.api`, before it designs examples.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveGenerationSettings` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `GenerationSettings` | `Seed: Seed`, `Examples: ExamplesMode`, `Language: one of fr \| en`; `Dictionaries` added by [team dictionaries](../team-dictionaries/README.md#give-a-generation-the-teams-dictionaries) |

`Examples` is the key `examples` of `.foundry/config.yaml`, `complete` when absent.

Refusals (neither changes state or raises an event):

- `SeedMissing`, as in [Give a generation its seed](../team-space/README.md#give-a-generation-its-seed).
- `ExamplesModeNotSupported` (`Value: text`): `examples` is neither `required-only` nor `complete`.

Observed: `GenerationSettings.Seed` (the values drawn from seed 4211), `GenerationSettings.Examples`.

## Generate examples whose values are traced

Context: Test design. Same trigger and fields as every `GenerateExamples` ([nominal](../nominal-examples/README.md), [declared errors](../declared-errors/README.md), [boundary values and partitions](../boundary-values-and-partitions/README.md), [LLM simulation](../llm-simulation/README.md)). `GenerateExamples` asks Team context for the generation settings, builds the `ValueResolution` of the team space (rank 1 contract, rank 5 `generators.format` v1 from the `Seed`, the `ExamplesMode`, the `ValueLanguage`) and designs the examples with it. Each example carries its `ValueTraces`, submitted with its `ReviewItemDraft`. Error, boundary and partition examples carry their values the same way; the field a technique sets is not traced.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | `Items[].Values: list of (Path: text, Value: text, Origin: text)`, `Items[].Notes: list of (Path: text, Reason: one of NoRequiredField)`; the rest as in [Read a proposal for review](../proposal-review/README.md#read-a-proposal-for-review) |

Refusals: those of [Generate nominal examples](../nominal-examples/README.md#generate-nominal-examples), plus `ExamplesModeNotSupported` from Team context; no proposal is submitted.

Observed in `ProposalReview.Items[].Values`:

- a field the contract declares: its value and `Origin` = `contract`;
- a generated field: `Origin` = `generators.format v1`, an `example.com` email, an IBAN with a valid key;
- only the required fields in required-only mode, every field in complete mode;
- the same generated values for the same seed.

Observed in `ProposalReview.Items[].Notes`: `NoRequiredField` for an object that requires nothing.

Later ranks plug into the same chain: rank 2 [Gherkin scenarios](../gherkin-scenarios/README.md), rank 3 [team dictionaries](../team-dictionaries/README.md).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Give a generation its settings | #16 AC-03, AC-04 (E1.7, E1.16) |
| Generate examples whose values are traced | #16 AC-01 (contract value), AC-02 (generators), AC-03 (mode, example 3 for `NoRequiredField`), AC-04 (same seed) (E1.8, E1.16, §11 Reproductibilité) |
