# Proposal review

Every output of Foundry goes through a `Proposal`: a person reviews its items, accepts, corrects or rejects them, approves the whole and only then downloads the files (E1.5, E5.1). A value a person edits is checked against the schema of the contract at each keystroke, and a value out of contract is never written (E5.5). The Review screen of the web component and the command `foundry review` of the CLI take these decisions through the same commands (E5.4).

Context: [Proposal and decision](../proposal.md). Tactical design: [proposal.md](../../../architecture/proposal.md). PRD: E1.5, E1.10, E1.13, E5.1, E5.4, E5.5.

```mermaid
timeline
  title Proposal review
  section Command
    SubmitProposal : from Test design
    AcceptItem : a person accepts one example
    RejectItem : a person rejects one example with a reason
    CorrectItem : a person corrects one value of an example
    ValidateEditedValue : Query, raises no event
    ApproveProposal : a person approves the whole proposal
    DiscardProposal : a person takes back a proposal made by mistake
    RetrieveProposal : Query, raises no event
    DownloadExamplesArchive : Query, raises no event
  section Event
    ProposalSubmitted
    ProposalItemDecided : accepted, rejected or corrected, journaled
    ProposalApproved
  section Read Model
    ProposalReview : files, items, decisions, pending count, approval
    ConformanceFindings : what the contract says of an edited value
    ExamplesArchive : the ZIP of the approved files
```

## Rules

