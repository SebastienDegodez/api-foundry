# Coverage by operation and technique

Before delivering, a person sees what the proposal covers: for each technique, how many operations of the contract it covers; for each operation, its techniques, flagged when no error example covers it; and how many Gherkin scenarios are traced to examples. It is the coverage of the artefacts Foundry produces, never the test coverage of an implementation (E5.2, principle 7 of the PRD). The figures per operation are those of the CLI report ([pipeline generation](../pipeline-generation/README.md)): the web page calls the same queries.

Contexts: [Proposal and decision](../proposal.md) (the reports), [Test design](../design.md) (the uncovered scenarios submitted as notes). Entry point: `foundry-app`, `GET /api/proposals/{id}/coverage`, and the Overview screen of `<microcks-foundry>` (PRD §19, zone 7). Tactical design: [proposal.md](../../../architecture/proposal.md) § Use cases. PRD: E5.2, E1.3, E1.6, E5.4.

```mermaid
timeline
  title Coverage by operation and technique
  section Query
    RetrieveSourceContract : Query, raises no event
    InspectContract : Query from Test design, raises no event
    ReportOperationCoverage : Query, raises no event
    ReportScenarioTraces : Query, raises no event
  section Read Model
    SourceContract : the contract the proposal is designed from, when its producer gave it
    OperationCoverageReport : per operation, its techniques; per technique, the operations it covers
    ScenarioTraceReport : scenarios traced to an example, on all the scenarios read
```

## Report the coverage of a proposal

Context: Proposal and decision, then Test design for the operations. Trigger: a person opens the coverage of a proposal; the entry point chains the queries, as the CLI does. Nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveSourceContract` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `SourceContract` (optional) | `Path: DocumentPath`, `Content: DocumentText` |
| Then | Query | `InspectContract` (Test design) | `Contract: ContractDocument` (the source contract) |
| Then | Query | `ReportOperationCoverage` | `ProposalId`, `TeamSpaceId`, `Operations: list of OperationKey` (the contract's, from `ContractOverview`; none when the producer gave no contract) |
| Outcome | Read Model | `OperationCoverageReport` | as in [pipeline generation](../pipeline-generation/README.md), plus `CoveredBy(TechniqueCode): count` |
| Then | Query | `ReportScenarioTraces` | `ProposalId`, `TeamSpaceId` |
| Outcome | Read Model | `ScenarioTraceReport` | `Traced: count`, `Scenarios: count` |

Rules:

- An operation is covered by a technique when an item of that technique would leave for it (any item but a rejected one, E1.13). `CoveredBy` counts those operations among the contract's.
- An operation with no item of `declared-error` or `constraint-negative` that would leave is flagged « no error case », whether or not its contract declares an error response (E1.2: nothing is invented, the absence is shown).
- A scenario is traced when an item it produced would leave. The scenarios read are the distinct references of the proposal's scenario items and the scenarios nothing linked, which the producer reports as notes `UncoveredScenario` (below). A proposal from techniques has no scenario: `0` on `0`.

Refusals (none raises an event): `ProposalNotFound` (P-I4) on `RetrieveSourceContract`, `ReportOperationCoverage` and `ReportScenarioTraces`; `NotATeamSpaceMember` at the entry point (PRD H12).

The coverage also answers the transitions of the source contract's lifecycles, covered on possible, reported by Test design ([resource lifecycle](../resource-lifecycle/README.md#report-the-transition-coverage)); zone 7 shows them in place of « Coming next ».

Observed: `GET /api/proposals/{id}/coverage` answers `operationCount`, `withNominal`, `withError`, `techniques[]` (`technique`, `covered`), `operations[]` (`operation`, `techniques[]`, `errorCase`) and `scenarios` (`traced`, `total`); zone 7 of the Overview shows one row per technique « covered / total ops » and « Gherkin scenarios traced traced / total », the per-operation table flags « No error case ».

## Report the scenarios nothing links

Context: Test design. Trigger: `GenerateExamplesFromScenarios` ([Gherkin scenarios](../gherkin-scenarios/README.md#generate-examples-from-the-gherkin)). Addition to `SubmitProposal`: one `ProposalNoteDraft` `UncoveredScenario` per scenario of `ScenarioCoverage.UncoveredScenarios`, its parameter the scenario reference (`features/order-flow.feature#suivre-une-livraison`). No new command or event.

Observed: `ProposalReview.Notes` holding `UncoveredScenario` with the reference; the Review screen shows it among the notes on the proposal.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Report the coverage of a proposal | #62 AC-01 (per technique), AC-02 (no error case) (E5.2) |
| Report the scenarios nothing links | #62 AC-03 (Gherkin scenarios traced) (E5.2, E1.3) |
