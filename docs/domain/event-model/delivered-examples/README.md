# Delivered examples journal

Each example a pull request delivers is written, when Foundry opens that pull request, to a journal of the team space: its API and version, its operation and name, its technique, the kinds of origin of its values, the person who accepted it (or « not reviewed »), the day and the address of the pull request, and its state « PR open ». An example counts as delivered only once its pull request is merged; a pull request closed without a merge leaves its examples in the journal, never delivered. The journal only adds lines, holds no value of an example, and outlives the proposals it comes from: the team space still shows an example after the retention forgot its proposal (FR-104, NFR-02).

Contexts: [Proposal and decision](../proposal.md). Tactical design: [proposal.md](../../../architecture/proposal.md) § Delivered examples journal. PRD: FR-104, NFR-02, §11 Audit, §11 Isolation, §19 Vue d'ensemble.

```mermaid
timeline
  title Delivered examples journal
  section Command
    OpenPullRequest : writes one entry per example of the pull request
    FollowDeliveredPullRequests : every ten minutes, the state of each pull request still open
  section Event
    ExamplePullRequestOpened : an example, its provenance, its reviewer, its pull request
    PullRequestSettled : merged or closed without a merge, once per pull request
  section Read Model
    DeliveredExamplesViewModel : the entries of the team space, the most recent opening first
```

## Write the examples of an opened pull request

Trigger: Foundry opened the pull request of a proposal ([Pull request delivery](../pull-request-delivery/README.md)), and the forge pinned it (its number and the commit Foundry pushed).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Read Model | `OpenedPullRequest` | the address, the branch, the pin |
| Trigger | Command | `OpenPullRequest` | as in its feature; the journal is written after the decision journal |
| Reads | Gateway | `IDecisionJournalGateway` | the acceptances of the proposal's items (`ProposalItemDecided`, `Accepted`): the last person who accepted each item |
| State change | Aggregate | `Proposal.ExamplesOpened` | one entry per example of the pull request (its items not rejected, an example withdrawn included) |
| State change | Domain Event | `ExamplePullRequestOpened` | `DeliveredExample` (`ApiIdentity`, `ReviewItemKey`, technique, `ValueOrigins`, `Reviewer` or the team rule), `PullRequestOpening` (`PullRequestLocation`, opened at) |
| Writes | Gateway | `IDeliveredExamplesJournalGateway.Record` | the team space's journal |

Rules:

- **The operation is the review item's key** (`POST /refunds`), the one every screen of the review already shows.
- **The reviewer is the person who accepted the item**, the last one when several did, never the person who opened the pull request. An example the team rule accepted, or one no person accepted, is written « not reviewed ».
- **The provenance is the kinds of origin of the item's values** (`traffic`, `dictionary`, `ai`…), never an origin's text nor a value (NFR-02). An item without a traced value has an empty provenance, shown « — ».
- **Only a pinned pull request is written**: the follow-up asks the forge by its number. GitHub and Azure DevOps always pin; a pull request without a pin is logged, not written.
- **The opening stands** when the journal cannot be written: the failure is logged, as for the decision journal.

## Follow the state of the pull requests

Trigger: the hosted `DeliveredPullRequestsFollowUp`, at a fixed interval of the instance (`foundry.proposals.follow-up-interval`, ten minutes by default; zero or less switches it off).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Read Model | `ExampleDeliveries.OpenPullRequests` | each pull request of each team space's journal still « PR open », once |
| Trigger | Command | `FollowDeliveredPullRequests` | none |
| Reads | Gateway | `IPullRequestMergesGateway.StatusOf` | the pull request of the pinned number on its forge (GitHub, Azure DevOps) |
| State change | Domain Event | `PullRequestSettled` | `PullRequestAddress`, `PullRequestSettlement` (`PullRequestState` `Merged` or `Closed`, settled at) |
| Writes | Gateway | `IDeliveredExamplesJournalGateway.Settle` | appended once per address, read and written under the journal's lock |

Rules:

- **Delivered only when merged.** `PullRequestState.Delivers()` is true for `Merged` alone: a pull request closed without a merge stays in the journal, never delivered.
- **Ready, waiting, blocked or retargeted** leaves the pull request open; the next round asks again. No pull request is given up after a delay.
- **A forge that fails** is logged with the team space and the pull request; the other pull requests are still followed and the next round asks again.
- **Once settled, never asked again**, whatever the replica: every replica runs the follow-up, and the journal keeps one settlement per address.

## Read the journal

`ListDeliveredExamples` (Query) reads the caller's team space through `IDeliveredExamplesJournalGateway.Journal` and answers `DeliveredExamplesViewModel`: each entry with its API, version, operation, example, technique, origins, reviewer or none, opening instant, pull request (address and number), state and whether it is delivered; the most recent opening first, the entries of one pull request in the order of its proposal. `GET /api/delivered-examples` serves it. The Overview, the team space's page, closes its main column with the zone « Delivered examples »: « API · version · operation · example · technique · provenance: … · reviewed by X (or not reviewed) · day of opening (UTC) · PR n · state », and the badge « delivered » once merged.

## Rules of the journal

- **Additions only.** A new pull request of the same example adds an entry and leaves the earlier one, merged or closed, as it was.
- **Outside the retention.** The journal lives in the team space's journals directory (`foundry.decisions.directory`), beside the decision journal; the purge of expired proposals never reads it.
- **No value** of an example, of traffic or of a request, only names and kinds of origin (NFR-02).
- **Isolation.** Each team space reads and writes only its own journal (§11 Isolation).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Write the examples of an opened pull request | #536 AC-01 (« PR open », not delivered), AC-03 (not reviewed), AC-05 (provenance without a value) |
| Follow the state of the pull requests | #536 AC-01 (merged then delivered, closed never delivered), AC-04 (a new pull request adds an entry) |
| Read the journal | #536 AC-01, AC-02 (outlives the proposal), AC-03 |
