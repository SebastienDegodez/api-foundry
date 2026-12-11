# Tactical design — Proposal and decision

Context: Proposal and decision (`Proposal`, Supporting). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/proposal.md](../domain/event-model/proposal.md), an index of the features (one folder each).

The context records the human decision on every output of Foundry and hands out an approved output. In story #23 that output is the examples archive: a person downloads it from an approved proposal, so the download is a query of this context. No other context reads the approved snapshot.

## Aggregate `Proposal`

A proposal changes state across successive commands (submit, accept each item, approve) and must refuse an approval while any item awaits a decision: that invariant spans successive changes of one identity, so `Proposal` is an aggregate (E1.5; CONTRIBUTING.md § Where code belongs).

- **Root:** `Proposal`, identified by `ProposalId`, carrying `TeamSpaceId` (shared kernel) and its `ProposalSubject`.
- **Inside:** the `ProposedFile` values to deliver, the `ReviewItem` entities under decision, the `Notice` values shown to the reviewer (story #10), the `ProposalNote` values its producer reports about the proposal as a whole (story #55; with the items and notices, what a person reviews), the `ProposedDelivery` the checks start from (the proposed content and the `SourceContract` it is designed from, E1.10), the person's `PullRequestText` once they edit the description (story #21), and the `ApprovedSnapshot` once approved.
- **Created by** a static factory from a submission; the caller supplies the proposal identifier (determinism: no identifier is drawn inside the domain).
- **Consistency boundary:** one proposal; a command changes one proposal in one transaction.

### Invariants

| # | Invariant | Refusal | PRD |
| --- | --- | --- | --- |
| P-I1 | Approval requires a decision on every review item. | `ApprovalRefused` with the count of pending items (« 1 exemple en attente ») | E1.5 |
| P-I2 | Approval freezes an `ApprovedSnapshot` of the proposed files without the examples of rejected items; the examples archive is built only from that snapshot, so nothing can be downloaded before approval and no rejected example leaves Foundry. Once approved, no item can be decided any more. A pipeline generation's `ExportDelivery` (E1.6) freezes no snapshot: it hands its caller the checked candidate, never an archive of Foundry's download. | `ArchiveUnavailable` on download of a proposal without snapshot; `ProposalAlreadyApproved` on a decision after approval | E1.5, E1.13 |
| P-I3 | Review item keys are unique within a proposal, and a decision names an item of the proposal. | `DuplicateReviewItem` on submission, `ReviewItemNotFound` on a decision | E1.5 |
| P-I4 | A proposal is read and changed only within its own team space. | `ProposalNotFound` | §11 Isolation |
| P-I5 | Approval runs the checks of E1.10 itself, on the `DeliveryCandidate` it builds under the aggregate's lock (files without the examples of rejected items, and the pull request text), and freezes exactly that candidate; it refuses when a check failed, so nothing is approved when a secret is found. A `CheckReport` is built only by `DeliveryCandidate.Report` and is bound to that candidate: a report of another content is refused. The report names every check once, in catalogue order. | `DeliveryBlocked` with the failed checks and their findings | E1.10 |
| P-I6 | The pull request description is edited only before approval; approval freezes its text, edited or, only when nobody edited it, written by Foundry through the `IPullRequestWriter` (cut to GitHub's limits, never refused for them), in the `ApprovedSnapshot` with the files. An edit and an approval of the same proposal never interleave: an answered edit is in the snapshot or refused. | `PullRequestDescriptionFrozen` | E1.10 |
| P-I7 | A pull request is opened only from the `ApprovedSnapshot`: opening it approves first, under the aggregate's lock and with P-I1, P-I5 and P-I6, when nobody approved yet; it never approves an approved proposal again. Its branch is `foundry/<file-name stem>`, its commit holds the snapshot's files, its title and body are the snapshot's `PullRequestText`. | `ApprovalRefused`, `DeliveryBlocked`: nothing is written to the forge | E1.5, E1.10 |
| P-I8 | A person corrects one value an item traces (its `ValueProvenance` path): the value changes in the item's example in the proposed files and in its provenance, whose origin becomes `reviewer`, and the item awaits a decision again, so what leaves is accepted as corrected. A path the item does not trace is refused, and so is a correction after approval (P-I2). | `CorrectedValueNotTraced` with the path; `CorrectedPathNotWritable` when the example cannot hold a value at that path; `ProposalAlreadyApproved`; `ReviewItemNotFound` (P-I3). A refused correction changes nothing: the item and its example are checked and rewritten before either changes | E5.1 |

### Absent proposal: one convention

Every command and query that names an existing proposal (`AcceptItem`, `RejectItem`, `CorrectItem`, `ValidateEditedValue`, `ApproveProposal`, `RetrieveProposal`, `DownloadExamplesArchive`, `PreparePullRequestDescription`, `PreviewDelivery`, `EditPullRequestDescription`, `OpenPullRequest`) takes `ProposalId` and `TeamSpaceId` and returns the same error result, `ProposalNotFound`, when no proposal has that identifier in that team space. A proposal of another team space is indistinguishable from an absent one (P-I4). A found proposal that cannot serve the request returns the error result of its own rule: `ApprovalRefused` (P-I1), `ArchiveUnavailable` (P-I2), `DeliveryBlocked` (P-I5), `PullRequestDescriptionFrozen` (P-I6), `DuplicateReviewItem` or `ReviewItemNotFound` (P-I3). No operation answers an absent proposal with an empty result. Error results carry a reason and its parameters; the entry point picks the message (CONTRIBUTING.md § Where code belongs, row « User-facing text »).

### Entity and value objects

| Name | Kind | Holds |
| --- | --- | --- |
| `ReviewItem` | Entity (inside the aggregate) | `ReviewItemKey`, `Provenance`, `Decision` |
| `ProposalId` | Value Object | the proposal's typed identifier |
| `ProposalSubject` | Value Object | API name, API version, file-name stem (`ApiSlug` text from Test design) |
| `ProposedFile` | Value Object | repository path, content as text |
| `ReviewItemKey` | Value Object | `OperationKey`, item name |
| `Provenance` | Value Object | the technique that produced the item, as text (`nominal`, `boundary-values`, `gherkin`), the `AlgorithmRef` it ran when it has one (`boundary.values v1`, story #12, E1.12), its `ItemValues`: its `ValueProvenance` list and its `ItemNote` list (story #16, E1.8), and its `TraceSource`: an optional `ScenarioProvenance` (story #18, E1.3) and optional `RepresentedCalls` (E2.16) |
| `TraceSource` | Value Object | where an item is traced from, the Review's « Traced from »: the scenario it comes from, if any, and the observed calls it stands for, if any |
| `RepresentedCalls` | Value Object | how many observed calls a traffic item stands for, from 1 (`traffic.dedup v1`, E2.16) |
| `ScenarioProvenance` | Value Object | the scenario an item comes from: its reference (`features/pastry.feature#commander-un-millefeuille`) and the origin of its link (`tag`, `reference`, `pattern`), as text (story #18, E1.3) |
| `ValueProvenance` | Value Object | one value of the item: its path (`response.body.price`), the value as JSON text, its origin as text (`contract`, `generators.format v1`) |
| `ItemNote` | Value Object | what the producer reports about a value of the item: its path and a reason (`NoRequiredField`); the entry point picks the text |
| `ProposalNote` | Value Object | what the producer reports about the proposal as a whole, not one item: a reason (`UnusedDictionary`) and its parameters as text (`vat-numbers.yaml`, `vatNumber`); the entry point picks the text (story #55, E1.8). It takes no decision and does not block approval. |
| `CoverageGap` | Value Object | what the submitting context could not cover: `OperationKey`, field (text, empty for the whole operation), `Provenance`, reason (text, `no-constraint`) (story #12 AC-03) |
| `CoverageReport` | Value Object | the `CoverageGap`s of a proposal, in submission order; empty when everything is covered |
| `Decision` | Value Object | the state of an item: one of `Pending`, `Accepted`, `AutomaticallyAccepted` (by the team rule, E4.3), `Rejected` (E1.5, E1.13), `Withdrawn` (an automatic acceptance a person cancelled after the approval, once, E4.3) |
| `VerdictKind` | Value Object | what the journal records a person did: `Accepted`, `Rejected` (E1.13) or `Corrected` (E5.1), or the team rule did, `AutomaticallyAccepted`, and its cancellation by a person, `AcceptanceCancelled` (E4.3), each with the `Decision` it leaves on the item; a correction and a cancellation leave it `Pending` (P-I8); the opening of the pull request delivering the item by a person, `PullRequestOpened` (E1.5, E1.13), changes no item's decision |
| `Correction` | Value Object | what a person writes in place of one value of an item: its `CorrectedPath` (`request.body.price`) and its `CorrectedValue`, JSON text never blank (`0.10`; a text that is not wholly JSON, `12 monkeys`, stays a string); the reason it journals reads `request.body.price: 0.01 → 0.10` (E5.1) |
| `ValueEdit` | Value Object | what a person types in place of one value while editing an example, keystroke by keystroke: its `CorrectedPath` and its `EditedValue`, JSON text that may be empty (a field emptied); a `Correction` is the edit of a value that is not empty (E5.5) |
| `ConformanceFindings` | Value Object | what the contract says of an edited value, empty when it conforms: one `ConformanceFinding` per broken constraint, a `ConformanceReason` (`RequiredField`, `OutOfEnum`, `WrongType`, `BelowMinimum`…) and its detail as text (`S, M, L`); the entry point picks the text (E5.5) |
| `IValueConformance` | Gateway, a domain interface given to `judge` and to `correct` | « Does this value conform to the schema of the contract at this path of this item's example? » See [Gateway](#gateway) |
| `ExampleEditing` | Value Object | the two gateways a correction goes through: the `IValueConformance` that refuses a value out of contract, then the `IExampleCorrector` that writes it (E5.1, E5.5) |
| `IExampleCorrector` | Gateway, a domain interface given to `correct` | « Write this correction into the example of this item. » The domain sees files as text; the adapter (`Foundry.Infrastructure.ExampleCorrection.YamlExampleCorrector`) sets the value at the path under `operations.<operation>.<item name>` of the APIExamples file that holds the item and returns any other file as it is |
| `Reviewer` | Value Object | the person who decides, as the entry point knows them (the OIDC user name), not blank (E1.13); `team rule` for an automatic acceptance (E4.3) |
| `DecisionReason` | Value Object | the reason a person gives for a decision, as text; empty when they give none (E1.13) |
| `DecisionStamp` | Value Object | who decided and when: the `Reviewer` and the time the handler read from `IDecisionClock` |
| `Verdict` | Value Object | a `Decision` other than `Pending` and its `DecisionReason` |
| `Ruling` | Value Object | a `Verdict` and its `DecisionStamp`: what a person decides on one item |
| `DecidedItem` | Value Object | the object of a decision: the `ProposalId` and the `ReviewItemKey` |
| `ProposedContent` | Value Object | the subject, the proposed files and the `CoverageReport` shown to the person who decides |
| `ApprovedSnapshot` | Value Object | the `DeliveryContent` frozen at approval: the subject and the proposed files, without the examples of rejected items, and always the `PullRequestText` that was checked, the person's or Foundry's (E1.10) |
| `IRejectionFilter` | Gateway, a domain interface given to `approve` and `deliveryCandidate` | « Take the examples of these rejected items out of these files. » The domain sees files as text; `Foundry.Infrastructure.Rejections.YamlRejectionFilter` removes `operations.<operation>.<item name>` from APIExamples files, and an operation left empty, and returns any other file as it is |
| `ProposedChange` | Value Object | what an item changes: its `Provenance` and its `Severity` (story #21) |
| `Severity` | Value Object | one of `Breaking`, `Compatible`; from the submission, `Compatible` by default, until the classification of E1.14 (E1.20) |
| `SourceContract` | Value Object | the contract a proposal is designed from: its `DocumentPath` and its `DocumentText`; read by the checks, never delivered (E1.10) |
| `ProposedDelivery` | Value Object | what the proposal was submitted with: its `ProposedContent` and optional `SourceContract` |
| `DeliveryContent` | Value Object | what would leave: the `ProposedContent` without the examples of rejected items, and its `PullRequestText` |
| `DeliveryCandidate` | Value Object | what the checks read: a `DeliveryContent` and the optional `SourceContract`; the only builder of a `CheckReport`, from the format results, adding the content rules (E1.10) |
| `DeliveryDraft` | Value Object | the `ProposedDelivery` and the person's optional `PullRequestText`, held by the approval until it freezes them |
| `PullRequestText` | Value Object | a `PullRequestTitle`, not blank (`PullRequestTitleMissing`), on one line of at most 256 characters (`PullRequestTitleInvalid`), and a `PullRequestBody` of at most 65,536 characters (`PullRequestBodyTooLong`): GitHub's limits (E1.10). Azure DevOps keeps at most 4,000 characters of description: its adapter refuses a longer body with `PullRequestBodyTooLong` (4000) before anything is written, never cutting the reviewed text |
| `IPullRequestWriter` | Gateway, a domain interface given to `approve` | « Write the pull request text Foundry generates for this proposal »: frozen at approval when nobody edited it; `Foundry.Application.Proposal.PullRequestDescriptions` writes it |
| `IDeliveryChecks` | Gateway, a domain interface given to `approve` | « Which checks of E1.10 does this candidate pass? »; see § Gateway |
| `DeliveryCheck` | Value Object | one of the checks of E1.10, with its code: `openapi-valid`, `api-examples-v1alpha1`, `operation-keys`, `bodies-conform` (the bodies against the contract's schemas, a flag only), `arazzo-1.1` (the structure of an Arazzo file, E3.3), `no-secret`, `ai-file-flagged` |
| `CheckReport` | Value Object | the `DeliveryCandidate` it checked and its `CheckResults`, one per `DeliveryCheck` in catalogue order (refused otherwise); no public constructor |
| `CheckResults` | Value Object | first-class collection of `CheckResult`; its failed results, which `DeliveryBlocked` carries |
| `CheckResult` | Value Object | a `DeliveryCheck` and its `CheckFinding`s; its `CheckOutcome`: `Failed` when a finding fails, `Flagged` when it only flags, `Passed` otherwise |
| `CheckFinding` | Value Object | a `FindingReason` and a `FindingTarget` (`DocumentPath`, `FindingDetail`: the unknown property, the operation key, the kind of secret) |
| `FindingReason` | Value Object | `OpenApiInvalid`, `ContractMissing`, `UnknownProperty`, `SchemaViolation`, `UnknownOperation`, `SecretFound`, `AiMentionMissing`, `UnrecognisedFile` (each fails), `AiFile` and `SecretSuspected` (flags) |
| `ContentChecks` | Domain Service | the two checks on the content's text: `no-secret` on every file and on the pull request title and body: a key or token recognised by its shape fails anywhere (private key; GitHub `gh*_` and `github_pat_` tokens; AWS, Slack, Stripe live and Google API keys; JSON web tokens); a credential an example may legitimately show (`password:` and `Authorization:` values, a key ending in `password`, `passwd` or `pwd` included, `true`, `false` and `null` excepted; long hex `client_secret` and `x-api-key` values, `OAUTH_CLIENT_SECRET` included) is only flagged (`SecretSuspected`) in a file, so a login API can be delivered, and fails in the pull request text; a placeholder such as `<…>`, `${…}`, `****` or `changeme` is no finding and `ai-file-flagged` (an `*.ai-examples.yaml` or `*.ai-examples.yml` file carries « Generated by AI, review needed » in its header comment, E4.4; recognised by its name while the domain holds no AI provenance) |
| `Notice` | Value Object | `OperationKey`, reason as text (`NoDeclaredErrorResponse`, `StreamingNotDescribed` since #83): what the producer of the proposal reports instead of inventing an item (E1.2, E1.4). It awaits no decision and is not delivered. |
| `ArchiveName` | Value Object | `<file-name stem>-examples.zip`, from the snapshot's `ProposalSubject`: `api-pastry-2.0-examples.zip` for API Pastry 2.0 (story #23, example 1) |
| `PullRequestDelivery` | Value Object | what a forge receives to open a pull request (E1.5): its `PullRequestBranches` (the base `RepositoryBranch`, shared kernel, and the head `BranchName` `foundry/<file-name stem>-<proposal>`, `foundry/order-api-1.3-7f3a9c2e`, one per proposal and always a git name) and the `ApprovedSnapshot`, the only source of its files and its `PullRequestText` (P-I7) |

These types live in `Foundry.Domain.Proposal` and never leave the context: the published contract below has its own records.

### Confidence score

Each review item is scored from the origins of its values (E4.3, E4.6, PRD §9, H2); [confidence score](../domain/event-model/confidence-score/README.md) holds the weights and the rules. The score is computed on each read of the proposal, never stored, so a correction (origin `reviewer`) rescores the item at once.

| Name | Kind | Holds |
| --- | --- | --- |
| `ConfidenceScore` | Value Object, first-class collection of `OriginShare` | the share of each origin kind among an item's values, in the order of `OriginKind`; its score is their mean weight with two decimals, rounded down so a score shown never reaches a threshold the item is below, none without values; its contributions are rounded by largest remainder so they add up exactly to the score; below a threshold when the exact mean, not the rounded score, is strictly lower; an origin no kind reads is `OriginKind.UNKNOWN`, weighing nothing. Built from `ItemValues` only: no draw, decimal arithmetic. Versioned as `confidence.origins v1` (`ConfidenceScore.WEIGHTS`). |
| `OriginKind` | Value Object (enumeration) | the kind of an origin read from its text (`contract`, `gherkin <scenario>`, `dictionary <file>`, `memory <file>`, `dispatch key`, `ai <provider> <model>`, `ai <provider> <model> skill <name>@<commit>` (`ai-skill`, E4.1; a skill cited without its commit weighs as `ai`), `technique <algorithm>`, `arazzo <expression>` (a value an existing Arazzo workflow states for a step, E3.8, weighing as a technique), `microcks expression`, `reviewer`; any other text a `generator`) and its fixed weight, from 1.00 down to 0.40 in the order of §9 |
| `OriginShare` | Value Object | one `OriginKind` and how many of the item's values it gave; its contribution to the score, count × weight / number of values, with two decimals |


### Automatic acceptance

The team's explicit rule of E4.3 and E1.13 ([automatic acceptance](../domain/event-model/automatic-acceptance/README.md)): Foundry accepts alone the items a person would trust most, and only when the team wrote the rule. It decides items, never delivers: approval, the checks of E1.10 and the pull request stay a person's (principle 1).

| Name | Kind | Holds |
| --- | --- | --- |
| `AcceptanceRule` | Value Object | the valid threshold of a team that allows automatic acceptance; it accepts an item whose `ConfidenceScore` is present and not below it, whose values hold no origin a person must judge (`OriginKind` `ai`, `ai-skill`, `masked`, `unknown`) and that carries no `ItemNote`; the reason it journals reads `0.95 ≥ 0.90` |
| `AutomaticAcceptanceNotFound` | Refusal | a cancellation of an item that is not automatically accepted, or whose acceptance is already cancelled |
| `CancelledAcceptance` | Value Object | what a cancellation leaves: the `ProposalItemDecided` it journals and, once the proposal was approved, the withdrawal proposal: the approved files without the examples of every item withdrawn so far, the same contract, the note `AutomaticAcceptanceWithdrawn`, no item to decide |
| `AcceptanceSafeguards` | Value Object | what an automatic acceptance waits on: whether the checks find the proposal deliverable, read under the proposal's lock, and the journal that keeps each acceptance before its item changes |

`Proposal.AcceptAutomatically` decides every pending item the rule accepts (`AutomaticallyAccepted`, reviewer `team rule`) and returns their events; it decides nothing once approved. `Proposal.CancelAutomaticAcceptance` puts the item back to `Pending` before approval, and proposes the withdrawal after it, leaving the approved snapshot as frozen (P-I2).

### Automatic merge

The second explicit rule of the team ([automatic merge](../domain/event-model/automatic-merge/README.md), E4.3, E1.13): once automatic acceptance decided every item of a proposal and a person had Foundry open its pull request, Foundry merges that pull request on the forge when the team wrote `autoMerge: true`. It is the only write to a repository Foundry does on its own, and it goes no further than the forge lets any member go.

| Name | Kind | Holds |
| --- | --- | --- |
| `AutomaticMerge` | Aggregate | the proposal (its identity), its pull request (`PullRequestLocation`: `PullRequestBranches`, address and `PullRequestPin`, the number and the commit Foundry pushed) and since when it awaits the forge, and its `MergeStatus`: `Awaiting`, `Merging` (the rule asked the forge, not confirmed yet), `Merged` (the merge commit) or `Stopped` (a `MergeStopCause` and the forge's words); only an awaiting merge changes, once |
| `MergeStopCause` | Value Object (enum) | why Foundry gave a merge up: `RuleOff`, `NotTeamRepository`, `NotApproved`, `NotAcceptedByRule`, `ProducerReports`, `CheckFailed`, `PullRequestClosed`, `ForgeConflict`, `ForgeRefused`, `HeadChanged`, `SharedRepository`, `Expired`, `BaseChanged`, `MergedByPerson` |

`Proposal.AutomaticMergeHold` tells what keeps the proposal from an automatic merge, nothing when it is approved, holds items, every one `AutomaticallyAccepted`, and no note nor notice; `Proposal.JournalAutomaticMerge` journals one `ProposalItemDecided` per item, reviewer `team rule`, under the proposal's lock. `VerdictKind` gains `AutomaticallyMerged` and `AutomaticMergeStopped`: neither changes the item's decision.

### Domain events

Raised by the root after the state change; immutable records carrying identities only (CONTRIBUTING.md § Where code belongs).

| Event | Payload | Raised when |
| --- | --- | --- |
| `ProposalSubmitted` | `ProposalId`, `TeamSpaceId` | a proposal is created from a submission |
| `ProposalItemDecided` | `DecidedItem` (`ProposalId`, `ReviewItemKey`), `Ruling` (`VerdictKind`, `DecisionReason`, `Reviewer`, time) | a person accepts, rejects (E1.13) or corrects (E5.1, `VerdictKind` `Corrected`) an item, or accepts or rejects a proposed contract (FR-107, raised by `ProposedContract`); the decision journal appends it as it is (§11 Audit) |
| `ProposalApproved` | `ProposalId`, `TeamSpaceId` | a person approves, every check passed, and the snapshot is frozen |
| `PullRequestDescriptionEdited` | `ProposalId`, `TeamSpaceId` | a person rewrites the pull request title and body before approval (story #21) |
| `ExamplePullRequestOpened` | `DeliveredExample` (`ExampleSubject`: `ApiIdentity`, `ReviewItemKey`; `ExampleReview`: `ExampleProduction` (technique, `ValueOrigins`), `Reviewer`), `PullRequestOpening` (`PullRequestLocation`, opened at) | Foundry opened a pinned pull request: one per example it delivers (`Proposal.ExamplesOpened`), for the delivered examples journal (FR-104) |
| `PullRequestSettled` | `PullRequestAddress`, `PullRequestSettlement` (`PullRequestState`, settled at) | the follow-up finds the pull request merged or closed without a merge (FR-104) |

`ProposalItemDecided` carries the author, the reason and the time on top of identities: it is the audit record itself (E1.13, §11 Audit). The use case that took the decision appends it to the journal; no event is dispatched to another context.

## Aggregate `ProposedContract`

FR-107, NFR-02, §11 Isolation. A contract Foundry deduced from the traffic of a flow without a contract is kept until a person accepts or rejects it, and a decision is final: that invariant spans successive commands on one identity, so `ProposedContract` is an aggregate of its own, not a `Proposal` (whose example files, items decided one by one, approval, delivery and purge at the traffic's retention do not fit one decision on a whole, kept without limit).

- **Root:** `ProposedContract`, identified by `ProposedContractId`, the SHA-256 digest of its document (the document names its flow in `info.title`, so two flows never share an id), carrying `TeamSpaceId` (`ProposedContractIdentity`).
- **Inside:** the `ContractReview` entity: the `ProposedContractContent` (the `ProposedFlow`, its `TrafficFlowName` and the file `<flow key>.openapi.yaml`, and the `ContractStructure`: the first-class collection `ProposedOperations`, each `ProposedOperation` with its `OperationRoute` (`RouteMethod`, `RoutePath`) and `OperationEvidence` (`CallsSeen`, and the first-class collection `ProposedFields`, each `ProposedField` with its `FieldPlacement` (`BodyPlace`, `BodyPath`) and `FieldSchema` (`FieldPresence`, the first-class collection `FieldTypes`)), and the document text) and its `ReviewTimeline` (proposed at, then the `Ruling` once decided).
- **Created by** `ProposedContract.Propose` from the `ProposedContractDraft` that `PreviewTrafficContract` builds from the `ConsolidatedContract`, copying its structure only: never the patterns still to confirm (their text may hold an observed path segment), never the unread calls, and no field able to hold an observed value (no example, enum or default) (NFR-02). `ProposedContract.Recall` rebuilds a stored one.
- **Consistency boundary:** one proposed contract; a command changes one in one transaction.

Invariants:

- A proposed contract belongs to its team space: another team's id is answered `ProposedContractNotFound` (HTTP 404, §11 Isolation).
- A decided contract refuses any other decision: `ProposedContractAlreadyDecided` (HTTP 409).
- Accepting or rejecting changes the state only (no pull request, no publication, no binding of the flow); the flow stays without a contract.
- A traffic that changes the document gives another digest, so another proposed contract dated anew; the former keeps its state. The same document consolidated again finds the proposed contract already kept, decided or not.

`Accept(DecisionStamp)` and `Reject(DecisionReason, DecisionStamp)` answer a `ProposalItemDecided` of the existing format: `DecidedItem` = (`ProposalId` of the same text as the `ProposedContractId`, `ReviewItemKey` with operation `*` and item name `<flow key>.openapi.yaml`), `Ruling` = accepted or rejected with the `Reviewer` and the time of `IDecisionClock`. The decision journal keeps it unchanged in its format, and `ListDecisions` shows it with no delivery.

## Use cases

| Use case | Kind | Namespace | Calls | PRD |
| --- | --- | --- | --- | --- |
| `SubmitProposal` | Command | `Foundry.Application.Shared.Proposal` (open host service) | `IProposalRepository` | E1.5, E1.10 |
| `AcceptItem` | Command | `Foundry.Application.Proposal` | `IProposalRepository`, `IDecisionClock`, `IDecisionJournalGateway` | E1.5, E1.13 |
| `RejectItem` | Command | `Foundry.Application.Proposal` | `IProposalRepository`, `IDecisionClock`, `IDecisionJournalGateway` | E1.13 |
| `CorrectItem` | Command | `Foundry.Application.Proposal` | `IProposalRepository`, `IDecisionClock`, `IDecisionJournalGateway`, `ExampleEditing` (`IValueConformance`, `IExampleCorrector`) | E1.13, E5.1, E5.5 |
| `ValidateEditedValue` | Query, Read Model `ConformanceFindings` | `Foundry.Application.Proposal` | `IProposalRepository`, `IValueConformance` | E5.5 |
| `ListDecisions` | Query, Read Model `DecisionHistory` | `Foundry.Application.Proposal` | `IDecisionJournalGateway`, `IProposalRepository` | E1.13, §11 Audit |
| `SummarizeOpenProposals` | Query, Read Model `OpenProposalsSummary` | `Foundry.Application.Proposal` | `IProposalRepository` (`allIn`: every proposal of one team space, P-I4) | E1.5, E5.6 |
| `ApproveProposal` | Command | `Foundry.Application.Proposal` | `IProposalRepository`, `DeliveryGate` (`IRejectionFilter`, `PullRequestDescriptions`, `IDeliveryChecks`) | E1.5, E1.10, E1.13 |
| `EditPullRequestDescription` | Command | `Foundry.Application.Proposal` | `IProposalRepository` | E1.10 |
| `RetrieveProposal` | Query, Read Model `ProposalReview` (with `Threshold` and `ThresholdInvalid`) | `Foundry.Application.Proposal` | `IProposalRepository`, `IConfidenceThresholds` | E1.5, E1.10, E4.3, E4.6 |
| `DownloadExamplesArchive` | Query, Read Model `ExamplesArchive` | `Foundry.Application.Proposal` | `IProposalRepository`, `IArchiveWriterGateway` | E1.5 |
| `PreparePullRequestDescription` | Query, Read Model `PullRequestDescription` | `Foundry.Application.Proposal` | `IProposalRepository`, `IPullRequestLanguagesGateway` | E1.10, E1.20, E1.21 |
| `PreviewDelivery` | Query, Read Model `DeliveryPreview` | `Foundry.Application.Proposal` | `IProposalRepository`, `DeliveryGate` | E1.10 |
| `CheckDelivery` | Query of the open host service, Read Model `DeliveryVerdict` | `Foundry.Application.Proposal` | `IProposalRepository`, `DeliveryGate` | E1.10 |
| `OpenPullRequest` | Command, answers the Read Model `OpenedPullRequest` | `Foundry.Application.Proposal` | `IProposalRepository`, `IUnitOfWork`, `DeliveryGate`, `IPullRequestForgeGateway`, `RepositoryAccess` and `IdentifyRepositoryOwner` (Team context), then `IDecisionJournalGateway` and `IDecisionClock` (the opening journaled), `IDeliveredExamplesJournalGateway` (its examples, when the forge pinned it) and `ScheduleAutomaticMerge` | E1.5, E1.10, E1.13, §11 Isolation, §11 Audit |
| `ListDeliveredExamples` | Query, Read Model `DeliveredExamplesViewModel` | `Foundry.Application.Proposal` | `IDeliveredExamplesJournalGateway` | FR-104, NFR-02, §11 Isolation |
| `FollowOpenedPullRequests` | Command, run by `OpenedPullRequestsFollowUp` | `Foundry.Application.Proposal` | `IDeliveredExamplesJournalGateway`, `IPullRequestMergesGateway` (`StatusOf`), `IDecisionClock` | FR-104 |
| `ScheduleAutomaticMerge`, `MergeAutomatically` | Commands | `Foundry.Application.Proposal` | `IProposalRepository`, `IAutomaticMerges`, `MergeEligibility` (`ITeamAcceptanceRules`, `DeliveryGate`, `RepositoryAccess` and `IdentifyRepositoryOwner` of Team context), `IPullRequestMergesGateway`, `IDecisionJournalGateway`, `IDecisionClock` | E4.3, E1.13, E1.5, §11 Audit |
| `RetrieveAutomaticMerge` | Query, Read Model `AutomaticMergeReview` | `Foundry.Application.Proposal` | `IProposalRepository`, `IAutomaticMerges`, `ITeamAcceptanceRules` | E4.3, §19 |
| `AcceptAutomatically` | Command, run by `SubmitProposal` after each submission it is given the rule for | `Foundry.Application.Proposal` | `IProposalRepository`, `IUnitOfWork`, `IDecisionJournalGateway`, `IDecisionClock`, `DeliveryGate`, `ITeamAcceptanceRules` (Team context's `RetrieveAutomaticAcceptance`) | E4.3, E1.13, E1.10 |
| `CancelAutomaticAcceptance` | Command, answers `CancelledAcceptance` | `Foundry.Application.Proposal` | `IProposalRepository`, `IUnitOfWork`, `IDecisionJournalGateway`, `IDecisionClock`, `IRejectionFilter` | E4.3, §11 Audit |
| `ReportOperationCoverage` | Query, Read Model `OperationCoverageReport` | `Foundry.Application.Proposal` | `IProposalRepository` | E1.6, E5.2 |
| `ReportValueNotes` | Query, Read Model `ValueNotesReport` (the notes on the values of the items that leave: `RequiredValueToComplete`, `DeducedValueToReview`, `GenericPlaceholder`…, in item order; #615) | `Foundry.Application.Proposal` | `IProposalRepository` | E1.6, E1.8 |
| `RetrieveSourceContract` | Query, Read Model `SourceContract` (optional) | `Foundry.Application.Proposal` | `IProposalRepository` | E5.2 |
| `ReportScenarioTraces` | Query, Read Model `ScenarioTraceReport` | `Foundry.Application.Proposal` | `IProposalRepository` | E1.3, E5.2 |
| `ExportDelivery` | Query, Read Model `DeliveryExport` | `Foundry.Application.Proposal` | `IProposalRepository`, `DeliveryGate`, `IArchiveWriterGateway` | E1.6, E1.10 |
| `PreviewTeamFolderChange` | Query, Read Model `TeamFolderChangePreview` | `Foundry.Application.Proposal` | `ReviseTeamFolder` (Team context), `IPullRequestLanguagesGateway`, `ITeamFolderWording` | E5.3 |
| `OpenTeamFolderPullRequest` | Command, answers the Read Model `OpenedPullRequest` | `Foundry.Application.Proposal` | `RepositoryAccess`, `ReviseTeamFolder` (Team context), `IPullRequestLanguagesGateway`, `ITeamFolderWording`, `IPullRequestForgeGateway` | E5.3, E1.5 |
| `PreviewTrafficContract` | Query that keeps the proposed contract (idempotent), Read Model `TrafficContractPreview` | `Foundry.Application.Proposal` | `ConsolidateTrafficContract` (Test design), `IDeliveryChecks`, `IProposedContractRepository`, `IDecisionClock` | E2.4, E1.10, FR-107, NFR-02 |
| `DownloadTrafficContract` | Query, Read Model `TrafficContractFile` | `Foundry.Application.Proposal` | `IProposedContractRepository`, `IDeliveryChecks`, `ConsolidateTrafficContract` (Test design, only to tell an empty flow) | E2.4, E1.10, FR-107 |
| `ListProposedContracts` | Query, Read Model `ProposedContractListViewModel` | `Foundry.Application.Proposal` | `IProposedContractRepository` | FR-107, §11 Isolation |
| `RetrieveProposedContract` | Query, Read Model `ProposedContractViewModel` | `Foundry.Application.Proposal` | `IProposedContractRepository` | FR-107, §11 Isolation |
| `AcceptProposedContract`, `RejectProposedContract` | Commands, answer the Read Model `ProposedContractViewModel` | `Foundry.Application.Proposal` | `IProposedContractRepository`, `IDecisionJournalGateway`, `IDecisionClock` | FR-107, E1.13, §11 Audit |

`DownloadExamplesArchive` packs the files of the approved snapshot into one ZIP each time a person downloads it: nothing is stored, no event is raised. `ProposalReview` shows, for each item, its technique and its algorithm, and the proposal's `CoverageReport` (story #12 AC-01, AC-03). `ExamplesArchive` shows the `ArchiveName`, its entries (the proposed files' repository paths, in snapshot order: `examples/api-pastry-2.0.examples.yaml`) and the archive content. Entries keep the repository layout of PRD §10, so the ZIP and a later pull request hold the same paths.

`PreparePullRequestDescription` (story #30) describes the pull request that will carry the proposal, in the language of the proposal's team space, whoever asks: the query takes no language of the person, so a description is the same for every member of the team (§11 Langues). `PullRequestDescription` shows that `Language`, the `ProposalSubject`, the proposed files' repository paths in proposal order and the number of review items. Its text is laid out by the application (`PullRequestDescriptions`, Markdown with the words of the `IPullRequestWording` port, which the entry point answers from the message file of that language, CONTRIBUTING.md § Where code belongs, row « User-facing text »). Paths and the API name are copied as they are, never translated; paths, operation keys and item names are escaped and kept on one line, so they open neither a link nor a heading. Nothing is stored and no event is raised. Since story #21 it also groups the changes by `Severity` (breaking first, empty groups left out) and carries the person's `PullRequestText` when they edited it with `EditPullRequestDescription`: that text, or the one frozen at approval, is shown as it is; else the description writes the groups' headings and links each breaking change to its review at the `ReviewPage` address configured for the deployment (`foundry.review-page.url`), never at an address a request named (E1.20). An absent proposal returns `ProposalNotFound` (P-I4).

`PreviewDelivery` (story #21) shows what an approval would let out and why: each proposed file with its added and removed lines and its diff (every file is new while Foundry does not read the target repository, so the diff is all additions), each change with its reason (the technique), its `AlgorithmRef` and its `Severity`, and the `DeliveryVerdict` of the `CheckReport` `IDeliveryChecks` answers now, the same records `CheckDelivery` publishes. Nothing is stored, packed or raised. Both read the proposal's `DeliveryCandidate` through the `IRejectionFilter`: what would leave, without the examples of rejected items, and only the changes of items not rejected. `ApproveProposal` gives the aggregate the `IDeliveryChecks`, which it runs on the candidate it freezes, and the aggregate refuses with `DeliveryBlocked` while a check fails (P-I5), so neither the ZIP nor a later pull request can exist for it. `DeliveryGate` is the one application service every way out goes through.

`OpenPullRequest` (E1.5) is the pull request way out. It first asks Team context whether the team space reaches the base repository (`RepositoryAccess`: named by its settings and bound to it by an administrator, §11 Isolation); any other is refused with `ForgeRepositoryNotFound`, the answer of a repository the forge does not reach, before anything is approved. Then it asks Team context who owns the base repository (`IdentifyRepositoryOwner`): a repository an administrator bound to another team is refused with `RepositoryOwnedByAnotherTeam` (HTTP 403), whatever the team's own settings list (API ownership rule). Then it asks `DeliveryGate` for the proposal's approved snapshot: the gate approves the proposal first when nobody has (the same approval as `ApproveProposal`, P-I1, P-I5, P-I6) and the use case commits it; then it gives `IPullRequestForgeGateway` a `PullRequestDelivery` onto the base `RepositoryBranch` the person chose, and answers the forge's `OpenedPullRequest` (the pull request's address and branch). A failed check refuses the opening with `DeliveryBlocked` before the forge is called (P-I7). A refusal of the forge (`ForgePermissionMissing`, `ForgeRepositoryNotFound`, `PullRequestBranchExists`, `ForgeRulesRefused`, `ForgeUnavailable`) leaves the proposal approved: the decision stands and the archive stays downloadable. Foundry keeps no state of the pull request beyond its journal: the forge refuses a branch that already exists, so a second opening of the same proposal is refused, not duplicated. The command names the person who opens it (`Reviewer`); once the forge opened the pull request, `Proposal.JournalPullRequest` journals one `ProposalItemDecided` per item whose example the frozen snapshot holds (not rejected; a withdrawn one included, P-I2), `VerdictKind` `PullRequestOpened`, that person as author, the pull request's address as reason, the time of the `IDecisionClock`, under the proposal's lock (E1.13, §11 Audit). `PullRequestOpened` changes no item's decision. An entry the journal could not keep is logged and the opening stands, since the pull request exists on the forge.

`ReportOperationCoverage` and `ExportDelivery` (story #31) serve a pipeline generation, run by the CLI with no person deciding items ([pipeline generation](../domain/event-model/pipeline-generation/README.md)). `OperationCoverageReport` lists, for each operation the caller gives (the contract's, in its order), the technique codes of the items that would leave (not rejected), once each in item order; it counts the operations with a `nominal` item and those with an error item (`declared-error` or `constraint-negative`, the codes Test design publishes in `ReviewItemDraft`). `ExportDelivery` asks `DeliveryGate` for the content of the proposal's `DeliveryCandidate` once the checks found no failure in it (`DeliveryCandidate.CheckedWith`, refused with `DeliveryBlocked`, P-I5) and answers its `ArchiveName`, its files and their ZIP, packed by `IArchiveWriterGateway`. It freezes nothing and raises no event: the proposal stays unapproved, so `DownloadExamplesArchive` still answers `ArchiveUnavailable` (P-I2). What a pipeline writes stays in its own workspace; it reaches a repository or Microcks only through a step a person controls (E1.5).

The coverage a person sees before delivering ([coverage](../domain/event-model/coverage/README.md), E5.2) reads the same `OperationCoverageReport`: the entry point asks `RetrieveSourceContract` for the contract the proposal is designed from (the proposal tells it through `IProposalDescription.Contract`), Test design's `InspectContract` for its operations, then `ReportOperationCoverage`, exactly as the CLI does, so both show the same figures. `OperationCoverageReport.CoveredBy(TechniqueCode)` counts the operations a technique covers. `ReportScenarioTraces` answers `ScenarioTraceReport`: the scenarios traced to an item that would leave, on the scenarios read, the distinct references of the scenario items and the notes `UncoveredScenario` Test design submits for the scenarios nothing links. Nothing is stored and no event is raised.

### Team folder changes

`PreviewTeamFolderChange` and `OpenTeamFolderPullRequest` (E5.3, [team folder editing](../domain/event-model/team-folder-editing/README.md)) carry a change of the team's `.foundry/` folder, a dictionary or the confidence threshold, the only way it leaves: by a pull request a person opens (principle 1). They hold no aggregate and raise no event: the pull request is the record of the change. Both take a `TeamFolderEdit` (`DictionaryEdit`: the dictionary and its edited text; `ConfidenceThresholdEdit`: the threshold as typed; `SpaceSettingsEdit`: the pull request language and the retention of the Settings screen, each optional, [space settings](../domain/event-model/space-settings/README.md)), ask Team context for the `TeamFolderRevision` through its published `ReviseTeamFolder` (which refuses an edit a generation could not read, so no pull request is ever prepared for it), and build a `RevisedFile` from it:

| Value object | Namespace | Holds | Rule it guards | PRD |
| --- | --- | --- | --- | --- |
| `FileRevision` | `Foundry.Domain.Proposal` | the current and the revised text of one file (`DocumentText`) | Its `LineDifferences`: the lines both texts begin and end with kept, then the longest common sequence of the lines between them, the other lines removed or added, in file order. Beyond 4,000,000 pairs of lines between them, every current line is removed then every revised line added (a correct difference whose table would not fit in memory). | E5.3 |
| `LineDifferences`, `LineDifference`, `LineChange` | `Foundry.Domain.Proposal` | the lines of a difference, each `ADDED`, `REMOVED` or `UNCHANGED` with its text | First-class collection; counts the added and removed lines. | E5.3 |
| `RevisedFile` | `Foundry.Domain.Proposal` | the repository path (`DocumentPath`) and its `FileRevision` | Refused with `TeamFolderUnchanged` when the revision changes no line (the same lines with other line endings, or another final line ending, change nothing a line difference can show); its commit expects the base to hold the current text at its path (`BaseFile`: the path and the `BlobId`, the SHA-1 Git gives the text); its branch is `foundry/<file-name stem>-<first eight hexadecimal digits of the SHA-256 of the revised text>`, the same for the same edit, so one edit opens one pull request at most. | E5.3, E1.5 |
| `PullRequestChange` | `Foundry.Domain.Proposal` | the files of one commit (`CommitFiles`: the `ProposedFiles` and the `BaseFile`s the base must hold) and the pull request text | What a `PullRequestDelivery` carries besides its branches: the approved snapshot's files and frozen text (P-I7), expecting nothing of the base, or the one revised file of a team folder change, expecting the base to hold the file as Foundry read it. | E1.5, E5.3 |

The title and body are written in the team space's pull request language (`IPullRequestLanguagesGateway`) with the words of the `ITeamFolderWording` port: the title names the file, the body its author (the `Reviewer`) and its added and removed lines. `OpenTeamFolderPullRequest` asks `RepositoryAccess` first (§11 Isolation, `ForgeRepositoryNotFound`), then who owns the base repository, as `OpenPullRequest` does (`RepositoryOwnedByAnotherTeam`, API ownership rule), revises the edit again, then gives `IPullRequestForgeGateway` a `PullRequestDelivery` of the one revised file onto the base the person chose; the forge's refusals are those of `OpenPullRequest`, plus `TeamFolderOutdated` (HTTP 409): the base holds another content at that path, or none, so the pull request would revert the lines merged since Foundry's copy was read; nothing is written.

A third edit, `MemoryPromotion` (the field and the value a person promotes, [team memory](../domain/event-model/team-memory/README.md), E4.2), adds a learned value to a file of `.foundry/memory/`: Team context revises it only when the team space proposes that value, and creates `.foundry/memory/<field>.yaml` (or `<field>-2.yaml` and on, when a file of that name holds another field) when no memory file holds that field; a file the team folder does not hold is expected absent from the base, the forge reading an absent file as the empty text (`BlobId` of the empty text), so a file created there since is never overwritten (`TeamFolderOutdated`). Every team folder change is read by the no-secret check of E1.10 before its preview and its pull request (`RevisedFile.SecretCheck`, `DeliveryBlocked`, HTTP 409): the revised file, with each list item read beside its key (`KeyedText`: `user.pwd:` then `- hunter2` reads as `user.pwd: hunter2`, a flow list likewise), and the title and body. The edit chooses the check (`TeamFolderEdit.SecretCheck`), never the path. A dictionary a person edits (`DictionaryEdit`) holds the team's own test data, so a credential there is only flagged, as in an examples file (`RevisedFile.SecretCheckOfTestData`, `SecretSuspected`): the change still leaves, the preview carries the flags (`TeamFolderChangePreview.Flags`, worded in the request's language by the entry point) and the pull request body ends with one warning per flag (`ITeamFolderWording.Flagged`); a key or token recognised by its shape still fails there. Every other edit, a value observed in traffic (`DictionaryAddition`) or learned (`MemoryPromotion`) and the threshold included, is checked strictly (`RevisedFile.SecretCheck`): any secret fails, a credential included, and so does any secret in the title and body.

A fourth edit, `DictionaryAddition` (a dictionary and a value, [dictionary values from traffic](../domain/event-model/traffic-dictionary-values/README.md), E4.7), adds a value observed in traffic as the last line of that dictionary of `.foundry/dictionaries/`; the entry point builds it only from the proposal Test design finds for the field and value the person promotes (`ListDictionaryProposals`, `ObservedValueNotFound` otherwise), so a value that is not proposed prepares no pull request; Team context revises the dictionary with the rules of a dictionary edit, and the no-secret check runs as for every team folder change.

A correction (`CorrectItem`) teaches the team memory once it is journaled and committed, through Team context's published `RememberCorrection`: the path and the value written, and the reviewer; a correction that teaches nothing is never refused for it.

### Contract corrections

`PreviewContractCorrection` and `OpenContractCorrectionPullRequest` (E1.9, E1.15, [contract correction](../domain/event-model/contract-correction/README.md)) carry the corrected version of an audited contract the way a team folder change is carried: no aggregate, no event, the pull request is the record. Both ask Contract governance for the `ContractCorrection` through its published `CorrectContract` and build the `RevisedFile` of its path from its current and revised text (same line differences, same branch `foundry/<stem>-<hash>`, same `BaseFile` expectation on the base). Refused with `ContractCorrectionEmpty` (HTTP 409) when no finding is corrected, since there is no line to change. The preview gives a SHA-256 digest of the corrected text together with the repository, branch and file path it targets, and the person opens the pull request with that digest (a request without one is refused with `PreviewDigestMissing`, HTTP 400): when the correction computed again no longer has it (the contract or its audit changed since the preview), `ContractCorrectionOutdated` (HTTP 409) refuses it before the forge is asked, so the pull request always holds the patch she read.

The pull request goes only to the primary source (E2.4): the repository and branch `main` the contract was read from, never a base the person picks. A contract read in Microcks is refused with `ContractNotInRepository` (HTTP 409): Foundry never writes to Microcks, its corrected text is downloaded from the preview instead. The repository is reached only when an administrator bound it to the team space (checked by Test design when it reads the contract) and the team space reaches it (`RepositoryAccess`, its settings and the administrator's binding, else `ForgeRepositoryNotFound` before the forge is asked). The title and body are written in the team space's pull request language with the words of the `IContractCorrectionWording` port: the title names the file; the body explains each correction finding by finding (line, rule message, rule and version, the new reference or the added response), then the findings left as they are with their reason, the compatibility of the corrected contract (`diff.classifier v1`, its verdict and suggested version, E1.14), and who asked for it. The preview carries that `ContractCompatibility`, asked of Contract governance through its published `ClassifyCompatibility` with the current and the corrected text ([contract compatibility](../domain/event-model/contract-compatibility/README.md)). The forge's refusals are those of `OpenTeamFolderPullRequest`, `TeamFolderOutdated` included (the base no longer holds the contract as Foundry read it).

### Contract updates to the traffic

`PreviewContractUpdate` and `OpenContractUpdatePullRequest` (E2.10, E2.13, [divergence follow-up](../domain/event-model/divergence-follow-up/README.md)) are a contract correction whose changes come from the traffic instead of an audit: they ask Contract governance for the `ContractCorrection` through its published `UpdateContractToTraffic`, then go through the very same `ContractCorrections` preparation, `ContractCorrectionPreview`, checks, digest, branch and forge as `PreviewContractCorrection` and `OpenContractCorrectionPullRequest`, with their refusals. Only the words differ: `IContractCorrectionWording.UpdateTitle` and `updateBody` name the file updated to its traffic and explain each change by its divergence rule.

### Contract from traffic

`PreviewTrafficContract` and `DownloadTrafficContract` (E2.4, E1.10, [contract from traffic](../domain/event-model/contract-from-traffic/README.md)) carry the OpenAPI document Test design consolidates from a flow without contract the way a contract correction is previewed. The preview asks Test design for the `ConsolidatedContract` through its published `ConsolidateTrafficContract`; both give `IDeliveryChecks` a `DeliveryCandidate` with no file, the document as its `SourceContract` (`<flow key>.openapi.yaml`) and a title naming that file, so Microsoft.OpenApi reads the document (`openapi-valid`) before anything leaves; the report is then `CheckReport.ReadingItsContract()`, whose no-secret check also reads the whole document with the rules of an examples file (a key or token fails, a credential is flagged), since Foundry wrote all of it. Only this delivery reads its contract whole: a contract correction reads only its pull request text for secrets, as before, the example tokens a person wrote in a contract being theirs. The preview answers the consolidation, the file name, the SHA-256 digest of the document, the `DeliveryVerdict` and the id of the proposed contract; when the document has an operation and no check blocks it, it keeps a `ProposedContract` under that digest unless one is already kept (see [Proposed contracts](#proposed-contracts)). The download reads that proposed contract back by team space and digest and checks it is the flow's; when none is kept it consolidates the flow once more only to tell an empty flow (`TrafficContractEmpty`, HTTP 409) from a preview never kept or outdated (`TrafficContractOutdated`, HTTP 409); it refuses with `DeliveryBlocked` (HTTP 409, P-I5) when a check fails; else it answers the file name and its YAML text. The pull request of a new contract is not offered: no repository path is known for an API that has no contract yet.

### Proposed contracts

Event model: [Proposed contracts](../domain/event-model/proposed-contracts/README.md). `ListProposedContracts` answers the proposed contracts of the caller's team space, the most recent first (then by id), each with its flow, when it was proposed, its number of operations, its state (`Pending`, `Accepted`, `Rejected`, the `Decision` enumeration) and, once decided, who decided and when. `RetrieveProposedContract` answers one whole to read it: its operations, their fields and types, and the document. `AcceptProposedContract` and `RejectProposedContract` (reason optional) find the contract or refuse `ProposedContractNotFound`, decide it, append the `ProposalItemDecided` to the decision journal, then save it: a decision the journal did not keep is never saved, as for `AcceptItem`. Endpoints: `GET /api/proposed-contracts`, `GET /api/proposed-contracts/{id}`, `POST /api/proposed-contracts/{id}/accept`, `POST /api/proposed-contracts/{id}/reject` (optional body `{ "reason": "…" }`), the reviewer read by `ProposalCaller`. The Overview of the team space lists them in its Proposed contracts zone, with Read, Accept and Reject.

### Workflows from Gherkin scenarios

Event model: [Workflows from Gherkin scenarios](../domain/event-model/scenario-workflows/README.md).

`PreviewScenarioWorkflowsUseCase` asks Test design for the workflows of the uploaded contract and feature files (`ComposeScenarioWorkflows`) and runs the checks of E1.10 on each built one as a `DeliveryCandidate` (`WorkflowDelivery`: its file `arazzo/<workflowId>.arazzo.yaml`, the uploaded contract as the candidate's contract, a title naming the file), with the SHA-256 of its document (`ContractCorrections.Digest`). `DownloadScenarioWorkflowUseCase` composes again from the same inputs and gives the file only when the scenario's document has the digest previewed (`ScenarioWorkflowOutdated` otherwise) and no check fails (`DeliveryBlocked`): nothing is kept between the two, the inputs travel with each request. The catalogue of E1.10 gains the format check `arazzo-1.1` (`DeliveryCheck.ARAZZO_VALID`, after `operation-keys`): `Foundry.Infrastructure.Checks.ArazzoSchemaCheck` reads each `*.arazzo.yaml` or `*.arazzo.yml` file (YAML, a key written twice refused) against the Arazzo JSON schema of the OpenAPI Initiative (`schema/arazzo-1.0-schema-2024-08-01.json`, as published, its version pattern opened to `1.0.x` and `1.1.x` when it is loaded), then checks that each `workflowId` and each `stepId` of a workflow is unique and that each `$steps.<id>.outputs.<name>` names an output of an earlier step; the APIExamples check no longer reports an Arazzo file as unrecognised. A proposal of examples has no Arazzo file: the check passes with nothing to read.

When a built workflow chains a link deduced from the `Location` header (`ScenarioWorkflows.DeducedLinks`, E3.4), `PreviewScenarioWorkflowsUseCase` asks Contract governance for the minimal patch that adds it to the uploaded contract (`ProposeContractLinks`, E3.7) and shows it as `ContractLinksPreview`: the contract's file name, the links proposed and refused, the line diff (`LineDifferences`) and the SHA-256 of the patched contract. `DownloadContractLinksUseCase` composes and patches again from the same inputs and gives the patched contract only when its digest is the one previewed (`ContractLinksOutdated` otherwise): the contract changes only after its preview, and only when the person commits the file; nothing is written by Foundry.

### Workflows from correlated traffic

Event model: [Workflows from correlated traffic](../domain/event-model/traffic-workflows/README.md).

`PreviewTrafficWorkflowsUseCase` asks Test design for the workflows of the uploaded contract and the correlation chosen (`ComposeTrafficWorkflows`) and runs the checks of E1.10 on each built one as a `DeliveryCandidate` (`WorkflowDelivery`, as for a scenario's), with the SHA-256 of its document. `DownloadTrafficWorkflowUseCase` composes again from the same inputs and gives the file only when the workflow of that id is built with the digest previewed (`ScenarioWorkflowOutdated` otherwise) and no check fails (`DeliveryBlocked`). Nothing is kept between the two; the links deduced from the `Location` header are proposed to the contract only from the workflows of scenarios.

### Published contract `Foundry.Application.Shared.Proposal`

The only part of the context other contexts call (CONTRIBUTING.md § Where code belongs, row « Contract used by another context »). Its Published Language is made of the command and records below, with plain fields and shared-kernel types (`TeamSpaceId`, `OperationKey`, `AlgorithmRef`) only. `SubmitProposal` maps them to the domain types inside this context.

| Operation | Consumer today | Inputs | Outputs |
| --- | --- | --- | --- |
| `CheckDelivery` (Query) | foundry-app (`PreviewDelivery` shows the same records); the pull request delivery (#22) and the CLI exit code (#31) | proposal identifier, `TeamSpaceId` | a `DeliveryVerdict`: deliverable (yes/no) and one `CheckVerdict` per check; `ProposalNotFound` when absent. Raises nothing |
| `SubmitProposal` | Test design (`GenerateExamples`, `GenerateExamplesFromScenarios`) | proposal identifier, `TeamSpaceId`, API name, API version, file-name stem, a list of `SubmittedFile`, a list of `ReviewItemDraft`, a list of `CoverageGapDraft` (empty when not given, story #12), a list of `SubmittedNotice` (empty when not given, story #10), a list of `ProposalNoteDraft` (empty when not given, story #55), the contract as an optional `SubmittedFile` (story #21; without it the OpenAPI and operation-key checks fail with `ContractMissing`) | none; `ProposalSubmitted` is raised |

| Published record | Kind | Fields | Mapped inside to |
| --- | --- | --- | --- |
| `SubmittedFile` | Value Object of the published contract | repository path (text), content (text) | `ProposedFile`; as the contract, `SourceContract` |
| `ReviewItemDraft` | Value Object of the published contract | operation (`OperationKey`), item name (text), technique (text), algorithm (`AlgorithmRef`, optional, story #12), values (list of `ValueDraft`, empty by default), notes (list of `NoteDraft`, empty by default), scenario (optional `ScenarioDraft`, story #18), severity (text `breaking` or `compatible`, optional, story #21), observed calls (count, optional: the calls a traffic candidate stands for, E2.16) | `ReviewItemKey` (operation, item name), `Provenance` (technique, algorithm, values, notes, scenario) and `Severity` of a new `ReviewItem`, `Decision` = `Pending` |
| `ScenarioDraft` | Value Object of the published contract | scenario reference (text), link origin (text: `tag`, `reference`, `pattern`) | `ScenarioProvenance` |
| `ValueDraft` | Value Object of the published contract | path (text), value (JSON text), origin (text) | `ValueProvenance` |
| `NoteDraft` | Value Object of the published contract | path (text), reason (text) | `ItemNote` |
| `CoverageGapDraft` | Value Object of the published contract | operation (`OperationKey`), field (text), technique (text), algorithm (`AlgorithmRef`, optional), reason (text) | a `CoverageGap` of the proposal's `CoverageReport` |
| `SubmittedNotice` | Value Object of the published contract | operation (`OperationKey`), reason (text) | `Notice`, shown in `ProposalReview.Notices`; the entry point picks its message from the reason |
| `ProposalNoteDraft` | Value Object of the published contract | reason (text), parameters (list of text) | `ProposalNote` |
| `DeliveryVerdict` | Read model of the published contract | deliverable (yes/no), checks (list of `CheckVerdict`) | from `CheckReport` |
| `CheckVerdict` | Read model of the published contract | check code (text: `api-examples-v1alpha1`), outcome (text: `passed`, `flagged`, `failed`), findings (list of `CheckIssue`) | from `CheckResult` |
| `CheckIssue` | Read model of the published contract | reason (text: `UnknownProperty`), file path (text), detail (text: `comment`) | from `CheckFinding` |

The proposal identifier, API name, API version and file-name stem map to `ProposalId` and `ProposalSubject`. A submission whose drafts repeat a key is refused with `DuplicateReviewItem` (P-I3).

Later stories that submit or read proposals (pre-delivery checks #21, team spaces #32, PR delivery) call the same contract. **Evolution rule:** additions only; a reader ignores what it does not know; no field changes meaning or is removed.

## Decision journal

Story #59 (E1.13, §11 Audit). `AcceptItem` and `RejectItem` take the `Reviewer` from the entry point and read the time from `IDecisionClock`; the aggregate decides the item (P-I3) and returns its `ProposalItemDecided`; the use case appends the event to the team space's `IDecisionJournalGateway`, then commits the proposal through `IUnitOfWork`: a decision the journal could not keep is never committed (§11 Audit). A refused decision appends nothing; an approved proposal refuses every decision (`ProposalAlreadyApproved`, P-I2).

`CorrectItem` (E5.1) follows the same path: the aggregate writes the `Correction` into the item's example through the `IExampleCorrector` and into its provenance, puts the item back to `Pending` (P-I8) and returns a `ProposalItemDecided` whose `Decision` is `Corrected` and whose reason names the path, the old value and the new one; the use case journals it, then commits. A value the schema of the contract refuses at that path is refused first, through the `IValueConformance`, with `CorrectedValueOutOfContract` and its `ConformanceFindings` (E5.5): nothing is written, nothing journaled. `ValidateEditedValue` asks the same gateway the same question without changing anything, keystroke by keystroke, so the editor of the Review screen shows the refusal before the person saves or accepts.

Both entry points take decisions through these same commands (E5.4): the Review screen of the web component `<microcks-foundry>` calls the HTTP endpoints of `Foundry.Api`, and `foundry review accept | correct | reject | approve` of `Foundry.Cli` calls the same endpoints of the shared Foundry instance with the person's bearer token, through the `FoundryInstance` adapter of `Foundry.Infrastructure`, so a decision taken from either is the same journal entry, under the same reviewer (ARCHITECTURE.md § Modules).

The journal is an append-only log, not an aggregate: it guards no invariant across changes, it only keeps what was decided. It is not rebuilt from the proposal and outlives it: a proposal is forgotten after the team space's retention, the journal never.

`ListDecisions` reads the journal of the caller's team space, filtered on a `ProposalId` when one is given, most recent first, into the `DecisionHistory` read model. Each `DecisionEntry` names its `Delivery`: the `ArchiveName` of its proposal once approved, read through `IProposalRepository`. It answers no entry, never `ProposalNotFound`, for a proposal without decision or one Foundry no longer holds: the absent-proposal convention covers queries on a proposal, this one reads the journal (§11 Audit: the journal invents nothing).

## Delivered examples journal

FR-104, NFR-02. Once the forge opened and pinned a pull request, `OpenPullRequest` asks the aggregate for `ExamplesOpened`: one `ExamplePullRequestOpened` per example the frozen snapshot delivers, with its API, its item key, its technique, the kinds of origin of its values (`ValueOrigins`, never a value) and its reviewer, the last person who accepted the item in the decision journal (`ItemReviewers`) or the team rule (« not reviewed »). The use case appends them to the team space's `IDeliveredExamplesJournalGateway`; a journal that cannot keep them is logged and the opening stands, as for the decision journal.

`FollowOpenedPullRequests` reads each team space's `ExampleDeliveries`, asks the forge for each pull request still open (`IPullRequestMergesGateway.StatusOf`, by its pinned number) and appends a `PullRequestSettled` when the forge says merged or closed; any other answer leaves it open for the next round, a forge that fails is logged and the others are followed. `PullRequestState.Delivers()` is the one definition of « delivered »: merged only. `ListDeliveredExamples` answers the caller's team space, most recent opening first.

The journal is an append-only log, not an aggregate, like the decision journal: it outlives the proposals, the purge never reads it, and a new pull request of the same example adds an entry.

## Repository

| Interface | Layer and namespace | For | Implementation in this story |
| --- | --- | --- | --- |
| `IProposalRepository` | Domain, `Foundry.Domain.Proposal` (it returns the aggregate whose invariants it guards) | load a `Proposal` by `ProposalId` within a `TeamSpaceId`; save it; every proposal of a team space | `Foundry.Infrastructure.Proposal.FileProposalStore` (EP-008-S06, §11 Scalability): one JSON document per proposal, `<foundry.decisions.directory>/<team space>/proposals/<SHA-256 of its id>.json`, holding what `Proposal.RecordTo` tells (`IProposalRecording`: identity, delivery as corrected, edited text, approved snapshot, items with their decisions, notes, notices) and the time it was first saved; rebuilt by a `ProposalRecall`. Each load reads the file and rebuilds a proposal of its own, remembering the digest of what it read; under the lock of `proposals.lock`, shared by every replica, a save refuses with `ProposalChangedMeanwhile` (HTTP 409) a proposal whose file changed or was forgotten since it was loaded, then writes the next document beside the former and moves it in place. A document it cannot read is skipped with a warning. **Evolution rule:** additions only. The CLI keeps `InMemoryProposalStore`: its run is one process. |
| `IProposedContractRepository` | Domain, `Foundry.Domain.Proposal` | load a `ProposedContract` by `ProposedContractId` within a `TeamSpaceId`; save it; every proposed contract of a team space | `Foundry.Infrastructure.Proposal.FileProposedContractStore` (FR-107): one JSON document per proposed contract, `<foundry.decisions.directory>/<team space>/proposed-contracts/<id>.json` (the id must be a SHA-256 digest), holding what `ProposedContract.RecordTo` tells (`IProposedContractRecording`: identity, content, timeline). Like `FileProposalStore`: written beside the former then moved in place under the lock of the document's `.lock` file, shared by every replica; a new contract is written only when no document holds its id (never overwritten); a loaded contract whose document changed since is refused with `ProposalChangedMeanwhile` (HTTP 409); a link is never followed; a document it cannot read is skipped and reported. No purge: it does not implement `IKeptProposalsGateway`, a proposed contract is kept without limit. It holds structure only, never a value of the traffic (NFR-02). `InMemoryProposedContractStore` serves the Gherkin scenarios. **Evolution rule:** additions only. |

One handler changes one proposal and persists it through the `IUnitOfWork` port in one transaction (CONTRIBUTING.md § Where code belongs, row « Use case (command or query) »); its implementation saves through the `IProposalRepository`, one file per proposal.

`IKeptProposalsGateway` (Application, `Foundry.Application.Proposal`, implemented by `FileProposalStore`) answers « which team spaces hold proposals? » and forgets those of a team space submitted before a time. `ForgetExpiredProposals` (Command, `Foundry.Application.Proposal`, EP-008-S06 AC-03, H3) reads each team space's `traffic.retentionDays` (`ITeamTrafficSettingsGateway`, 7 days by default, since a proposal holds values read from traffic) for its oldest kept submission and forgets the older proposals; `Foundry.Api.Proposals.ExpiredProposalsPurge` runs it every `foundry.proposals.purge-interval` (ten minutes). The journal keeps their decisions (§11 Audit), and the delivered examples journal their examples (FR-104). `Foundry.Api.Proposals.OpenedPullRequestsFollowUp` runs `FollowOpenedPullRequests` the same way, every `foundry.proposals.follow-up-interval` (ten minutes).

## Gateway

| Gateway | Layer and namespace | Asks | Implementation |
| --- | --- | --- | --- |
| `IArchiveWriterGateway` | Application, `Foundry.Application.Proposal` | « Pack these files into one archive. » Returns its content | `Foundry.Infrastructure.Archive.ZipArchiveWriter`: ZIP with fixed entry timestamps and entries in the given order, so the same snapshot gives the same bytes (CONTRIBUTING.md § Domain changes). |
| `IDecisionJournalGateway` | Application, `Foundry.Application.Proposal` (a read-oriented append-only log, no aggregate) | « Keep this decision in the team space's journal » and « Which decisions does the journal of this team space hold, for this proposal or all? » | `Foundry.Infrastructure.Proposal.FileDecisionJournal` (story #59): one JSON-lines file per team space, `<team space>/decisions.jsonl`, under the directory set by `foundry.decisions.directory`, appended under an exclusive file lock and read under a shared one, so replicas sharing the directory never interleave lines; it survives a restart. A line it cannot read (torn, or a decision it does not know) is skipped with a warning, unknown fields are ignored. **Evolution rule:** additions only. |
| `IDeliveredExamplesJournalGateway` | Application, `Foundry.Application.Proposal` (a read-oriented append-only log, no aggregate) | « Keep the examples of this opened pull request », « Keep how this pull request settled, unless it already did », « What does this team space's journal hold? » and « Which team spaces hold one? » | `Foundry.Infrastructure.Proposal.FileDeliveredExamplesJournal` (FR-104): one JSON-lines file per team space, `<team space>/delivered-examples.jsonl`, beside the decision journal under `foundry.decisions.directory`, appended under an exclusive file lock and read under a shared one; a settlement is read and appended under the same lock, once per pull request whatever the replica. A line it cannot read is skipped with a warning; it holds names and kinds of origin, never a value (NFR-02). |
| `IDecisionClock` | Application, `Foundry.Application.Proposal` | « What time is it? » Returns an instant | `Foundry.Infrastructure.Proposals.SystemDecisionClock`: the system clock in UTC. Tests give a fixed time. |
| `ITeamAcceptanceRules` | Application, `Foundry.Application.Proposal` | « Which rule does this team space write for automatic acceptance? » Returns an `AcceptanceSetting`: whether the team allows it and its `ReviewThreshold`; its `rule()` is the optional `AcceptanceRule`, none when the team does not allow it or its threshold is not valid (deny by default) | `Foundry.Api` wires it to Team context's published `RetrieveAutomaticAcceptance`; `RetrieveProposal` and the decision journal's endpoint read it too, to show whether the rule is on (E4.3). **Evolution rule:** additions only. |
| `IConfidenceThresholds` | Application, `Foundry.Application.Proposal` | « Under which confidence score is an item of this team space below its threshold? » Returns a `ReviewThreshold` for a `TeamSpaceId`: the threshold as a decimal and whether the team wrote it validly | `Foundry.Api` wires it to Team context's published `RetrieveConfidenceThreshold`: the key `confidenceThreshold` of the team space's `.foundry/config.yaml`, 0.80 when absent (valid), 0.80 and not valid when written wrongly or when the file cannot be read (E4.3, E5.3). `RetrieveProposal` and `SummarizeOpenProposals` both read it. An automatic decision never relies on a threshold that is not valid. **Evolution rule:** additions only. |
| `IPullRequestLanguagesGateway` | Application, `Foundry.Application.Proposal` | « In which language does this team space write its pull requests? » Returns a `Language` (shared kernel) for a `TeamSpaceId` | `Foundry.Infrastructure.Proposal.TeamFolderPullRequestLanguages` (story #32, replacing story #30's single `foundry.pull-request.language` property): the `prLanguage` key of the team space's `.foundry/config.yaml` (PRD §10), read through Team context's `ITeamFolderGateway` gateway and translated into `Language`; English when the key is absent. **Evolution rule:** additions only; the question and its answer keep their meaning. |
| `IExampleCorrector` | Domain, `Foundry.Domain.Proposal` (given to `correct`) | « Write this correction into the example of this item. » Takes the `ProposedFiles`, the `ReviewItemKey` and the `Correction`; answers the files | `Foundry.Infrastructure.ExampleCorrection.YamlExampleCorrector`: sets the value at the path (`request.body.price`, `response.body[0].name`) under `operations.<operation>.<item name>` of the APIExamples file that holds the item, the value written as the YAML of its JSON (text when it is not wholly JSON); a member the example lacks is added with the objects leading to it, a path through a value without members or past the end of a list is refused (`CorrectedPathNotWritable`, 422). The edited file is emitted again from its YAML node tree after its opening comment lines; any other file is returned as it is. |
| `IValueConformance` | Domain, `Foundry.Domain.Proposal` (given to `judge` and, through `ExampleEditing`, to `correct`) | « What does the contract say of this value at this path of this item's example? » Takes the `ProposedDelivery` (the files and the contract), the `ReviewItemKey` and the `ValueEdit`; answers the `ConformanceFindings` | `Foundry.Infrastructure.Checks.ContractValueConformance` (E5.5): the contract read as the contract reader reads it, behind `ContractGuard` (a reference that leaves the document is never followed: the value is refused as `ExternalReference`); the schema of the value's root, read from the operation of the item (`request.body.…` its request body, `response.body.…` the response of the example's status, else its range, else `default`, `request.parameters.<name>` that parameter of the operation or its path), written as JSON Schema 2020-12 with the contract's component schemas as `$defs` and checked with JsonSchema.Net, `format` included; the value, read as JSON (text when it is not wholly JSON) as `YamlExampleCorrector` writes it, is put in its root in the item's example, and only what the validator finds at the value or under it counts. An emptied value is `RequiredField` when the schema requires it, else `EmptyValue` (removing a value is no correction). Without contract, or at a path the schema does not describe, a value that is not empty conforms: no rule to hold it against. |
| `IDeliveryChecks` | Domain, `Foundry.Domain.Proposal` (given to `approve`) | « Which checks of E1.10 does this candidate pass? » Takes a `DeliveryCandidate`, answers a `CheckReport` (one result per check) | `Foundry.Infrastructure.Checks.ParsedDeliveryChecks` (story #21): the contract through Microsoft.OpenApi (`openapi-valid`, its operations for `operation-keys`), each `*.examples.yaml`, `*.examples.yml`, `*.ai-examples.yaml` and `*.ai-examples.yml` file against the APIExamples `v1alpha1` JSON schema of Microcks with its root closed (networknt json-schema-validator); an empty file, a root that is not a mapping, a duplicate key and any other delivered file fail closed (`SchemaViolation`, `UnrecognisedFile`); then `DeliveryCandidate` adds the domain's `ContentChecks`. Consumers: `ApproveProposal`, `PreviewDelivery` and the published `CheckDelivery`; the pull request delivery (#22) and the CLI exit code (#31) read the checks through `CheckDelivery`, never through the gateway's domain types. **Evolution rule:** additions only: a new check is a new `DeliveryCheck` at the end of the catalogue; a reader ignores the checks it does not know; a result never changes meaning. |
| `ITeamFolderWording` | Application, `Foundry.Application.Proposal` | « In this language, what is the title of a change of this file, and the body naming its author and its added and removed lines? » | `Foundry.Infrastructure.Messages.MessagesTeamFolderWording`: the message files of `Foundry.Api` (keys `pr.teamFolder.title`, `pr.teamFolder.body`). |
| `IPullRequestForgeGateway` | Application, `Foundry.Application.Proposal` | « Open this pull request: these files in one commit on a new branch from this base, with this title and body. » Takes a `PullRequestDelivery`; (its branches and a `PullRequestChange`: the files and the title and body) answers an `OpenedPullRequest` (address, branch, and its `PullRequestPin` when the forge named its number: that number and the commit Foundry pushed). Refuses with `ForgePermissionMissing` (the permission named as the forge names it, before anything is written), `ForgeRulesRefused` (the repository's rules refuse the branch), `ForgeRepositoryNotFound` (repository not reached or base branch absent), `PullRequestBranchExists`, `PullRequestRefused` (the forge does not open it for a reason of its own), `TeamFolderOutdated` (a file the delivery expects at the base is not there as expected, before anything is written), `ForgeUnavailable` | `Foundry.Infrastructure.GitHub.GitHubPullRequests`: as the GitHub App, it finds the repository's installation and takes an installation token limited to that repository; it reads the token's granted permissions and refuses without `contents:write` or `pull_requests:write`, so nothing is written; then the Git Data API: the base branch's head (`GET git/ref/heads/{base}`) and its tree; each expected file walked tree by tree (`GET git/trees/{sha}`), its blob compared with the expected one; one tree holding every file with its content (`POST git/trees`), one commit whose message is the title (`POST git/commits`), the branch (`POST git/refs`; a 422 « Reference already exists » → `PullRequestBranchExists`, a 422 naming the repository's rules → `ForgeRulesRefused`), then the pull request (`POST pulls`); a pull request GitHub does not open has its branch deleted (`DELETE git/refs/heads/{branch}`). The installation's permissions are read before any token is asked for, and the token is limited to `contents:write` and `pull_requests:write`; a repository of another forge is not reached. Same URL, HTTPS, timeout and key rules as `GitHubContracts` ([design.md](design.md) § Gateways). Proven against GitHub simulated by a real Microcks in a container (§11 Tests). `Foundry.Infrastructure.AzureDevOps.AzureDevOpsPullRequests`: refuses first, with nothing sent, a body over Azure DevOps' 4,000 characters (`PullRequestBodyTooLong`); every exchange with `X-TFS-FedAuthRedirect: Suppress`, and a token refused (401, 403, or the sign-in page 203) → `ForgePermissionMissing` « Code (Read & Write) »; then the repository (`GET …/git/repositories/{repository}`: its id, project id and web address; 404 → `ForgeRepositoryNotFound`); the rights of Foundry's identity on it (`POST {organization}/_apis/security/permissionevaluationbatch`, namespace Git Repositories, token `repoV2/{project id}/{repository id}`, « Create branch » and « Contribute to pull requests »; one false → `ForgePermissionMissing` « Code (Read & Write) », nothing written; 401/403, a token outside that scope, leaves the question to the writes); the base branch's head (`GET …/refs?filter=heads/…`, exact name; absent base → `ForgeRepositoryNotFound`); each expected file's `objectId` at the base commit (`GET …/items`; 404 or another blob → `TeamFolderOutdated`, before any other call); the absence of the proposal's branch (existing branch → `PullRequestBranchExists`); for each file whether the base commit holds it (`add` or `edit`); the branch created at the base commit, from no commit (`POST …/refs`; `success` false with `staleOldObjectId` → `PullRequestBranchExists`, `rejectedByPolicy` → `ForgeRulesRefused`, a permission status or 401/403 → `ForgePermissionMissing`); one push moving it from the base commit to one commit of every file whose message is the title (`POST …/pushes`; TF401028 → `PullRequestBranchExists`, TF402455 → `ForgeRulesRefused`; the branch then deleted from the base commit); then the pull request (`POST …/pullrequests`: source, target, title, description; TF401179, TF401398 → `PullRequestRefused`), its address `{web address}/pullrequest/{id}`; a pull request Azure DevOps does not open has its branch deleted (`POST …/refs`, from the pushed commit to none), and a deletion it refuses (`success` false) is logged without the token. Never a forced reference. Same URL, HTTPS, timeout and token rules as `AzureDevOpsContracts`. **Evolution rule:** additions only. |
| `IPullRequestMergesGateway` | Application, `Foundry.Application.Proposal` | « What does the forge say of the pull request of this number? Merge it, expecting the commit Foundry pushed. » Answers a `ForgePullRequestStatus` (its number and head commit as the forge names them, `Ready`, `Waiting`, `Blocked`, `Closed`, `Merged` or `Retargeted` (its base no longer the branch Foundry opened it on), the forge's words or the merge commit) and a `ForgeMergeResult` (`Merged` with the merge commit, `Moved` when the head is another commit, `Refused` with the forge's words, `Pending` when the forge completes it later); never asks to bypass a protection | `Foundry.Infrastructure.GitHub.GitHubPullRequestMerges`: as the GitHub App with the token of `IPullRequestForgeGateway`, the pull request of that number (`GET pulls/{number}`: open, its `mergeable_state` `clean` or `has_hooks` is ready, `dirty` blocked, anything else waiting; closed, merged with its `merge_commit_sha` or closed), the merge with `sha` = the pinned commit (`PUT pulls/{number}/merge`: 409 moved, 405 or 422 refused, 403 the permission), then the merged branch deleted (`DELETE git/refs/heads/{branch}`, a refusal logged). `Foundry.Infrastructure.AzureDevOps.AzureDevOpsPullRequestMerges`: the pull request of that id (`GET …/pullrequests/{id}`: `completed` merged with its `lastMergeCommit`, `abandoned` closed; active, its `mergeStatus` `conflicts`, `rejectedByPolicy`, `failure` blocked, `succeeded` ready once every enabled blocking policy evaluation is `approved`, `GET {project}/_apis/policy/evaluations`), the completion with `lastMergeSourceCommit` = the pinned commit, `bypassPolicy` false and the source branch deleted (`PATCH …/pullrequests/{id}`: merged only when answered `completed` with its merge commit, pending while still active; 409 moved, another refusal refused). `IPullRequestForgeGateway` answers the pin: the number or id the forge gave the pull request and the commit Foundry pushed. Proven against both forges simulated by a real Microcks. **Evolution rule:** additions only. |
| `IAutomaticMerges` | Application, `Foundry.Application.Proposal` | the automatic merges of the instance, by proposal, and the awaiting ones | `Foundry.Infrastructure.Proposals.InMemoryAutomaticMerges`, as the proposals are kept |

## Components

```mermaid
flowchart LR
  SubmitProposal[SubmitProposal: Command] --> Proposal[Proposal: Aggregate Root]
  SubmitProposal --> SubmittedFile[SubmittedFile: Value Object]
  SubmitProposal --> ReviewItemDraft[ReviewItemDraft: Value Object]
  SubmitProposal --> SubmittedNotice[SubmittedNotice: Value Object]
  Proposal --> Notice[Notice: Value Object]
  AcceptItem[AcceptItem: Command] --> Proposal
  RejectItem[RejectItem: Command] --> Proposal
  AcceptItem --> DecisionClock[DecisionClock: Gateway]
  RejectItem --> DecisionClock
  AcceptItem --> DecisionJournal[DecisionJournal: Gateway]
  RejectItem --> DecisionJournal
  RejectItem --> ProposalRepository
  ListDecisions[ListDecisions: Query] --> DecisionJournal
  PreviewTrafficContract[PreviewTrafficContract: Query] --> ProposedContractRepository[ProposedContractRepository: Repository]
  PreviewTrafficContract --> ProposedContractDraft[ProposedContractDraft: Value Object]
  DownloadTrafficContract[DownloadTrafficContract: Query] --> ProposedContractRepository
  ListProposedContracts[ListProposedContracts: Query] --> ProposedContractRepository
  RetrieveProposedContract[RetrieveProposedContract: Query] --> ProposedContractRepository
  AcceptProposedContract[AcceptProposedContract: Command] --> ProposedContractRepository
  RejectProposedContract[RejectProposedContract: Command] --> ProposedContractRepository
  AcceptProposedContract --> DecisionJournal
  RejectProposedContract --> DecisionJournal
  ProposedContractRepository --> ProposedContract[ProposedContract: Aggregate Root]
  ProposedContract --> ContractReview[ContractReview: Entity]
  ContractReview --> ContractStructure[ContractStructure: Value Object]
  ContractReview --> ReviewTimeline[ReviewTimeline: Value Object]
  ProposedContract --> ProposalItemDecided
  ListDecisions --> ProposalRepository
  ListDecisions --> DecisionHistory[DecisionHistory: Read Model]
  Proposal --> ProposalItemDecided[ProposalItemDecided: Domain Event]
  ProposalItemDecided --> DecidedItem[DecidedItem: Value Object]
  ProposalItemDecided --> Ruling[Ruling: Value Object]
  Ruling --> Verdict[Verdict: Value Object]
  Ruling --> DecisionStamp[DecisionStamp: Value Object]
  Verdict --> DecisionReason[DecisionReason: Value Object]
  DecisionStamp --> Reviewer[Reviewer: Value Object]
  ApproveProposal[ApproveProposal: Command] --> Proposal
  ApproveProposal --> RejectionFilter[RejectionFilter: Gateway]
  RetrieveProposal[RetrieveProposal: Query] --> ProposalRepository[ProposalRepository: Repository]
  DownloadExamplesArchive[DownloadExamplesArchive: Query] --> ProposalRepository
  DownloadExamplesArchive --> ArchiveWriter[ArchiveWriter: Gateway]
  DownloadExamplesArchive --> ArchiveName[ArchiveName: Value Object]
  PreparePullRequestDescription[PreparePullRequestDescription: Query] --> ProposalRepository
  PreparePullRequestDescription --> PullRequestLanguages[PullRequestLanguages: Gateway]
  PreparePullRequestDescription --> PullRequestDescription[PullRequestDescription: Read Model]
  EditPullRequestDescription[EditPullRequestDescription: Command] --> Proposal
  EditPullRequestDescription --> ProposalRepository
  PreviewDelivery[PreviewDelivery: Query] --> ProposalRepository
  PreviewDelivery --> DeliveryGate[DeliveryGate: Application Service]
  DeliveryGate --> DeliveryChecks[DeliveryChecks: Gateway]
  DeliveryGate --> PullRequestDescriptions[PullRequestDescriptions: Application Service]
  PreviewDelivery --> DeliveryPreview[DeliveryPreview: Read Model]
  CheckDelivery[CheckDelivery: Query] --> ProposalRepository
  CheckDelivery --> DeliveryGate
  ReportOperationCoverage[ReportOperationCoverage: Query] --> ProposalRepository
  ReportOperationCoverage --> OperationCoverageReport[OperationCoverageReport: Read Model]
  ReportValueNotes[ReportValueNotes: Query] --> ProposalRepository
  ReportValueNotes --> ValueNotesReport[ValueNotesReport: Read Model]
  RetrieveSourceContract[RetrieveSourceContract: Query] --> ProposalRepository
  ReportScenarioTraces[ReportScenarioTraces: Query] --> ProposalRepository
  ReportScenarioTraces --> ScenarioTraceReport[ScenarioTraceReport: Read Model]
  ExportDelivery[ExportDelivery: Query] --> DeliveryGate
  ExportDelivery --> ArchiveWriter
  ExportDelivery --> DeliveryExport[DeliveryExport: Read Model]
  CheckDelivery --> DeliveryVerdict[DeliveryVerdict: Read Model]
  OpenPullRequest[OpenPullRequest: Command] --> ProposalRepository
  OpenPullRequest --> DeliveryGate
  OpenPullRequest --> PullRequestForge[PullRequestForge: Gateway]
  OpenPullRequest --> DeliveredExamplesJournal[DeliveredExamplesJournal: Gateway]
  Proposal --> ExamplePullRequestOpened[ExamplePullRequestOpened: Domain Event]
  ExamplePullRequestOpened --> DeliveredExample[DeliveredExample: Value Object]
  DeliveredExample --> ValueOrigins[ValueOrigins: Value Object]
  FollowOpenedPullRequests[FollowOpenedPullRequests: Command] --> DeliveredExamplesJournal
  FollowOpenedPullRequests --> PullRequestMerges[PullRequestMerges: Gateway]
  FollowOpenedPullRequests --> PullRequestSettled[PullRequestSettled: Domain Event]
  PullRequestSettled --> PullRequestState[PullRequestState: Value Object]
  ListDeliveredExamples[ListDeliveredExamples: Query] --> DeliveredExamplesJournal
  DeliveredExamplesJournal --> ExampleDeliveries[ExampleDeliveries: Value Object]
  ListDeliveredExamples --> DeliveredExamplesViewModel[DeliveredExamplesViewModel: Read Model]
  PullRequestForge --> PullRequestDelivery[PullRequestDelivery: Value Object]
  PullRequestDelivery --> ApprovedSnapshot
  PullRequestForge --> OpenedPullRequest[OpenedPullRequest: Read Model]
  ApproveProposal --> DeliveryGate
  DeliveryChecks --> CheckReport[CheckReport: Value Object]
  CheckReport --> CheckResult[CheckResult: Value Object]
  CheckResult --> CheckFinding[CheckFinding: Value Object]
  Proposal --> DeliveryDraft[DeliveryDraft: Value Object]
  DeliveryDraft --> DeliveryCandidate[DeliveryCandidate: Value Object]
  DeliveryCandidate --> DeliveryContent[DeliveryContent: Value Object]
  DeliveryDraft --> PullRequestText[PullRequestText: Value Object]
  DeliveryCandidate --> SourceContract[SourceContract: Value Object]
  DeliveryCandidate --> ContentChecks[ContentChecks: Domain Service]
  ReviewItem --> ProposedChange[ProposedChange: Value Object]
  ProposedChange --> Severity[Severity: Value Object]
  Proposal --> PullRequestDescriptionEdited[PullRequestDescriptionEdited: Domain Event]
  PullRequestLanguages --> Language[Language: Value Object]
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
  Provenance --> ValueProvenance[ValueProvenance: Value Object]
  Provenance --> ItemNote[ItemNote: Value Object]
  Proposal --> ProposalNote[ProposalNote: Value Object]
  SubmitProposal --> ProposalNoteDraft[ProposalNoteDraft: Value Object]
  Provenance --> ScenarioProvenance[ScenarioProvenance: Value Object]
  SubmitProposal --> CoverageGapDraft[CoverageGapDraft: Value Object]
  Proposal --> CoverageReport[CoverageReport: Value Object]
  CoverageReport --> CoverageGap[CoverageGap: Value Object]
  ReviewItem --> Decision[Decision: Value Object]
  Proposal --> ProposalSubmitted[ProposalSubmitted: Domain Event]
  Proposal --> ProposalApproved[ProposalApproved: Domain Event]
  RetrieveProposal --> ProposalReview[ProposalReview: Read Model]
  DownloadExamplesArchive --> ExamplesArchive[ExamplesArchive: Read Model]
```
