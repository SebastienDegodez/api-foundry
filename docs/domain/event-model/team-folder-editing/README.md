# Team folder editing

A member of a team space edits a dictionary of `.foundry/dictionaries/` or the confidence threshold of `.foundry/config.yaml` in the web page, sees the pull request the change would open, then opens it. Foundry writes nothing in the team folder itself: every change leaves as a pull request a person opens (E5.3, principle 1 of the PRD). An edit that a generation could not read is refused before any pull request is prepared.

Contexts: [Team context](../teamcontext.md), [Proposal and decision](../proposal.md). Tactical design: [teamcontext.md](../../../architecture/teamcontext.md) § Published contract (`TeamFolderRevisions`), § Gateway (`ITeamFolderFilesGateway`); [proposal.md](../../../architecture/proposal.md) § Team folder changes, § Gateway (`IPullRequestForgeGateway`, `ITeamFolderWording`). PRD: E5.3, E4.3, §10, §11 Isolation.

```mermaid
timeline
  title Team folder editing
  section Command
    RetrieveTeamFolder : Query, raises no event
    TeamFolderRevisions : Query from Proposal and decision, raises no event
    PreviewTeamFolderChange : Query, raises no event
    OpenTeamFolderPullRequest : opens the pull request of the change
    TryTeamFolderPullRequest : Query, what the opening would do, raises no event
  section Event
    none : the pull request is the record of the change
  section Read Model
    TeamFolderOverview : dictionaries, threshold, allowed repositories
    TeamFolderChangePreview : the file, its changed lines, the pull request text
    OpenedPullRequest : the pull request address and its branch
```

## Show the editable team folder

