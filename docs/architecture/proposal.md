# Tactical design — Proposal and decision

Context: Proposal and decision (`proposal`, Supporting). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/proposal.md](../domain/event-model/proposal.md).

## Aggregate `Proposal`

A proposal changes state across successive commands (submit, accept each item, approve) and must refuse an approval while any item awaits a decision: that invariant spans successive changes of one identity, so `Proposal` is an aggregate (E1.5; CONTRIBUTING.md § Where code belongs).

- **Root:** `Proposal`, identified by `ProposalId`, carrying `TeamSpaceId` (shared kernel) and its `ProposalSubject`.
- **Inside:** the `ProposedFile` values to deliver, the `ReviewItem` entities under decision, and the `ApprovedSnapshot` once approved.
- **Created by** a static factory from a submission; the caller supplies the `ProposalId` (determinism: no identifier is drawn inside the domain).
- **Consistency boundary:** one proposal; a command changes one proposal in one transaction.

### Invariants

| # | Invariant | Refusal | PRD |
| --- | --- | --- | --- |
| P-I1 | Approval requires a decision on every review item. | `ApprovalRefused` with the count of pending items (« 1 exemple en attente ») | E1.5 |
| P-I2 | Approval freezes an `ApprovedSnapshot` of the proposed files; delivery reads only that snapshot, so nothing can be downloaded before approval. | none: a proposal without snapshot has nothing to deliver | E1.5 |
| P-I3 | Review item keys are unique within a proposal, and a decision names an item of the proposal. | the command is refused as unknown item | E1.5 |
| P-I4 | A proposal is read and changed only within its own team space. | the proposal is not found | §11 Isolation |

### Entity and value objects

| Name | Kind | Holds |
| --- | --- | --- |
| `ReviewItem` | Entity (inside the aggregate) | `ReviewItemKey`, `Provenance`, `Decision` |
| `ProposalId` | Value Object | the proposal's typed identifier |
| `ProposalSubject` | Value Object | API name, API version, file-name stem (`ApiSlug` text from Test design) |
| `ProposedFile` | Value Object | repository path, content as text |
| `ReviewItemKey` | Value Object | `OperationKey`, item name |
| `Provenance` | Value Object | the technique that produced the item, as text (`nominal`); a later story adds the algorithm reference and the value origins (E1.12) |
| `Decision` | Value Object | one of `Pending`, `Accepted`; `Rejected` and `Corrected` come with their stories |
| `ApprovedSnapshot` | Value Object | the subject and the proposed files frozen at approval |

### Domain events

Raised by the root after the state change; immutable records carrying identities only (CONTRIBUTING.md § Where code belongs).

| Event | Payload | Raised when |
| --- | --- | --- |
| `ProposalSubmitted` | `ProposalId`, `TeamSpaceId` | a proposal is created from a submission |
| `ProposalItemAccepted` | `ProposalId`, `ReviewItemKey` | a person accepts an item |
| `ProposalApproved` | `ProposalId`, `TeamSpaceId` | a person approves and the snapshot is frozen |

Events are not dispatched to another context in this story: Delivery reads the snapshot on demand ([context-map.md](context-map.md) § Relationships).

## Use cases

| Use case | Kind | Package | PRD |
| --- | --- | --- | --- |
| `SubmitProposal` | Command | `application.proposal.api` (open host service) | E1.5, E1.10 |
| `AcceptItem` | Command | `application.proposal.command` | E1.5, E1.13 |
| `ApproveProposal` | Command | `application.proposal.command` | E1.5 |
| `RetrieveProposal` | Query, Read Model `ProposalReview` | `application.proposal.query` | E1.5, E1.10 |
| `FindApprovedSnapshot` | Query, Read Model `ApprovedSnapshotView` | `application.proposal.api` (open host service) | E1.5 |

### Published contract `application.proposal.api`

| Operation | Consumer today | Inputs | Outputs |
| --- | --- | --- | --- |
| `SubmitProposal` | Test design (`GenerateExamples`) | `ProposalId`, `TeamSpaceId`, `ProposalSubject`, proposed files, review item drafts (`ReviewItemKey`, `Provenance`) | none; `ProposalSubmitted` is raised |
| `FindApprovedSnapshot` | Delivery (`DownloadExamplesArchive`) | `ProposalId`, `TeamSpaceId` | `ApprovedSnapshotView` (subject, proposed files), or empty when not approved |

Later stories that submit or read proposals (pre-delivery checks #21, decision journal #59, team spaces #32, PR delivery) call the same contract. **Evolution rule:** additions only; a reader ignores what it does not know; no field changes meaning or is removed.

## Repository

| Interface | Layer and package | For | Implementation in this story |
| --- | --- | --- | --- |
| `ProposalRepository` | Domain, `domain.proposal` (it returns the aggregate whose invariants it guards, clean-architecture-java) | load a `Proposal` by `ProposalId` within a `TeamSpaceId`; save it | in-memory store in `infrastructure.persistence.proposal`: no acceptance criterion asks a proposal to survive a restart |

One handler changes one proposal and persists it through the `UnitOfWork` port in one transaction (CONTRIBUTING.md § Where code belongs, row « Command and handler »); in this story its implementation saves through the in-memory `ProposalRepository`.

## Components

```mermaid
flowchart LR
  SubmitProposal[SubmitProposal: Command] --> Proposal[Proposal: Aggregate Root]
  AcceptItem[AcceptItem: Command] --> Proposal
  ApproveProposal[ApproveProposal: Command] --> Proposal
  RetrieveProposal[RetrieveProposal: Query] --> ProposalRepository[ProposalRepository: Repository]
  FindApprovedSnapshot[FindApprovedSnapshot: Query] --> ProposalRepository
  SubmitProposal --> ProposalRepository
  AcceptItem --> ProposalRepository
  ApproveProposal --> ProposalRepository
  ProposalRepository --> Proposal
  Proposal --> ReviewItem[ReviewItem: Entity]
  Proposal --> ProposedFile[ProposedFile: Value Object]
  Proposal --> ProposalSubject[ProposalSubject: Value Object]
  Proposal --> ApprovedSnapshot[ApprovedSnapshot: Value Object]
  ReviewItem --> ReviewItemKey[ReviewItemKey: Value Object]
  ReviewItem --> Provenance[Provenance: Value Object]
  ReviewItem --> Decision[Decision: Value Object]
  Proposal --> ProposalSubmitted[ProposalSubmitted: Domain Event]
  Proposal --> ProposalItemAccepted[ProposalItemAccepted: Domain Event]
  Proposal --> ProposalApproved[ProposalApproved: Domain Event]
  RetrieveProposal --> ProposalReview[ProposalReview: Read Model]
  FindApprovedSnapshot --> ApprovedSnapshotView[ApprovedSnapshotView: Read Model]
```
