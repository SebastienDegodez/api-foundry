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

Trigger: a person opening the pull request from the preview or the review. The target repository and its base branch are the person's choice (the page proposes the repository and branch the contract was read from).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalSubmitted` | see [Submit a proposal](../proposal-review/README.md#submit-a-proposal) |
| Trigger | Command | `OpenPullRequest` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Base: RepositoryBranch (Repository: RepositoryName, Branch: BranchName)` |
| State change | Domain Event | `ProposalApproved` | `ProposalId`, `TeamSpaceId`; only when the proposal was not approved yet |
| Then | Gateway | `PullRequestForge` | `Delivery: PullRequestDelivery (Base: RepositoryBranch, Snapshot: ApprovedSnapshot)` |
| Outcome | Read Model | `OpenedPullRequest` | `Address: text` (the pull request's web address), `Branch: BranchName` |

Rules:

- P-I7: the pull request leaves only from the `ApprovedSnapshot`. A proposal not approved yet is approved first, under its lock, exactly as `ApproveProposal` does (P-I1 pending items, P-I5 checks, P-I6 frozen text); an approved one is delivered as frozen, without approving again.
- The branch is `foundry/<file-name stem>` (`foundry/order-api-1.3`), created from the head of the base branch; one commit holds every file of the snapshot at its repository path; its message is the pull request title.
- The pull request's title and body are the snapshot's `PullRequestText`, unchanged: already within GitHub's limits (P-I6).
- The forge's permissions are checked before anything is written: with a missing permission no branch, commit or pull request is created.
- The repositories reachable are those the organisation installed the GitHub App on, for every team space alike (PRD H4: the team picks its repository); restricting them per team space is a team setting not built yet.
- Nothing is remembered by Foundry: a second opening finds the branch taken and is refused with `PullRequestBranchExists`, so one proposal never opens two pull requests.

Refusals (none creates a branch):

- `ProposalNotFound` (P-I4), `ApprovalRefused` (P-I1).
- `DeliveryBlocked` (P-I5): a check fails; its message names the failed check and its finding. HTTP 409.
- `ForgePermissionMissing`: the GitHub App lacks a permission the delivery needs, named as GitHub names it (`contents:write`, `pull_requests:write`). HTTP 403, « permission contents:write manquante ».
- `ForgeRepositoryNotFound`: the GitHub App is not installed on the repository, or the base branch does not exist. HTTP 404, naming the repository and branch.
- `PullRequestBranchExists`: the branch already exists in the repository. HTTP 409, naming the branch.
- `ForgeUnavailable`: GitHub does not answer within its timeout, answers an error, or no GitHub App is configured. HTTP 503.
- `RepositoryLocationInvalid`: the target is not a repository or branch name. HTTP 400.

A refusal after the approval leaves the proposal approved: the person's decision stands, the ZIP stays downloadable and the opening can be tried again.

Observed: `OpenedPullRequest.Address` and `.Branch`; the branch, commit message (the title) and pull request body the forge received; on `DeliveryBlocked`, `ForgePermissionMissing`: no write sent to the forge.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Open the pull request of a reviewed proposal | #22 AC-02, AC-03, AC-04 |