Context: Team context. Trigger: a member opens the Context screen of the web page.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveTeamFolder` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `TeamFolderOverview` | `Dictionaries: list of (Name: text, Field: text, Values: number, Text: text)`, `ConfidenceThreshold: text`, `ConfidenceThresholdValid: yes or no`, `Repositories: list of (Forge: text, Name: text)` |

Rules:

- `Dictionaries` in file-name order, `Text` the file as it is now; `Values` the number of values a generation reads.
- `ConfidenceThreshold` is the key `confidenceThreshold` of `.foundry/config.yaml`, written with two decimals (`0.80`); `0.80` when the key is absent (E4.3); a value that is not a threshold is given as written with `ConfidenceThresholdValid` no, so that it can be fixed.
- `Repositories` are those the team space allows (`repositories` of `.foundry/config.yaml`) and an administrator bound to it, the only ones a change can be opened into (§11 Isolation).
- A dictionary a generation cannot read is still listed, with an empty `Field` and `0` values, so that it can be fixed; its `Text` is empty when the file cannot be read as UTF-8 text in the team space.

Refusals: none; the screen always opens.

Observed: `TeamFolderOverview.Dictionaries` (`pastry-names.csv`, field `name`, 3 values), `.ConfidenceThreshold` (`0.80`), `.Repositories`.

## Revise a file of the team folder

Context: Team context. Trigger: Proposal and decision, through the open host service `Foundry.Application.Shared.TeamContext`, before it previews or opens a change.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `TeamFolderRevisions` (dictionary) | `TeamSpaceId: TeamSpaceId`, `Dictionary: text`, `Text: text` |
| Trigger | Query | `TeamFolderRevisions` (threshold) | `TeamSpaceId: TeamSpaceId`, `ConfidenceThreshold: text` |
| Outcome | Read Model | `TeamFolderRevision` | `Path: text` (`.foundry/dictionaries/pastry-names.csv`, `.foundry/config.yaml`), `Current: text`, `Revised: text` |

Rules:

- A dictionary edited in Foundry holds no blank line: the first one is refused with `DictionaryLineEmpty`, naming the dictionary and the line number counted from 1 (the end of the last line is not a line). Then the revised text must read as the generation reads it (one CSV column, or one YAML key holding a list; a field and at least one value), else `DictionaryNotReadable`.
- An edited dictionary is written with the line endings of its file and keeps its final line ending, or its absence: the web page sends `\n`, the file may hold `\r\n`.
- A threshold is a decimal from `0` to `1` with at most two decimals, written with two (`0.9` becomes `0.90`), else `ConfidenceThresholdInvalid`. The revised configuration is the current one with only the line of the top-level key `confidenceThreshold` replaced, or that line added at its end when the key is absent; every other line stays byte for byte. A team space without a `config.yaml` of its own (absent, not UTF-8 text, or linked outside its folder) is refused with `ConfigurationNotFound`.
- Only a dictionary of the caller's team space can be revised; any other name, a blank one included, is `DictionaryNotFound`, the same answer as for a dictionary of another team space (§11 Isolation).

Observed: `TeamFolderRevision.Path`, `.Current`, `.Revised`; the refusals and their parameters.

## Preview the pull request of a change

Context: Proposal and decision. Trigger: a member asks for the preview of a dictionary or threshold edit.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `PreviewTeamFolderChange` | `TeamSpaceId: TeamSpaceId`, `Edit: one of DictionaryEdit (Dictionary: text, Text: text) \| ConfidenceThresholdEdit (ConfidenceThreshold: text)`, `Author: Reviewer` |
| Then | Query | `TeamFolderRevisions` | to Team context |
| Outcome | Read Model | `TeamFolderChangePreview` | `Path: text`, `Branch: BranchName`, `AddedLines: number`, `RemovedLines: number`, `Diff: list of (Kind: one of added \| removed \| unchanged, Text: text)`, `Title: text`, `Body: text`, `Flags: list of (Reason: SecretSuspected, Path: text, Detail: the kind of credential)` |

Rules:

- Only a user who may change the team space previews or opens a change ([roles](../space-roles/README.md)): the use case refuses the others first, with `ReaderMayNotChange` or `NotATeamSpaceMember` (403). The [settings of the space](../space-settings/README.md) ask for more.
- The diff is the line difference between the current and the revised file (the lines both files begin and end with, then the longest common sequence of the lines between them): adding `Paris-Brest` to a dictionary of three values is one added line and nothing removed; a threshold from `0.80` to `0.90` is one removed and one added line.
- A revision that changes no line is refused with `TeamFolderUnchanged` (the path): line endings alone, or the final line ending alone, are no change a diff can show.
- The branch is `foundry/<file-name stem>-<first eight hexadecimal digits of the SHA-256 of the revised text>` (`foundry/pastry-names-…`, `foundry/config-…`): the same edit always proposes the same branch, so it opens one pull request at most.
- Title and body are written in the team space's pull request language (`IPullRequestLanguagesGateway`): the title names the file, the body names its author and the counts of added and removed lines.
- The no-secret check of E1.10 reads the revised file, each list item beside its key (`user.password:` then `- Test1234!` reads as `user.password: Test1234!`, a flow list likewise), and the title and body. The edit chooses the check, never the path. A dictionary a person edits (`DictionaryEdit`) is the team's own test data, so a credential it holds (a password, an `Authorization` header, a hex `client_secret` or `x-api-key`) is only flagged: the preview carries the flag, the change still leaves and the body ends with one warning per flag for the reviewers. The team handles it. A key or token recognised by its shape (a private key, a GitHub, AWS, Slack, Stripe or Google key, a JSON Web Token) still fails there. Every other edit is checked strictly, any secret failing (`DeliveryBlocked`, HTTP 409): the confidence threshold, a learned value promoted to `.foundry/memory/`, a value observed in traffic added to a dictionary ([traffic dictionary values](../traffic-dictionary-values/README.md)); so does a secret in the title and body.
- Nothing is written anywhere.

Refusals: those of `TeamFolderRevisions`, plus `TeamFolderUnchanged`, `DeliveryBlocked`, `ReaderMayNotChange` and `NotATeamSpaceMember`. None prepares a pull request.

Observed: `TeamFolderChangePreview.Path`, `.AddedLines`, `.RemovedLines`, `.Diff` (only `+ Paris-Brest` added), `.Title`, `.Branch`, `.Flags` (a test password added to `test-logins.yaml` flagged `password`) and the warning at the end of `.Body`.

## Open the pull request of a change

Context: Proposal and decision. Trigger: a member opens the pull request from the preview, onto a branch of a repository their team space allows.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `OpenTeamFolderPullRequest` | `TeamSpaceId: TeamSpaceId`, `Edit: DictionaryEdit \| ConfidenceThresholdEdit`, `Author: Reviewer`, `Base: RepositoryBranch` |
| Then | Gateway | `IPullRequestForgeGateway` | `Delivery: PullRequestDelivery (Branches: PullRequestBranches (Base, Head: the branch of the preview), Change: PullRequestChange (Files: the one revised file at its path, Description: the title and body of the preview))` |
| Outcome | Read Model | `OpenedPullRequest` | `Address: text`, `Branch: BranchName` |

Rules:

- §11 Isolation: a repository the team space does not allow is refused, right after the user's right, with `ForgeRepositoryNotFound`, before the forge is asked, as in [Pull request delivery](../pull-request-delivery/README.md).
- The edit is revised again (same rules as the preview): an invalid edit prepares no pull request, and the forge is never asked. A flagged change opens its pull request, its body carrying the warnings of the preview.
- The diff was computed from Foundry's copy of `.foundry/`: the base must hold the file as it was read (the same Git blob at its path), else `TeamFolderOutdated` (HTTP 409) and nothing is written, so that lines merged since are never reverted.
- The pull request holds exactly one file, the revised one, in one commit on its own branch; forge rights, branch rules and refusals are those of [Pull request delivery](../pull-request-delivery/README.md) (`ForgePermissionMissing`, `PullRequestBranchExists`, `ForgeRulesRefused`, `PullRequestRefused`, `ForgeUnavailable`).
- No event: Foundry remembers nothing of the change; the pull request is its record, and its merge changes the team folder that the next generation reads.

Observed: `OpenedPullRequest.Address` and `.Branch`; on the forge the one file `.foundry/config.yaml` holding `confidenceThreshold: 0.90`, the commit message (the title), the branch and the pull request; on a refused edit, no call to the forge.

## Try the pull request of a change

Context: Proposal and decision. Trigger: an agent, or a person, wants to know what the opening would do before asking for it (`dryRun=true` on the same address).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `TryTeamFolderPullRequest` | the fields of `OpenTeamFolderPullRequest` |
| Outcome | Read Model | `TeamFolderChangePreview` | as in the preview |

Rules:

- It is refused for every reason Foundry would refuse the opening: the user's right, the repository, its owner, the edit, a secret.
- The forge is not asked, so it may still refuse the opening. Nothing is opened nor written, and the idempotency key of a try stays free.

Observed: `TeamFolderChangePreview.Path`, `.Branch`, `.Title`; no call to the forge.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Show the editable team folder | #93 AC-01, AC-02 (E5.3) |
| Revise a file of the team folder | #93 AC-01, AC-02, AC-03 (E5.3) |
| Preview the pull request of a change | #93 AC-01, AC-03 (E5.3) |
| Open the pull request of a change | #93 AC-02, AC-03 (E5.3, principle 1) |
| Try the pull request of a change | #1206 AC-01, AC-02, AC-03 |
