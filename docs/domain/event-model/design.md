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

Refusal: a contract that is not OpenAPI 3.x (AsyncAPI, Swagger 2.0, anything else) returns the error result `ContractNotSupported`, whose message names the supported contracts: REST, OpenAPI 3.x (E1.11). It changes no state and raises no event.

Observed: `ContractOverview.Operations`; the `ContractNotSupported` error result and its message.

### Slice D2 — Generate nominal examples (AC-01)

Trigger: a person asks for the examples of the loaded contract. The caller creates the proposal identifier.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | defined in [proposal.md](proposal.md), slice P4 |

`GenerateExamples` designs one nominal example per operation, writes them into one APIExamples `v1alpha1` file and submits that file as a `SubmittedFile` and one `ReviewItemDraft` per example through `SubmitProposal` (Proposal and decision, slice P1), passing the `ProposalId` identifier it received. `ProposalSubmitted` is raised by the `Proposal` aggregate. A contract that is not OpenAPI 3.x returns `ContractNotSupported`, as in D1.

Observed: `ProposalReview.Items` (one per operation, `Technique` = `nominal`), `ProposalReview.Files` (one APIExamples file whose example responses conform to their operation's response schema).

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

### Slice D3 — Load the algorithm catalogue at start-up (AC-04)

Trigger: the application start (the composition root of `foundry-app`). A pure read of the declared algorithms: nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `LoadAlgorithmCatalog` | none |
| Outcome | Read Model | `AlgorithmCatalog` | `Algorithms: list of AlgorithmRef` |

Refusal: two declared algorithms with the same `AlgorithmRef` return the error result `DuplicateAlgorithm` with `Algorithm: AlgorithmRef`, `FirstSource: text`, `SecondSource: text`; Foundry does not start and its message names both sources (§8).

Observed: the `DuplicateAlgorithm` error result, its `Algorithm`, `FirstSource` and `SecondSource`; Foundry not started.

### Slice D4 — Generate boundary values (AC-01, AC-03)

Trigger: a person asks for the examples of the loaded contract with the technique « valeurs limites ».

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Techniques: list of Technique?` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | defined in [proposal.md](proposal.md), slice P4 |

`Techniques` absent or empty means `nominal` alone (story #23, slice D2). With `boundary-values`, each bounded field of a request gives its bounds and the values just outside them, each an example labelled `boundary.values v1`: a valid value on the nominal response, an invalid value on the declared validation error response. A field without bound gives no example and a `CoverageGap` `no-constraint`. An unknown technique code returns `TechniqueNotSupported`; a contract that is not OpenAPI 3.x returns `ContractNotSupported`, as in D1.

Observed: `ProposalReview.Items` (`Technique` = `boundary-values`, `Algorithm` = `boundary.values v1`), the APIExamples file (each example's field value and response status), `ProposalReview.Uncovered`.

### Slice D5 — Generate equivalence partitions (AC-02)

Trigger and steps as D4, with the technique « partitions d'équivalence » (`equivalence-partitions`).

Each constrained field (an enumeration, a supported format, a pattern) gives one valid representative and one invalid value, each an example labelled `equivalence.partitions v1`; the invalid value takes the declared validation error response.

Observed: `ProposalReview.Items` (`Algorithm` = `equivalence.partitions v1`), the APIExamples file (field value and response status of each example).
