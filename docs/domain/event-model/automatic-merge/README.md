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
- **Only the team's own repository.** The base repository must be one the team space's settings allow (`ITeamRepositoryReads`) and one an administrator bound to that team alone (`ITeamSpaceRepositoryOwners`): a repository bound to nobody or one bound to other teams too, is never merged automatically.
- **Only what nobody had to look at.** The proposal is approved, holds at least one item, every item is `AutomaticallyAccepted` (none accepted, rejected or corrected by a person, none withdrawn), and its producer reported nothing on it (no note, no notice).
- **Only what may leave.** The checks of E1.10 on what the proposal lets out pass, the secret check included, read again right before the merge.
- **Only what Foundry pushed.** The pull request is pinned when it opens: the number the forge gave it and the commit Foundry pushed, the one the checks and the secret check saw. Foundry reads that pull request by its number and merges it only while its head is still that commit; a commit pushed since, or another pull request from the same branch (reopened or opened anew under another number), stops the merge for good.
- **Only what the forge says is ready.** The forge reports the pull request open, mergeable, and its required checks green. The forge's protections stay in force: Foundry never asks to bypass them, and its identity on the forge must be on no bypass list; a merge the forge refuses leaves the pull request open.

## Schedule the merge when the pull request opens

Trigger: Foundry opened the pull request of a proposal ([Pull request delivery](../pull-request-delivery/README.md)).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Read Model | `OpenedPullRequest` | the address and the branch the forge answered, its number and the commit Foundry pushed |
| Trigger | Command | `ScheduleAutomaticMerge` | `ProposalId`, `TeamSpaceId`, `PullRequestLocation` (base, head branch, address, `PullRequestPin`: number and pushed commit) |
| Reads | Port (Proposal and decision) | `ITeamAcceptanceRules.OfAsync` | `AcceptanceSetting (…, MergeAllowed: yes/no)` |
| Reads | Query (published by Team context) | `ITeamRepositoryReads`, `ITeamSpaceRepositoryOwners` | the team's own repository |
| Reads | Gateway | `IDeliverySources` | the checks on what leaves, through the static `DeliveryGate` |
| State change | Aggregate | `AutomaticMerge` | `Awaiting`, for that proposal and pull request |
| Outcome | Command | `MergeAutomatically` | at once |

Production answers `ITeamAcceptanceRules` with the adapter `TeamContextAcceptanceRules` over Team context's published `ITeamSpaceAutomaticRules` (`Foundry.Infrastructure`, `ProposalModule`): `autoMerge: true` is read again from the team's `config.yaml` on every question, deny by default.

A proposal that does not qualify then has no automatic merge at all: nothing is stored nor journaled, the pull request waits for a person as any other. A pull request the forge did not pin (no number or no commit named) is never taken. A proposal that already has a merge keeps it: a merged or stopped merge is never replaced. Whatever the scheduling cannot do is logged; the opening of the pull request stands.

## Merge automatically

Trigger: right after the scheduling, then a retry of every awaiting merge at a fixed interval of the instance (`foundry.automatic-merge.interval`, env `FOUNDRY_AUTOMATIC_MERGE_INTERVAL`, `PT2M` by default; zero or negative switches the retries off). The awaiting merges are kept with the proposals, so a restart of Foundry goes on with them, and are forgotten with their proposal.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Aggregate | `AutomaticMerge` | `Awaiting` |
| Trigger | Command | `MergeAutomatically` | `ProposalId`, `TeamSpaceId` |
| Reads | the same rules as the scheduling | | read first, without asking the forge |
| Reads | Gateway | `IPullRequestMergesGateway` | the pull request of the pinned number: its number and head commit as the forge names them, its base branch, and whether it is ready, waiting, blocked, closed, merged or retargeted |
| Reads | the same rules as the scheduling | | read again, right before the merge |
| State change | | `AutomaticMerge` | merging: kept before the forge is asked, so that a merge found later is known as the rule's |
| Writes | Gateway | `IPullRequestMergesGateway` | merge, expecting the pinned commit |
| State change | Domain Event | `ProposalItemDecided` | one per item: `Decision` = `AutomaticallyMerged`, `Reviewer` = `team rule`, `Reason` = the pull request and the merge commit |
| State change | Domain Event | `ProposalItemDecided` | one per item: `Decision` = `AutomaticMergeStopped`, `Reviewer` = `team rule`, `Reason` = the cause and the forge's words |
| Outcome | Read Model | `AutomaticMergeReview` | `Merged` or `Stopped` |

