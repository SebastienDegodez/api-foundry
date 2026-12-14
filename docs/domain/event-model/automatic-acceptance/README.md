# Automatic acceptance

A team that writes the rule lets Foundry accept on its own the examples whose confidence score reaches its threshold, so that its members review only the doubtful ones (E4.3). Foundry never decides alone without that explicit rule (E1.13): it is off by default, every automatic acceptance is journaled in the name of the rule, and any member cancels one (§11 Audit). An automatic acceptance decides an item of a proposal, as a person's acceptance does; it writes nothing to a repository: the proposal still leaves only through the approval and the checks of E1.10, by the ZIP or the pull request a person opens (principle 1).

Contexts: [Proposal and decision](../proposal.md), [Team context](../teamcontext.md). Tactical design: [proposal.md](../../../architecture/proposal.md) § Automatic acceptance, [teamcontext.md](../../../architecture/teamcontext.md) § Published contract. PRD: E4.3, E1.13, E1.10, §11 Audit, §11 Isolation, §19 Revue des exemples (zone 1), Vue d'ensemble (zone 9).

```mermaid
timeline
  title Automatic acceptance
  section Command
    AcceptAutomatically : after each submission, applies the team rule
    CancelAutomaticAcceptance : a person cancels one automatic acceptance
  section Event
    ProposalItemDecided : AutomaticallyAccepted, by the team rule
    ProposalItemDecided : AcceptanceCancelled, by the person
  section Read Model
    ProposalReview : AutomaticAcceptance on or off, items AutomaticallyAccepted
    CancelledAcceptance : the withdrawal proposal, once the proposal was approved
```

## The team rule

`.foundry/config.yaml` of the team space (PRD §10):

```yaml
confidenceThreshold: 0.90
autoAccept: true
```

- **Deny by default.** Only `autoAccept: true` allows it, read on the last top-level `autoAccept` line of a single YAML document; an absent key, any other value (`yes`, `"true"`, `on`), a later `autoAccept: false`, a second document (a `---` or `...` after the first content) and a `config.yaml` that cannot be read allow nothing.
- **An explicit threshold.** The rule needs a `confidenceThreshold` line: without one, nothing is accepted at the default threshold.
- **A valid threshold.** The rule holds the threshold of [confidence score](../confidence-score/README.md); while that threshold is invalid (`ThresholdInvalid` = yes) nothing is accepted automatically, whatever `autoAccept` says.
- **What is accepted.** A pending item whose `Score` is present and not below the threshold (its exact mean weight), whose values hold no share `ai`, `ai-skill`, `masked` or `unknown`, and that carries no note (`MaskedValueToComplete`, `ObservedTemplate`, `NoRequiredField`, `OutsideContract`): an item an AI touched, or whose producer reported something, is for a person.
- **Only what may leave.** The rule runs only when the checks of E1.10 find nothing on what the proposal would let out (no check failed nor flagged, so never with a secret), read under the proposal's lock with the acceptance: otherwise every item waits for a person.
- **Never fails a generation.** Whatever the rule cannot do (the journal refuses a write, the configuration cannot be read) leaves the items it did not accept pending and is logged; the submission stands.
- **When.** Right after a submission: when a generation ends, whatever its entry point (Review screen, Microcks, repository, traffic). A pipeline generation of the CLI (E1.6) decides nothing.

## Accept automatically after a submission

