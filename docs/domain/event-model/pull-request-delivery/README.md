# Pull request delivery

A person opens the pull request of a reviewed proposal in the team's repository: a dedicated branch holds the approved files in one commit, and the pull request carries the reviewed title and description. Opening it is the approval: the checks of E1.10 run first, and nothing leaves while one fails (E1.5, principle 1 of the PRD).

Context: [Proposal and decision](../proposal.md). Tactical design: [proposal.md](../../../architecture/proposal.md) § Gateway (`PullRequestForge`), § Invariants P-I5, P-I7. PRD: E1.5, E1.10.

```mermaid
timeline
  title Pull request delivery
  section Command
    OpenPullRequest : approves when not approved yet, then opens the pull request
  section Event
    ProposalApproved : when this approval froze the snapshot
  section Read Model
    OpenedPullRequest : the pull request address and its branch
```

## Open the pull request of a reviewed proposal

Trigger: a person opening the pull request from the preview or the review. The target repository (on its forge, `github`) and its base branch are the person's choice among the repositories their team space allows (the page proposes the repository and branch the contract was read from).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalSubmitted` | see [Submit a proposal](../proposal-review/README.md#submit-a-proposal) |
| Trigger | Command | `OpenPullRequest` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Base: RepositoryBranch (Repository: RepositoryName (Forge, Name), Branch: BranchName)` |
| State change | Domain Event | `ProposalApproved` | `ProposalId`, `TeamSpaceId`; only when the proposal was not approved yet |
| Then | Gateway | `PullRequestForge` | `Delivery: PullRequestDelivery (Branches: PullRequestBranches (Base: RepositoryBranch, Head: BranchName), Snapshot: ApprovedSnapshot)` |
| Outcome | Read Model | `OpenedPullRequest` | `Address: text` (the pull request's web address), `Branch: BranchName` |

Rules:

- §11 Isolation: a team space reaches only the repositories its `.foundry/config.yaml` allows (`repositories: {github: [payments/order-api]}`), deny by default. Any other is refused first, before anything is approved and before the forge is asked, as `ForgeRepositoryNotFound`: the answer is the same as for a repository the GitHub App is not installed on, so it never tells whether another team's repository exists.
- P-I7: the pull request leaves only from the `ApprovedSnapshot`. A proposal not approved yet is approved first, under its lock, exactly as `ApproveProposal` does (P-I1 pending items, P-I5 checks, P-I6 frozen text); an approved one is delivered as frozen, without approving again.
- The branch is `foundry/<file-name stem>-<proposal>` (`foundry/order-api-1.3-7f3a9c2e`, the first eight letters and digits of the `ProposalId`), one per proposal, created from the head of the base branch; one commit holds every file of the snapshot at its repository path; its message is the pull request title. The branch is always a git name, whatever the stem holds (a character git refuses becomes `-`, `..` becomes `.`, a leading `.` is dropped), so an approved proposal can always be delivered.
- A pull request the forge does not open after its branch was created has that branch deleted: nothing is left behind.
- The pull request's title and body are the snapshot's `PullRequestText`, unchanged: already within GitHub's limits (P-I6).
- The forge's permissions are checked before anything is written: the GitHub App's installation on the repository is read first, and with a missing permission no token is asked for and no branch, commit or pull request is created. The token is then limited to the repository and to `contents:write` and `pull_requests:write` (least privilege).
- Nothing is remembered by Foundry: a second opening of the same proposal finds its branch taken and is refused with `PullRequestBranchExists`, so one proposal never opens two pull requests.

Refusals (none creates a branch):

- `ProposalNotFound` (P-I4), `ApprovalRefused` (P-I1).
- `DeliveryBlocked` (P-I5): a check fails; its message names the failed check and its finding. HTTP 409.
- `ForgePermissionMissing`: the GitHub App lacks a permission the delivery needs, named as GitHub names it (`contents:write`, `pull_requests:write`). HTTP 403, « permission contents:write manquante ».
- `ForgeRepositoryNotFound`: the team space does not allow the repository, the GitHub App is not installed on it, or the base branch does not exist; one answer for all three. HTTP 404, « Foundry n'atteint pas la branche main de payments/order-api ».
- `PullRequestBranchExists`: the proposal's branch already exists in the repository (GitHub's « Reference already exists »). HTTP 409, naming the branch.
- `ForgeRulesRefused`: the repository's rules (a ruleset, a protection) refuse the branch. HTTP 409, naming the branch.
- `ForgeUnavailable`: the forge does not answer within its timeout, answers an error (a pull request it does not open included), or none is configured. HTTP 503, « GitHub indisponible », the forge named.
- `RepositoryLocationInvalid`: the target is not a repository or branch name. HTTP 400.

A refusal after the approval leaves the proposal approved: the person's decision stands, the ZIP stays downloadable and the opening can be tried again.

Observed: `OpenedPullRequest.Address` and `.Branch`; the token's repository and permissions, the tree's files, the commit's tree, parents and message (the title), the branch, and the pull request's title, body, head and base the forge received; on `DeliveryBlocked`, `ForgePermissionMissing` and a repository the team space does not allow: no write sent to the forge; on a pull request not opened: its branch deleted.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Open the pull request of a reviewed proposal | #22 AC-02, AC-03, AC-04 |
