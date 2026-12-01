# Event model — Proposal and decision

Context: Proposal and decision (`proposal`, Supporting). Tactical design: [docs/architecture/proposal.md](../../architecture/proposal.md).
Every output of Foundry goes through a `Proposal`; nothing leaves before a person approves it (E1.5).

## Story #23 — accept, approve, read a proposal

```mermaid
timeline
  title Proposal and decision — story #23
  section Command
    SubmitProposal : from Test design
    AcceptItem : a person accepts one example
    ApproveProposal : a person approves the whole proposal
    RetrieveProposal : Query, raises no event
    FindApprovedSnapshot : Query from Delivery, raises no event
  section Event
    ProposalSubmitted
    ProposalItemAccepted
    ProposalApproved
  section Read Model
    ProposalReview : files, items, decisions, pending count, approval
    ApprovedSnapshotView : what Delivery may deliver
```

### Slice P1 — Submit a proposal (E1.5, E1.10)

Trigger: another context, Test design, through the open host service `application.proposal.api`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `SubmitProposal` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Subject: ProposalSubject`, `Files: list of ProposedFile`, `Items: list of ReviewItemDraft` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | see P4 |

Observed: `ProposalSubmitted`; `ProposalReview.Items` all with `Decision` = `Pending`.

### Slice P2 — Accept an item (E1.5, E1.13)

Trigger: a person reviewing the proposal.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AcceptItem` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Item: ReviewItemKey` |
| State change | Domain Event | `ProposalItemAccepted` | `ProposalId: ProposalId`, `Item: ReviewItemKey` |
| Outcome | Read Model | `ProposalReview` | see P4 |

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
| Outcome | Read Model | `ProposalReview` | `ProposalId: ProposalId`, `Subject: ProposalSubject`, `Files: list of ProposedFile`, `Items: list of (Item: ReviewItemKey, Technique: text, Decision: one of Pending \| Accepted)`, `PendingCount: count`, `Approved: yes/no` |

Observed: `ProposalReview.Items`, `ProposalReview.Files`, `ProposalReview.PendingCount`, `ProposalReview.Approved` (no download is offered while it is `no`).

### Slice P5 — Find the approved snapshot (AC-02)

Trigger: another context, Delivery, through the open host service `application.proposal.api`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `FindApprovedSnapshot` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ApprovedSnapshotView` | `ProposalId: ProposalId`, `Subject: ProposalSubject`, `Files: list of ProposedFile` |

A proposal that is not approved, or that belongs to another team space, has no approved snapshot: the result is empty. `ApprovedSnapshotView` shows the `ApprovedSnapshot` value object the aggregate froze at approval.

Observed: `ApprovedSnapshotView.Files` (through Delivery's `ExamplesArchive`).