Trigger: a generation ends with a submitted proposal.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalSubmitted` | see [Submit a proposal](../proposal-review/README.md#submit-a-proposal) |
| Trigger | Command | `AcceptAutomatically` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Reads | Port (Proposal and decision) | `ITeamAcceptanceRules.OfAsync` | `TeamSpaceId` → `AcceptanceSetting (Allowed: yes/no, Threshold: ReviewThreshold, MergeAllowed: yes/no)` |
| Reads | Gateway | `IDeliverySources` | the `CheckReport` of what would leave now, through the static `DeliveryGate` |
| State change | Domain Event | `ProposalItemDecided` | one per accepted item: `Decision` = `AutomaticallyAccepted`, `Reviewer` = `team rule`, `Reason` = its score and the threshold (`0.95 ≥ 0.90`), `DecidedAt` from `IDecisionClock` |
| Outcome | Read Model | `ProposalReview` | `AutomaticAcceptance: yes/no`, `Items[].Decision` = `AutomaticallyAccepted` |

Production answers `ITeamAcceptanceRules` with the adapter `TeamContextAcceptanceRules` over Team context's published `ITeamSpaceAutomaticRules` (`Foundry.Infrastructure`, `ProposalServices`): the team's `config.yaml` is read again on every question, deny by default.

Each acceptance is appended to the journal before its item changes, then the proposal is committed (E1.13): an acceptance the journal could not keep leaves its item, and the ones after it, pending. An automatically accepted item counts as decided for the approval (P-I1); a person may still reject, correct or accept it until the approval.

Observed: `ProposalReview.AutomaticAcceptance`; each item's `Decision`; the journal's entries `Reviewer` = `team rule`, `Decision` = `automatically_accepted`, `Reason`, `DecidedAt`; no entry for a team without the rule, with an invalid threshold, or when a check fails.

## Cancel an automatic acceptance

Trigger: a member of the team space cancels the automatic acceptance of one item, from the Review screen.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalItemDecided` | `Decision` = `AutomaticallyAccepted`, the item not yet withdrawn |
| Trigger | Command | `CancelAutomaticAcceptance` | `ProposalId`, `TeamSpaceId`, `Item: ReviewItemKey`, `Reviewer: Reviewer`, `Withdrawal: ProposalId` (given by the entry point) |
| State change | Domain Event | `ProposalItemDecided` | `Decision` = `AcceptanceCancelled`, `Reviewer` = the person, `Reason` = the withdrawal proposal once approved, empty before |
| State change | Domain Event | `ProposalSubmitted` | the withdrawal proposal, only when the proposal was approved |
| Outcome | Query | `RetrieveWithdrawal`, read back by the entry point after the command | `Withdrawal: ProposalId?` (nothing when no withdrawal was committed) |

Rules:

- **Before the approval** the item awaits a person again (`Pending`): nothing has left, nothing is to withdraw.
- **After the approval** the approved snapshot is frozen (P-I2): Foundry proposes the withdrawal instead, a new proposal holding the snapshot's files without the example of that item (through the `IRejectionFilter`), designed from the same contract, with the note `AutomaticAcceptanceWithdrawn` (operation, item, proposal). It has no item to decide: a person opens its pull request like any other ([Pull request delivery](../pull-request-delivery/README.md)), through the same checks; nothing is written to the repository by the cancellation itself.
- **After the approval** the item reads `Withdrawn`, set with the cancellation under the proposal's lock: one cancellation per automatic acceptance, a second one is refused, even when two arrive at once.
- **Each withdrawal leaves out every acceptance withdrawn so far**, not only its own: merging the withdrawals in any order never brings an example back.
- The cancellation is journaled before the item changes: one the journal could not keep changes nothing.

Refusals (none changes anything nor journals anything): `ProposalNotFound` (P-I4), `ReviewItemNotFound` (P-I3), `AutomaticAcceptanceNotFound`: the item is not automatically accepted, or its acceptance is already cancelled (HTTP 409).

Observed: the item's `Decision` (`Pending` before approval, `Withdrawn` after); the journal's entry `acceptance_cancelled` with the person; after approval, the withdrawal proposal's files without the example and its note.

## Read the rule and the journal

The Review screen shows in zone 1 « auto-accept on · from 0.90 », « auto-accept off », or « auto-accept paused » while the threshold is invalid; an automatically accepted item reads « Accepted by team rule » with a **Cancel** button. The overview's decision log (zone 9) names the rule as the author of each automatic acceptance and ends with « Team rule auto-accepted N examples », « off for this space » when the team does not allow it. `foundry review list` prints the item's decision « accepted by team rule ».

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Accept automatically after a submission | #91 AC-01 (accepted without a person, journaled in the name of the rule, FR-403, NFR-006), AC-02 (never an AI example, never without the rule, FR-403) (E4.3, E1.13) |
| Cancel an automatic acceptance | #91 AC-03 (a withdrawal proposed, the journal records it, FR-403, NFR-006) (E4.3, §11 Audit) |
| Read the rule and the journal | #91 AC-01, AC-03 (E4.3, §19 Revue zone 1, Vue d'ensemble zone 9) |
