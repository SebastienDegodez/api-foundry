# Automatic merge

A team that lets the rule of [automatic acceptance](../automatic-acceptance/README.md) accept its examples may also let Foundry merge, on the forge, the pull request Foundry opened for them, when nothing in it needed a person (E4.3, « fusionner automatiquement »). Foundry never merges without that second explicit rule (E1.13): it is off by default, it needs automatic acceptance on with a valid threshold, it merges only a pull request Foundry opened onto a repository an administrator bound to that team, it never bypasses what the forge protects (required checks, required reviews, branch rules), and every merge, or every reason it gave up, is journaled in the name of the rule (§11 Audit). A merged example is cancelled as any automatic acceptance after approval: a withdrawal proposal, never a revert pushed by Foundry.

Contexts: [Proposal and decision](../proposal.md), [Team context](../teamcontext.md). Tactical design: [proposal.md](../../../architecture/proposal.md) § Automatic merge, [teamcontext.md](../../../architecture/teamcontext.md) § Published contract. PRD: E4.3, E1.13, E1.5, E1.10, §11 Audit, §11 Isolation, §19 Revue des exemples (zone 1), Vue d'ensemble (zone 9).

```mermaid
timeline
  title Automatic merge
  section Command
    ScheduleAutomaticMerge : when Foundry opens the pull request of a proposal the rule accepted whole
    MergeAutomatically : right after, then on each retry while the forge is not ready
  section Event
    ProposalItemDecided : AutomaticallyMerged, by the team rule, one per item
    ProposalItemDecided : AutomaticMergeStopped, by the team rule, with the reason
  section Read Model
    AutomaticMergeReview : allowed, awaiting, merged or stopped, the pull request, the reason
```

## The team rule

`.foundry/config.yaml` of the team space (PRD §10):

```yaml
confidenceThreshold: 0.90
autoAccept: true
autoMerge: true
```

- **Deny by default.** Only `autoMerge: true` allows it, read as `autoAccept` is (the last top-level line of a single YAML document, a space after the colon); it counts only while automatic acceptance is allowed with an explicit, valid threshold. An absent key, any other value, a `config.yaml` that cannot be read or holds two documents allow nothing.
- **Only the team's own repository.** The base repository must be one the team space's settings allow (`RepositoryAccess`) and one an administrator bound to that team (`IdentifyRepositoryOwner`): a common repository, bound to nobody, is never merged automatically.
- **Only what nobody had to look at.** The proposal is approved, holds at least one item, every item is `AutomaticallyAccepted` (none accepted, rejected or corrected by a person, none withdrawn), and its producer reported nothing on it (no note, no notice).
- **Only what may leave.** The checks of E1.10 on what the proposal lets out pass, the secret check included, read again right before the merge.
- **Only what the forge says is ready.** The forge reports the pull request open, mergeable, and its required checks green; Foundry then merges it with the head commit it just read, so a commit pushed since aborts the merge. The forge's protections stay in force: Foundry never asks to bypass them; a merge the forge refuses leaves the pull request open.

## Schedule the merge when the pull request opens

Trigger: Foundry opened the pull request of a proposal ([Pull request delivery](../pull-request-delivery/README.md)).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Read Model | `OpenedPullRequest` | the address and the branch the forge answered |
| Trigger | Command | `ScheduleAutomaticMerge` | `ProposalId`, `TeamSpaceId`, `PullRequestBranches` (base, head), the address |
| Reads | Query (published by Team context) | `RetrieveAutomaticAcceptance` | `AutomaticAcceptanceSetting (…, MergeAllowed: yes/no)` |
| Reads | Query (published by Team context) | `RepositoryAccess`, `IdentifyRepositoryOwner` | the team's own repository |
| Reads | Gateway | `DeliveryGate` | the checks on what leaves |
| State change | Aggregate | `AutomaticMerge` | `Awaiting`, for that proposal and pull request |
| Outcome | Command | `MergeAutomatically` | at once |

A proposal that does not qualify then has no automatic merge at all: nothing is stored nor journaled, the pull request waits for a person as any other. Whatever the scheduling cannot do is logged; the opening of the pull request stands.

## Merge automatically

Trigger: right after the scheduling, then a retry of every awaiting merge at a fixed interval of the instance (`foundry.automatic-merge.interval`, two minutes by default; zero switches the retries off).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Aggregate | `AutomaticMerge` | `Awaiting` |
| Trigger | Command | `MergeAutomatically` | `ProposalId`, `TeamSpaceId` |
| Reads | Gateway | `PullRequestMerges` | the pull request's status on the forge: its head commit and whether it is ready, waiting, blocked or closed |
| Reads | the same rules as the scheduling | | read again, right before the merge |
| Writes | Gateway | `PullRequestMerges` | merge, expecting that head commit |
| State change | Domain Event | `ProposalItemDecided` | one per item: `Decision` = `AutomaticallyMerged`, `Reviewer` = `team rule`, `Reason` = the pull request and the merge commit |
| State change | Domain Event | `ProposalItemDecided` | one per item: `Decision` = `AutomaticMergeStopped`, `Reviewer` = `team rule`, `Reason` = the cause and the forge's words |
| Outcome | Read Model | `AutomaticMergeReview` | `Merged` or `Stopped` |

Rules:

- **Waiting** (checks running or required, a review required, the branch behind, a draft, an answer the forge does not give yet, a head moved during the merge, a forge out of reach): nothing changes, nothing is journaled; the next retry reads the forge again.
- **Stopped**, journaled before the merge stops being awaited: the rule is off now, the repository is no longer the team's own, an item was withdrawn, a check fails, the pull request was closed or merged by someone, the forge reports conflicts, the forge refuses the merge or the permission. A stopped merge is never retried; the pull request is a person's.
- **Merged**, journaled before the state changes; the items keep their decision `AutomaticallyAccepted`: cancelling one proposes the withdrawal of its example ([Cancel an automatic acceptance](../automatic-acceptance/README.md#cancel-an-automatic-acceptance)).
- One merge attempt at a time on the instance; a withdrawal proposal, which has no item, is never merged automatically.

Observed: `AutomaticMergeReview.State`; the journal's entries `automatically_merged` and `automatic_merge_stopped` by `team rule`; on the forge, the merge asked with the head commit and without bypassing anything.

## Read the automatic merge

`GET /api/proposals/{id}/automatic-merge` answers whether the team allows it, its state (`none`, `awaiting`, `merged`, `stopped`), the pull request's address and the reason. The Review screen reads in zone 1 « auto-merge on » or « auto-merge off » and, under the header, « Waiting for the forge to merge … », « Merged by team rule … » or « Automatic merge stopped: … ». The overview's decision log (zone 9) names the rule as the author of each merge. `foundry review list` prints the merge line.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Schedule the merge when the pull request opens | #91 AC-01 (merged without a person, FR-403), AC-02 (never an AI example, never without the rule, FR-403) |
| Merge automatically | #91 AC-01 (journaled in the name of the rule, NFR-006), AC-02 |
| Read the automatic merge | #91 AC-01, AC-03 (a merge cancelled by a withdrawal proposal, NFR-006) |