- **Absent proposal.** `AcceptItem`, `RejectItem`, `CorrectItem`, `ValidateEditedValue`, `ApproveProposal`, `RetrieveProposal` and `DownloadExamplesArchive` return the error result `ProposalNotFound` when no proposal has that `ProposalId` in that `TeamSpaceId`; a proposal of another team space is not found either. It changes no state and raises no event. `DiscardProposal` does too, but for a proposal the journal tells was already taken back.
- **Kept beyond the process.** A proposal survives a restart and every replica serves the same one (PRD §11 Scalability): each change a use case commits is saved before it answers, and a request on another replica reads it. A change made on a proposal that another request changed, approved or forgot since it was read is refused with `ProposalChangedMeanwhile`: the proposal keeps nothing of it, though the journal, written before the commit, may already hold the entry (and a cancelled automatic acceptance its withdrawal proposal); the person reloads the proposal and decides again. Retention is the team space's own (`traffic.retentionDays`, 1 to 30 days, 7 by default and for any other value, H3), counted from the proposal's first save, since a proposal holds values read from traffic; its decisions stay in the journal (§11 Audit).
- **An agent proposes, a person decides.** Every decision on a proposal, and every pull request, is refused with `ReviewNeedsAPerson` (403) to an agent or another program that calls with the token of a person, whatever the rights of that person (A6.8). The person decides from the web page, from a page whose client the instance names (`FOUNDRY_OIDC_PERSON_CLIENTS`), or with a personal token « Proposal » on [the routes open to it](../personal-tokens/README.md#what-a-token-gives). Foundry does not tell an agent from a script: a script takes such a personal token. The same refusal covers the contracts proposed from the traffic, the migration guides and the initialisation of an SDK repository. The [automatic acceptance](../automatic-acceptance/README.md) a team chose applies to what an agent submits as to any proposal: a person still opens the pull request.
- **Published contract grows by additions only.** Features add optional fields to `SubmitProposal` and `ProposalReview`; each field below links to the feature that added it.

## Submit a proposal

Trigger: another context, Test design, through the published drafts `Foundry.Application.Proposal.Published`. Its fields are the Published Language: plain fields, shared-kernel types and the published records `SubmittedFile`, `ReviewItemDraft` and `SubmittedNotice`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `SubmitProposal` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `ApiName: text`, `ApiVersion: text`, `FileStem: text`, `Files: list of SubmittedFile (Path: text, Content: text)`, `Items: list of ReviewItemDraft (Operation: OperationKey, ItemName: text, Technique: text, Algorithm: AlgorithmRef?, Values: list of ValueDraft (Path: text, Value: text, Origin: text), Notes: list of NoteDraft (Path: text, Reason: text))`, `Uncovered: list of CoverageGapDraft (Operation: OperationKey, Field: text, Technique: text, Algorithm: AlgorithmRef?, Reason: text)?`, `Notices: list of SubmittedNotice (Operation: OperationKey, Reason: text)?`, `Notes: list of ProposalNoteDraft (Reason: text, Parameters: list of text)?`, `Contract: SubmittedFile (Path: text, Content: text)?`, `Items[].Severity: one of breaking \| compatible?` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | see [Read a proposal for review](#read-a-proposal-for-review) |

Fields added by features: `Items[].Values` and `Items[].Notes` ([value resolution](../value-resolution/README.md)), `Items[].Algorithm` and `Uncovered` ([boundary values and partitions](../boundary-values-and-partitions/README.md)), `Notices` ([declared errors](../declared-errors/README.md)), `Notes` ([team dictionaries](../team-dictionaries/README.md)). The scenario of an item comes from [Gherkin scenarios](../gherkin-scenarios/README.md). `Contract` and `Items[].Severity` ([delivery preview and checks](../delivery-preview/README.md)): the contract the proposal is designed from, which the checks read and which is never delivered, and the severity of each change, `compatible` when absent.

Refusal: drafts that repeat an item key return the error result `DuplicateReviewItem`; no proposal is created and no event is raised.

Observed: `ProposalSubmitted`; `ProposalReview.Items` all with `Decision` = `Pending`.

## Accept an item

Trigger: a person reviewing the proposal (E1.13).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AcceptItem` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Item: ReviewItemKey`, `Reviewer: Reviewer` |
| State change | Domain Event | `ProposalItemDecided` | see [Decision journal](../decision-journal/README.md#record-a-decision), `Decision` = `Accepted` |
| Outcome | Read Model | `ProposalReview` | see [Read a proposal for review](#read-a-proposal-for-review) |

Refusals: an item the proposal does not hold returns the error result `ReviewItemNotFound`; an absent proposal returns `ProposalNotFound`; an approved proposal returns `ProposalAlreadyApproved` (P-I2). None changes state, raises an event or journals a decision.

Observed: `ProposalReview.Items[].Decision` = `Accepted`, `ProposalReview.PendingCount`.

## Reject an item

Trigger: a person reviewing the proposal rejects one item, with a reason (E1.13).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `RejectItem` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Item: ReviewItemKey`, `Reviewer: Reviewer`, `Reason: DecisionReason` |
| State change | Domain Event | `ProposalItemDecided` | see [Decision journal](../decision-journal/README.md#record-a-decision), `Decision` = `Rejected` |
| Outcome | Read Model | `ProposalReview` | see [Read a proposal for review](#read-a-proposal-for-review) |

A rejected item is decided: it no longer counts as pending (P-I1), and its example never leaves Foundry: approval takes it out of the approved snapshot, so the examples archive does not hold it (P-I2). Refusals: those of [Accept an item](#accept-an-item).

Observed: `ProposalReview.Items[].Decision` = `Rejected`, `ProposalReview.PendingCount`.

## Correct an item

Trigger: a person reviewing the proposal writes another value in place of one value of an example (E5.1): « Price at minimum » corrected from `0.01` to `0.10`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `CorrectItem` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Item: ReviewItemKey`, `Reviewer: Reviewer`, `Correction: Correction (Path: text, Value: JSON text)` |
| State change | Domain Event | `ProposalItemDecided` | see [Decision journal](../decision-journal/README.md#record-a-decision), `Decision` = `Corrected`, `Reason` = `<path>: <old value> → <new value>` |
| Outcome | Read Model | `ProposalReview` | see [Read a proposal for review](#read-a-proposal-for-review) |

The value changes in the item's example, in the proposed files, and in the item's values, with the origin `reviewer`. The corrected item awaits a decision again, whatever its decision was (P-I8): a person accepts the example as corrected, and only that example leaves. Refusals (none changes state, raises an event or journals a decision): a path the item does not trace returns the error result `CorrectedValueNotTraced` with the path; a value the schema of the contract refuses at that path returns `CorrectedValueOutOfContract` with the path and its `ConformanceFindings` (E5.5, see [Validate an edited value](#validate-an-edited-value)); a path its example cannot follow (through a value that holds no member, past the end of a list) returns `CorrectedPathNotWritable`; a blank value is no correction; then those of [Accept an item](#accept-an-item).

Observed: `ProposalReview.Items[].Values[]` (`Value`, `Origin` = `reviewer`), `ProposalReview.Items[].Decision` = `Pending`, `ProposalReview.Files` (the corrected example), `ProposalReview.PendingCount`.

## Validate an edited value

Trigger: a person editing an example on the Review screen types a value, keystroke by keystroke (E5.5): « Price at minimum » with `request.body.price` at `0.10` conforms; `request.body.size` at `XL` is outside the enum `S, M, L`; `request.body.name` emptied is a required field. A pure read: nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ValidateEditedValue` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Item: ReviewItemKey`, `Edit: ValueEdit (Path: text, Value: JSON text, may be empty)` |
| Outcome | Read Model | `ConformanceFindings` | `Conforms: yes/no`, `Findings: list of ConformanceFinding (Reason: one of RequiredField \| EmptyValue \| OutOfEnum \| WrongType \| BelowMinimum \| AboveMaximum \| TooShort \| TooLong \| PatternMismatch \| FormatMismatch \| OutOfContract, Detail: text)` |

The schema is the one the contract gives at that path for the item's operation: the request body, the response of the example's status, or the parameter. The value is read as `CorrectItem` writes it: JSON, or text when it is not JSON. An emptied value is `RequiredField` when the schema requires the field, else `EmptyValue`: removing a value is no correction. Without contract, or at a path the schema does not describe, a value that is not empty conforms. The Review screen asks at each keystroke and, while a value is refused, shows the reason under its field and offers neither to save the correction nor to accept the example.

Refusals (neither changes state nor raises an event): a path the item does not trace returns `CorrectedValueNotTraced`; an item the proposal does not hold returns `ReviewItemNotFound`; an absent proposal returns `ProposalNotFound`.

Observed: `ConformanceFindings.Conforms`, `ConformanceFindings.Findings[].Reason` and `Detail` (`OutOfEnum`, `S, M, L`).

## Approve a proposal

Trigger: a person reviewing the proposal.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ApproveProposal` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| State change | Domain Event | `ProposalApproved` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | see [Read a proposal for review](#read-a-proposal-for-review) |

Refusal: while an item awaits a decision, approval returns the error result `ApprovalRefused` with `PendingCount: count`; its message reads « 1 exemple en attente » for one pending item. It changes no state and raises no event.

Approval freezes the proposed files without the examples of the rejected items (P-I2).

Refusal: a failed check of E1.10 returns the error result `DeliveryBlocked` with the failed checks ([delivery preview and checks](../delivery-preview/README.md#block-a-delivery-that-fails-a-check), P-I5); it changes no state and raises no event. The checks read what would leave, without the examples of the rejected items.

Observed: `ProposalApproved`; `ProposalReview.Approved`; the `ApprovalRefused` error result, its `PendingCount` and its message; `ExamplesArchive` without the rejected examples.

## Discard a proposal

Trigger: a person takes back a proposal made by mistake, theirs or an agent's: `DELETE` at the address it was asked at, followed by its identifier (`/api/proposals/{id}`, and the same after `/api/proposals/microcks`, `/api/proposals/repository`, `/api/proposals/scenarios`, `/api/traffic/candidates` and `/api/workflows/arazzo-examples`). Any of these addresses takes back any proposal of the team space.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DiscardProposal` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Reviewer: Reviewer` |
| Reads | Gateway | `IDecisionJournalGateway` | whether a pull request was opened from the proposal, or whether it was already taken back |
| State change | Domain Event | `ProposalItemDecided` | one per item, `Decision` = `ProposalDiscarded`, who and when |
| State change | Repository | `IProposalRepository.Remove` | the proposal leaves the team space |
| Refusal | Exception | `ProposalDelivered` (409) | a pull request was opened from it: the answer gives its address, and the pull request is what to close |
| Refusal | Exception | `ProposalAlreadyApproved` (409) | it is approved without any example that leaves: the journal cannot tell whether its pull request was opened |

A proposal already taken back is answered the same (204) and nothing more is written; one nobody asked for returns `ProposalNotFound`. Who may not change the API is refused as for a decision, an agent included. The journal keeps what was decided on the proposal. A proposal without any item leaves no line: taken back twice, it is not found the second time. A pull request opened at the very moment the proposal is taken back stays open.

Observed: `RetrieveProposal` returns `ProposalNotFound`; `ListDecisions` holds the `ProposalDiscarded` entries.

## Read a proposal for review

Trigger: a person opening the proposal.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveProposal` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | `ProposalId: ProposalId`, `Subject: ProposalSubject`, `Files: list of ProposedFile`, `Items: list of (Item: ReviewItemKey, Technique: text, Algorithm: AlgorithmRef?, Decision: one of Pending \| Accepted \| Rejected, Values: list of ValueProvenance, Notes: list of ItemNote, Scenario: ScenarioProvenance?)`, `Uncovered: list of CoverageGap (Operation: OperationKey, Field: text, Technique: text, Algorithm: AlgorithmRef?, Reason: text)`, `PendingCount: count`, `Approved: yes/no`, `Notices: list of (Operation: OperationKey, Reason: text)`, `Notes: list of ProposalNote (Reason: text, Parameters: list of text)` |

Fields added by features: `Items[].Algorithm` and `Uncovered` ([boundary values and partitions](../boundary-values-and-partitions/README.md)), `Items[].Values` and `Items[].Notes` ([value resolution](../value-resolution/README.md)), `Items[].Scenario` ([Gherkin scenarios](../gherkin-scenarios/README.md)), `Notices` ([declared errors](../declared-errors/README.md)), `Notes` ([team dictionaries](../team-dictionaries/README.md)), `Threshold`, `Weights`, `Items[].Confidence` and `Items[].BelowThreshold` ([confidence score](../confidence-score/README.md)).

Refusal: an absent proposal returns `ProposalNotFound`.

Observed: `ProposalReview.Items`, `ProposalReview.Files`, `ProposalReview.PendingCount`, `ProposalReview.Approved` (no download is offered while it is `no`); `ProposalReview.Items[].Algorithm` and `ProposalReview.Uncovered`; `ProposalReview.Items[].Scenario` (reference and link origin) for an item a Gherkin scenario produced.

## Download the examples archive

Trigger: a person downloading the archive of an approved proposal. A pure read of the `ApprovedSnapshot` the aggregate froze at approval: nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalApproved` | see [Approve a proposal](#approve-a-proposal) |
| Trigger | Query | `DownloadExamplesArchive` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ExamplesArchive` | `ArchiveName: ArchiveName`, `Entries: list of text`, `Content: binary content` |

Refusals (neither changes state nor raises an event): an absent proposal returns `ProposalNotFound`; a found proposal with no approved snapshot returns the error result `ArchiveUnavailable`.

Observed: `ExamplesArchive.ArchiveName`, `ExamplesArchive.Entries` (one APIExamples file valid against `v1alpha1`), the `ArchiveUnavailable` error result before approval.

## Forget expired proposals

Every ten minutes, each team space forgets the proposals first saved before its retention. Afterwards they are not found (`ProposalNotFound`), like a proposal that never existed; the decision journal keeps what was decided on them.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ForgetExpiredProposals` | none: every team space holding proposals |
| Outcome | none | | the expired proposals no longer found |

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Submit a proposal | #23 (E1.5, E1.10); additions by #10, #12, #16, #18, #21, #55 |
| Accept an item | #23 (E1.5, E1.13); reviewer added by #59; from the Review screen and the CLI by #61 AC-01, AC-03 (E5.1, E5.4) |
| Reject an item | #59 AC-01 (E1.13); rejected examples left out of the archive by #59; from the Review screen and the CLI by #61 AC-02, AC-03 (E5.1, E5.4) |
| Correct an item | #61 AC-02, AC-03 (E5.1, E5.4); a value out of contract refused by #92 AC-02, AC-03 (E5.5) |
| Validate an edited value | #92 AC-01, AC-02, AC-03 (E5.5) |
| Approve a proposal | #23 AC-02, AC-03 (E1.5); checks by #21 AC-02 (E1.10) |
| Discard a proposal | #1207 AC-01, AC-03 |
| Read a proposal for review | #23 AC-01, AC-02, AC-03; additions by #10, #12, #16, #18, #55; after a restart or on another replica, #201 AC-01, AC-02 (§11 Scalability) |
| Download the examples archive | #23 AC-02 (E1.5) |
| An agent proposes, a person decides | #1107 AC-01 to AC-04 (principle 6, A6.8) |
| Forget expired proposals | #201 AC-03 (§11 Données, H3) |
