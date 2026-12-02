# Event model — Proposal and decision

Context: Proposal and decision (`proposal`, Supporting). Tactical design: [docs/architecture/proposal.md](../../architecture/proposal.md).
Every output of Foundry goes through a `Proposal`; nothing leaves before a person approves it (E1.5).

## Story #23 — accept, approve, read, download a proposal

```mermaid
timeline
  title Proposal and decision — story #23
  section Command
    SubmitProposal : from Test design
    AcceptItem : a person accepts one example
    ApproveProposal : a person approves the whole proposal
    RetrieveProposal : Query, raises no event
    DownloadExamplesArchive : Query, raises no event
  section Event
    ProposalSubmitted
    ProposalItemAccepted
    ProposalApproved
  section Read Model
    ProposalReview : files, items, decisions, pending count, approval
    ExamplesArchive : the ZIP of the approved files
```

Absent proposal: `AcceptItem`, `ApproveProposal`, `RetrieveProposal` and `DownloadExamplesArchive` return the error result `ProposalNotFound` when no proposal has that `ProposalId` in that `TeamSpaceId`; a proposal of another team space is not found either. It changes no state and raises no event.

### Slice P1 — Submit a proposal (E1.5, E1.10)

Trigger: another context, Test design, through the open host service `application.proposal.api`. Its fields are the Published Language: plain fields, shared-kernel types and the published records `SubmittedFile`, `ReviewItemDraft` and `SubmittedNotice` (story #10).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `SubmitProposal` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `ApiName: text`, `ApiVersion: text`, `FileStem: text`, `Files: list of SubmittedFile (Path: text, Content: text)`, `Items: list of ReviewItemDraft (Operation: OperationKey, ItemName: text, Technique: text, Algorithm: AlgorithmRef?, Values: list of ValueDraft (Path: text, Value: text, Origin: text), Notes: list of NoteDraft (Path: text, Reason: text))` (story #16), `Uncovered: list of CoverageGapDraft (Operation: OperationKey, Field: text, Technique: text, Algorithm: AlgorithmRef?, Reason: text)?` (story #12), `Notices: list of SubmittedNotice (Operation: OperationKey, Reason: text)?` (story #10), `Notes: list of ProposalNoteDraft (Reason: text, Parameters: list of text)?` (story #55) |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | see P4 |

Refusal: drafts that repeat an item key return the error result `DuplicateReviewItem`; no proposal is created and no event is raised.

Observed: `ProposalSubmitted`; `ProposalReview.Items` all with `Decision` = `Pending`.

### Slice P2 — Accept an item (E1.5, E1.13)

Trigger: a person reviewing the proposal.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AcceptItem` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Item: ReviewItemKey` |
| State change | Domain Event | `ProposalItemAccepted` | `ProposalId: ProposalId`, `Item: ReviewItemKey` |
| Outcome | Read Model | `ProposalReview` | see P4 |

Refusal: an item the proposal does not hold returns the error result `ReviewItemNotFound`; an absent proposal returns `ProposalNotFound`.

Observed: `ProposalReview.Items[].Decision` = `Accepted`, `ProposalReview.PendingCount`.

### Slice P3 — Approve a proposal (AC-02, AC-03; E1.5)

Trigger: a person reviewing the proposal.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ApproveProposal` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| State change | Domain Event | `ProposalApproved` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | see P4 |

Refusal: while an item awaits a decision, approval returns the error result `ApprovalRefused` with `PendingCount: count`; its message reads « 1 exemple en attente » for one pending item. It changes no state and raises no event.

Observed: `ProposalApproved`; `ProposalReview.Approved`; the `ApprovalRefused` error result, its `PendingCount` and its message.

### Slice P4 — Read a proposal for review (AC-01, AC-02, AC-03)

Trigger: a person opening the proposal.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveProposal` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | `ProposalId: ProposalId`, `Subject: ProposalSubject`, `Files: list of ProposedFile`, `Items: list of (Item: ReviewItemKey, Technique: text, Algorithm: AlgorithmRef?, Decision: one of Pending \| Accepted, Values: list of ValueProvenance, Notes: list of ItemNote, Scenario: ScenarioProvenance?)`, `Uncovered: list of CoverageGap (Operation: OperationKey, Field: text, Technique: text, Algorithm: AlgorithmRef?, Reason: text)`, `PendingCount: count`, `Approved: yes/no`, `Notices: list of (Operation: OperationKey, Reason: text)` (story #10), `Notes: list of ProposalNote (Reason: text, Parameters: list of text)` (story #55) |

Refusal: an absent proposal returns `ProposalNotFound`.

Observed: `ProposalReview.Items`, `ProposalReview.Files`, `ProposalReview.PendingCount`, `ProposalReview.Approved` (no download is offered while it is `no`); since story #12, `ProposalReview.Items[].Algorithm` and `ProposalReview.Uncovered`; since story #18, `ProposalReview.Items[].Scenario` (reference and link origin) for an item a Gherkin scenario produced.

### Slice P5 — Download the examples archive (AC-02; E1.5)

Trigger: a person downloading the archive of an approved proposal. A pure read of the `ApprovedSnapshot` the aggregate froze at approval: nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalApproved` | see P3 |
| Trigger | Query | `DownloadExamplesArchive` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ExamplesArchive` | `ArchiveName: ArchiveName`, `Entries: list of text`, `Content: binary content` |

Refusal: an absent proposal returns `ProposalNotFound`; a found proposal with no approved snapshot returns the error result `ArchiveUnavailable`. Neither changes state nor raises an event.

Observed: `ExamplesArchive.ArchiveName`, `ExamplesArchive.Entries` (one APIExamples file valid against `v1alpha1`), the `ArchiveUnavailable` error result before approval.

## Story #12 — the algorithm of each item and the coverage report

Story #12 adds fields to slices P1 and P4 only (additions, evolution rule of [proposal.md](../../architecture/proposal.md) § Published contract): each `ReviewItemDraft` may cite its `AlgorithmRef`, and a submission may carry `CoverageGapDraft`s. No new command, event or refusal.

Observed: `ProposalReview.Items[].Technique` and `.Algorithm` (`boundary.values v1`, `equivalence.partitions v1`), `ProposalReview.Uncovered` (`quantity` not covered by `boundary.values v1`).

## Story #30 — the pull request description in the team's language

```mermaid
timeline
  title Proposal and decision — story #30
  section Command
    PreparePullRequestDescription : Query, raises no event
  section Event
    none : a description is read, not recorded
  section Read Model
    PullRequestDescription : team language, subject, file paths, item count
```

### Slice P6 — Prepare the pull request description (AC-02; E1.10, E1.21, §11 Langues)

Trigger: a person preparing the pull request of a proposal. The language is the team space's, answered by the gateway `PullRequestLanguages`; the person's own language is not an input.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalSubmitted` | see P1 |
| Trigger | Query | `PreparePullRequestDescription` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `PullRequestDescription` | `Language: Language`, `Subject: ProposalSubject`, `FilePaths: list of text`, `ItemCount: count` |

Refusal: an absent proposal returns `ProposalNotFound`. It changes no state and raises no event.

Observed: `PullRequestDescription.Language` (the team space's, whatever the person's), `PullRequestDescription.FilePaths` (the repository paths, never translated).