Rules:

- **Waiting** (checks running or required, a review required, the branch behind, a draft, an answer the forge does not give yet, a completion the forge takes but finishes later, a forge out of reach, in error or over its quota of calls): nothing changes, nothing is journaled; the next retry reads the forge again.
- **Stopped**, journaled before the merge stops being awaited: the rule is off now, the repository is no longer the team's alone, an administrator assigned the API to another team or no team owns it any more, an item was withdrawn, a check fails, the pull request was closed, its head is not the pinned commit or its number not the pinned one (`head-changed`, also when the forge says the head moved during the merge), its base is no longer the branch Foundry opened it on (`base-changed`), a person merged it before the rule asked the forge (`merged-by-person`, with the merge commit), the forge reports conflicts, the forge refuses the merge or the permission, or the merge awaited the forge longer than `foundry.automatic-merge.max-age` (env `FOUNDRY_AUTOMATIC_MERGE_MAX_AGE`, seven days by default, above zero, `expired`; a merge is forgotten with its proposal, so an age beyond the retention of the proposals changes nothing). A stopped merge is never retried; the pull request is a person's.
- **Merged**, journaled before the state changes; the items keep their decision `AutomaticallyAccepted`: cancelling one proposes the withdrawal of its example ([Cancel an automatic acceptance](../automatic-acceptance/README.md#cancel-an-automatic-acceptance)). A pull request the forge reports merged at the pinned commit is the rule's merge only when the rule had asked the forge for it (a merge whose answer or journal went missing, a completion the forge finished later): it is merged at the next read, journaled only for the items the journal does not keep yet, never twice.
- **Merging**: once the rule asked the forge, a cancellation, a rule changed meanwhile or the maximum age waits for the forge's word: merged, it is the rule's merge, and the cancellation proposes the withdrawal; still ready, the rules read again stop it. Only a repository no longer the team's alone stops it before the forge is read. The screens read it as awaiting.
- One attempt at a time per proposal, whatever the replica, under the lock the cancellation of an automatic acceptance of that proposal takes too, kept only while held or awaited: a cancellation waits for an attempt under way, and one that lands first stops the merge before it is asked. A withdrawal proposal, which has no item, is never merged automatically.

Observed: `AutomaticMergeReview.State`; the journal's entries `automatically_merged` and `automatic_merge_stopped` by `team rule`; on the forge, the merge asked with the pinned commit and without bypassing anything.

## Read the automatic merge

`GET /api/proposals/{id}/automatic-merge` answers whether the team allows it, its state (`none`, `awaiting`, `merged`, `stopped`), the pull request's address and the reason. The Review screen reads in zone 1 « auto-merge on » or « auto-merge off » and, under the header, « Waiting for the forge to merge … », « Merged by team rule … » or « Automatic merge stopped: … ». The overview's decision log (zone 9) names the rule as the author of each merge. `foundry review list` prints the merge line.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Schedule the merge when the pull request opens | #91 AC-01 (merged without a person, FR-403), AC-02 (never an AI example, never without the rule, FR-403) |
| Merge automatically | #91 AC-01 (journaled in the name of the rule, NFR-006), AC-02 |
| Read the automatic merge | #91 AC-01, AC-03 (a merge cancelled by a withdrawal proposal, NFR-006) |
