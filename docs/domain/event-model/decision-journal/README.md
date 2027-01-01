# Decision journal

Every human decision on an item of a proposal is traced with its author, its object, its reason and its time, in the journal of its team space; a member reads it, for the whole team space or for one proposal, each decision pointing at the delivery that followed it (E1.13, §11 Audit).

Context: [Proposal and decision](../proposal.md). Tactical design: [proposal.md](../../../architecture/proposal.md) § Decision journal. PRD: E1.13, §11 Audit, §11 Isolation.

```mermaid
timeline
  title Decision journal
  section Command
    AcceptItem : a person accepts one example, journaled
    RejectItem : a person rejects one example with a reason, journaled
    CorrectItem : a person corrects one value of an example, journaled
    ListDecisions : Query, raises no event
  section Event
    ProposalItemDecided : appended to the team space's journal
  section Read Model
    DecisionHistory : the decisions, most recent first, each with its delivery
```

## Rules

- **Who decides.** The author of a decision is the person who took it, as the entry point knows them (the OIDC user); the core never decides alone (E1.13), except by the team's explicit rule, whose acceptances are journaled with the author `team rule` ([automatic acceptance](../automatic-acceptance/README.md), E4.3).
- **Deliveries.** The opening of a pull request by a person is journaled as well, one `PullRequestOpened` entry per item it delivers, its address as reason ([Pull request delivery](../pull-request-delivery/README.md)); the screens read it apart from the decisions of an item. The examples a pull request delivers, with the person who accepted each, are also written to the [delivered examples journal](../delivered-examples/README.md), which reads that person from this journal and outlives the proposal.
- **Contract changes.** The pull request a person opens to correct or update one contract file belongs to no proposal, so it is not a decision: it has its own journal and its own event, `ContractChangeDelivered` ([Record a contract change](#record-a-contract-change)).
- **Openings to partner companies.** The opening or the closing of an API to a partner company is not a decision on a
  proposal: it keeps its own journal ([Openings of an API to partner companies](../partner-openings/README.md#read-the-openings-in-the-journal-of-the-team)),
  with the masks put on what those companies see ([Masks on an API for its partners](../partner-masks/README.md)),
  which the decision log of the overview reads beside this one, both merged by time.
- **When.** The time of a decision comes from the `IDecisionClock` gateway, read by the handler: the domain reads no clock.
- **What is journaled.** One entry per decision taken through `AcceptItem`, `RejectItem` or `CorrectItem`, appended before the proposal is committed: a decision the journal could not keep is not committed either. A refused decision (`ProposalNotFound`, `ReviewItemNotFound`, `ProposalAlreadyApproved`, `CorrectedValueNotTraced`, `CorrectedPathNotWritable`) changes nothing and appends nothing.
- **One journal whatever the entry point.** A decision taken from the Review screen or from `foundry review` of the CLI is the same entry: same item, decision, reason and reviewer (E5.4).
- **A shared journal.** Every replica of Foundry appends to the same journal of a team space, under a file lock; a line the journal cannot read is skipped, never fatal.
- **The journal outlives its proposal.** `ListDecisions` reads the journal, not the proposal: a proposal with no decision, or one Foundry no longer holds, has no entry; nothing is invented (§11 Audit). It never answers `ProposalNotFound`.
- **Isolation.** A team space reads only its own journal (§11 Isolation).

## Record a decision

Trigger: a person reviewing a proposal accepts, rejects or corrects one of its items. The commands and their refusals are those of [Proposal review](../proposal-review/README.md#accept-an-item); this slice is what they leave in the journal.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AcceptItem` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Item: ReviewItemKey`, `Reviewer: Reviewer` |
| Trigger | Command | `RejectItem` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Item: ReviewItemKey`, `Reviewer: Reviewer`, `Reason: DecisionReason` |
| Trigger | Command | `CorrectItem` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Item: ReviewItemKey`, `Reviewer: Reviewer`, `Correction: Correction` |
| State change | Domain Event | `ProposalItemDecided` | `ProposalId: ProposalId`, `Item: ReviewItemKey`, `Decision: VerdictKind, one of Accepted \| Rejected \| Corrected \| AutomaticallyAccepted \| AcceptanceCancelled` (and, journaled by their own slices, `AutomaticallyMerged \| AutomaticMergeStopped \| PullRequestOpened \| ProposalDiscarded`), `Reason: DecisionReason`, `Reviewer: Reviewer`, `DecidedAt: date and time` |
| Outcome | Read Model | `DecisionHistory` | see [Read the journal](#read-the-journal) |

Observed: `DecisionHistory.Entries[]` with its `Reviewer`, `Item`, `Decision`, `Reason` and `DecidedAt`.

## Record a contract change

Trigger: a person opens the pull request of a contract correction ([Contract correction](../contract-correction/README.md)) or of a contract update ([Divergence follow-up](../divergence-follow-up/README.md)), or accepts the [change an agent proposes](../contract-evolutions/README.md#accept-a-change), once the forge opened it.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `OpenContractCorrectionPullRequest`, `OpenContractUpdatePullRequest`, `AcceptContractEvolution` | as in their features |
| State change | Domain Event | `ContractChangeDelivered` | `Change: ContractChange, one of Correction \| Update \| Evolution`, `File: DocumentPath`, `Address: PullRequestAddress`, `Reviewer: Reviewer`, `DeliveredAt: date and time` |
| Outcome | Read Model | `ContractChangeHistory` | `Deliveries: list of ContractChangeDelivered`, most recent first by `DeliveredAt` (Query `ListContractChanges`) |

The entry is appended to the team space's contract changes journal (`IContractChangeJournalGateway`, `contract-changes.jsonl`, or the `contract_changes` table when the instance keeps its state in SQLite), beside its decisions and never mixed with them: the decision log of the overview shows decisions only, and the deliveries of zone 8 read both journals. A refused opening (`ContractNotInRepository`, `ForgeRepositoryNotFound`, `ContractCorrectionOutdated`, `ContractCorrectionEmpty`, `DeliveryBlocked`) journals nothing; an entry the journal could not keep is logged and the opening stands. A team space reads only its own journal (§11 Isolation).

Observed: `ContractChangeHistory.Deliveries` (`Change`, `File`, `Address`, `Reviewer`, `DeliveredAt`).

## Read the journal

Trigger: a member of a team space opens its journal, for the whole team space or filtered on one proposal.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalItemDecided` | see [Record a decision](#record-a-decision) |
| Trigger | Query | `ListDecisions` | `TeamSpaceId: TeamSpaceId`, `ProposalId: ProposalId?` |
| Outcome | Read Model | `DecisionHistory` | `Entries: list of DecisionEntry (ProposalId: ProposalId, Item: ReviewItemKey, Decision: VerdictKind (see Record a decision), Reason: DecisionReason, Reviewer: Reviewer, DecidedAt: date and time, Delivery: ArchiveName?)` |

`Entries` are the decisions of the team space, of the given proposal only when one is given, most recent first. `Delivery` is the examples archive of the proposal once it is approved ([Download the examples archive](../proposal-review/README.md#download-the-examples-archive)); absent before approval, or when Foundry no longer holds the proposal.

Observed: `DecisionHistory.Entries` (count, `Reviewer`, `Decision`, `Reason`, `DecidedAt`, `Delivery`); no entry for a proposal without decision.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Record a decision | #59 AC-01 (E1.13, §11 Audit); corrections and the same entry from the Review screen and the CLI by #61 AC-02, AC-03 (E5.1, E5.4) |
| Read the journal | #59 AC-01, AC-02, AC-03 (E1.13, §11 Audit) |
| Record a contract change | #199 AC-03 (E1.13, §19 Vue d'ensemble zone 8) |
