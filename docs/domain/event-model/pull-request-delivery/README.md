# Pull request delivery

A person opens the pull request of a reviewed proposal in the team's repository: a dedicated branch holds the approved files in one commit, and the pull request carries the reviewed title and description. Opening it is the approval: the checks of E1.10 run first, and nothing leaves while one fails (E1.5, principle 1 of the PRD).

Context: [Proposal and decision](../proposal.md). Tactical design: [proposal.md](../../../architecture/proposal.md) § Gateway (`IPullRequestForgeGateway`), § Invariants P-I5, P-I7. PRD: E1.5, E1.10.

```mermaid
timeline
  title Pull request delivery
  section Command
    OpenPullRequest : approves when not approved yet, then opens the pull request
    ClosePullRequest : a person closes a pull request opened by mistake
  section Event
    ProposalApproved : when this approval froze the snapshot
    ProposalItemDecided : PullRequestOpened, one per item of the frozen snapshot, journaled
    ExamplePullRequestOpened : one per example, in the delivered examples journal
    PullRequestOpened : the team space that opened it is remembered
  section Read Model
    OpenedPullRequest : the pull request address and its branch
```

## Open the pull request of a reviewed proposal

Trigger: a person opening the pull request from the preview before delivery, reached from « Open PR » in the delivery bar of the Review screen (§19 Revue zone 6, Prévisualisation zones 1, 4 and 5). The target repository (on its forge, `github` or `azure-devops`) and its base branch are the person's choice among the repositories their team space reaches, named in its settings and bound to it by an administrator (the page proposes the first one and `main`); the button names the forge (« Open PR on GitHub »).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalSubmitted` | see [Submit a proposal](../proposal-review/README.md#submit-a-proposal) |
| Trigger | Command | `OpenPullRequest` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Base: RepositoryBranch (Repository: RepositoryName (Forge, Name), Branch: BranchName)`, `OpenedBy: Reviewer` |
| State change | Domain Event | `ProposalApproved` | `ProposalId`, `TeamSpaceId`; only when the proposal was not approved yet |
| Then | Gateway | `IPullRequestForgeGateway` | `Delivery: PullRequestDelivery (Branches: PullRequestBranches (Base: RepositoryBranch, Head: BranchName), Change: PullRequestChange (Files, Description))`, the files and the frozen text of the `ApprovedSnapshot` |
| Then | Domain Event | `ProposalItemDecided` | one per item whose example the frozen snapshot holds (not rejected; a withdrawn one included, P-I2): `Decision: PullRequestOpened`, `Reason: DecisionReason` (the pull request's address), `Reviewer: Reviewer` (`OpenedBy`), `DecidedAt` from the `IDecisionClock`; appended to the team space's decision journal ([Decision journal](../decision-journal/README.md)) |
| Then | Domain Event | `ExamplePullRequestOpened` | one per example of the pinned pull request, appended to the team space's [delivered examples journal](../delivered-examples/README.md) |
| Then | Domain Event | `PullRequestOpened` | `TeamSpaceId: TeamSpaceId`, `Origin: PullRequestOrigin` (what it was asked for, and the `ApiName` of its proposal if any), `Base: RepositoryBranch`, `Opened: OpenedPullRequest`; `RememberOpenedPullRequest` keeps whose it is, when the forge gave its number |
| Outcome | Read Model | `OpenedPullRequest` | `Address: text` (the pull request's web address), `Branch: BranchName`; the entry point adds its `PullRequestId`, a print of the address |

Rules:

- §11 Isolation: a team space reaches only the repositories its `.foundry/config.yaml` allows (`repositories: {github: [payments/order-api], azure-devops: [contoso/Payments/order-api]}`), deny by default. Any other is refused first, before anything is approved and before the forge is asked, as `ForgeRepositoryNotFound`: the answer is the same as for a repository the forge's identity does not reach (a GitHub App not installed on it, an Azure DevOps repository absent or hidden from the token), so it never tells whether another team's repository exists.
- P-I7: the pull request leaves only from the `ApprovedSnapshot`. A proposal not approved yet is approved first, under its lock, exactly as `ApproveProposal` does (P-I1 pending items, P-I5 checks, P-I6 frozen text); an approved one is delivered as frozen, without approving again.
- The branch is `foundry/<file-name stem>-<proposal>` (`foundry/order-api-1.3-7f3a9c2e`, the first eight letters and digits of the `ProposalId`), one per proposal, created from the head of the base branch; one commit holds every file of the snapshot at its repository path; its message is the pull request title. The branch is always a git name, whatever the stem holds (a character git refuses becomes `-`, `..` becomes `.`, a leading `.` is dropped), so an approved proposal can always be delivered.
- A pull request the forge does not open after its branch was created has that branch deleted: nothing is left behind.
- The pull request's title and body are the snapshot's `PullRequestText`, unchanged: already within GitHub's limits (P-I6). Azure DevOps keeps a description of at most 4,000 characters: a longer body is refused with `PullRequestBodyTooLong` (4000) before anything is written, never cut, since the pull request carries the reviewed text or nothing.
- The forge's permissions are checked before anything is written. On GitHub, the GitHub App's installation on the repository is read first, and with a missing permission no token is asked for and no branch, commit or pull request is created; the token is then limited to the repository and to `contents:write` and `pull_requests:write` (least privilege). On Azure DevOps, a token the forge refuses (401, 403, or its sign-in page, 203, for an expired or revoked token; Foundry asks for no redirection, `X-TFS-FedAuthRedirect: Suppress`) is the missing right « Code (Read & Write) », the scope a token needs to push and open pull requests. Foundry then asks the forge to evaluate, for its own identity on that repository, the rights « Create branch » and « Contribute to pull requests »; one missing is that right too, and nothing is written. A token that may not ask that question (outside its scopes) leaves it to the writes: the creation of the branch, the first write, refused for the token is told alike and leaves nothing.
- The branch is only ever created, never moved: on GitHub it is a new reference, on Azure DevOps the branch is first created at the base commit only where no branch of that name exists (from no commit; one held already is refused with `PullRequestBranchExists`), then one push moves it from the base commit to the commit of the files. Foundry never forces a reference, and deletes only the branch it created, from the commit it left it at: a branch moved by someone else is left. A deletion the forge refuses is logged (branch, repository, status; never the token).
- The opening is journaled once the forge opened it, never before: a refusal journals nothing. An entry the journal cannot keep is logged and the opening stands (the pull request exists on the forge). `PullRequestOpened` changes no item's decision. The overview's Deliveries (zone 8) lists each pull request the journal keeps, once, with its number and address; its decision log (zone 9) shows who opened it.
- On the page, the opening is offered only where it can succeed: the button is disabled, and says why, while no example is accepted (only the ZIP is offered), while the team space reaches no repository, or while a check of zone 5 fails (the check named). Any refusal of the command is shown next to the button, as the entry point words it in the person's language (English or French).
- The examples of a pull request the forge pinned are written to the [delivered examples journal](../delivered-examples/README.md) after the decision journal, state « PR open »; a journal that cannot keep them is logged and the opening stands.
- A second opening of the same proposal finds its branch taken and is refused with `PullRequestBranchExists`, so one proposal never has two pull requests open.

Refusals (none creates a branch):

- `ProposalNotFound` (P-I4), `ApprovalRefused` (P-I1).
- `DeliveryBlocked` (P-I5): a check fails; its message names the failed check and its finding. HTTP 409.
- `ForgePermissionMissing`: Foundry's identity on the forge lacks a right the delivery needs, named as the forge names it: on GitHub the App's permission (`contents:write`, `pull_requests:write`), on Azure DevOps « Code (Read & Write) ». HTTP 403, « permission contents:write manquante », « permission Code (Read & Write) manquante ».
- `ForgeRepositoryNotFound`: the team space does not allow the repository, the forge's identity does not reach it (GitHub App not installed, Azure DevOps project or repository absent), or the base branch does not exist; one answer for all three. HTTP 404, « Foundry n'atteint pas la branche main de payments/order-api ».
- `PullRequestBranchExists`: the proposal's branch already exists in the repository (GitHub's « Reference already exists », Azure DevOps' TF401028). HTTP 409, naming the branch.
- `ForgeRulesRefused`: the repository's rules (a GitHub ruleset or protection, an Azure DevOps branch policy, TF402455) refuse the branch. HTTP 409, naming the branch.
- `PullRequestRefused`: the forge does not open the pull request for a reason of its own (Azure DevOps: an active pull request exists from that branch, TF401179, or the branch is gone, TF401398); the branch Foundry created is deleted. HTTP 409, « Azure DevOps refuse d'ouvrir la pull request depuis la branche … ».
- `ForgeUnavailable`: the forge does not answer within its timeout, answers an error (a pull request it does not open for another reason included), says its quota of calls is spent (never taken for a permission missing), or none is configured. HTTP 503, « GitHub indisponible », « Azure DevOps indisponible », the forge named.
- `RepositoryLocationInvalid`: the target is not a repository or branch name. HTTP 400.

A refusal after the approval leaves the proposal approved: the person's decision stands, the ZIP stays downloadable and the opening can be tried again.

Observed: `OpenedPullRequest.Address` and `.Branch`; the journal's `PullRequestOpened` entries (count, `Reviewer`, `Reason`); none on a refusal; on GitHub the token's repository and permissions, the tree's files, the commit's tree, parents and message (the title), the branch, and the pull request's title, body, head and base the forge received; on Azure DevOps the rights evaluated, the branch created at the base commit, the push's branch, base commit, message and files, and the pull request's title, description, source and target; on `DeliveryBlocked`, `ForgePermissionMissing` and a repository the team space does not allow: no write sent to the forge; on a push or a pull request not opened: the branch Foundry created deleted, or its deletion logged when the forge refuses it.

## Close a pull request

Trigger: a person closes a pull request opened by mistake: `DELETE` at the address it was asked at, followed by the identifier its opening answered. It holds for every pull request Foundry opens: of a proposal, of a contract correction or update, of a change of the team folder. That of a contract change an agent proposed is closed on its forge: its acceptance is a final decision.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `PullRequestOpened` | see above |
| Trigger | Command | `ClosePullRequest` | `TeamSpaceId: TeamSpaceId`, `Kind: PullRequestKind`, `PullRequest: PullRequestId` |
| Reads | Gateway | `IOpenedPullRequestsGateway` | the API it delivers and where it lives |
| Then | Gateway | `IPullRequestMergesGateway.Close` | closed on GitHub, abandoned on Azure DevOps |
| Refusal | Exception | `PullRequestNotFound` (404) | the team space asked for none of this identifier at this kind of address |
| Refusal | Exception | `PullRequestMerged` (409) | another pull request takes its change back; the answer gives its address |

Rules:

- Only the team space that opened it closes it, by who has the right that asking for it takes: to change the API of the proposal, to change the team space when it delivers none, to manage the team context for the settings; never an agent. Another team space reads `PullRequestNotFound`.
- It is closed at the address it was asked at: at another kind of address it is `PullRequestNotFound`, so that a personal token closes only what it may ask for. The proposal or the dictionary the address names is not checked.
- Closed twice, or already closed on the forge, it is answered the same.
- Its branch is deleted, so that the same change can be asked again, unless it holds another commit than the one Foundry pushed: someone pushed to it, or the change was asked again since. A deletion the forge refuses is logged and the pull request stays closed.
- Asked again, the change opens a new pull request: with a new `Idempotency-Key`, since the former one gives back the former answer. That of a proposal is then merged by a person: the automatic merge follows its first pull request only.
- A forge that does not answer is `ForgeUnavailable` (503): asked again, the closing ends what it began.
- A pull request whose number the forge did not give, or opened before Foundry remembered them, is closed on the forge.
- The decision journal keeps who opened it, not who closed it: the forge does, as Foundry's identity. An automatic merge that awaited it stops, and its examples settle as closed, at their next reading of the forge.

Observed: the pull request closed on the forge, its branch deleted or kept; nothing asked of the forge on a refusal.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Open the pull request of a reviewed proposal | #22 AC-02, AC-03, AC-04; #84 AC-02, AC-03, AC-04 (Azure DevOps); #196 AC-01, AC-02, AC-03 (from the Review and Preview screens, journaled); #536 AC-01 (its examples written to the delivered examples journal) |
| Close a pull request | #1207 AC-02, AC-03 |
