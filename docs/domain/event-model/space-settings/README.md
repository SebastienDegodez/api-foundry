# Space settings

A member of a team space reads, on the Settings screen, how its examples leave Foundry (outputs), the language of its pull requests and reports, how long it keeps the traffic it receives and the Microcks Foundry reads; an administrator of the space changes the language and the retention there and Foundry proposes the change as a pull request on `.foundry/config.yaml`, exactly as a [team folder edit](../team-folder-editing/README.md). Nothing is written without a person opening that pull request (E5.3, principle 1). The interface language is not a setting of the space: each person picks it in the shell (§11 Languages).

Contexts: [Team context](../teamcontext.md), [Proposal and decision](../proposal.md). Tactical design: [teamcontext.md](../../../architecture/teamcontext.md) § Published contract (`TeamFolderRevisions`), [proposal.md](../../../architecture/proposal.md) § Team folder changes. PRD: §19 Settings zones 3 to 6, §10, §11 Languages, §11 Données, §14 H3, E1.5, E5.3, NFR-003.

```mermaid
timeline
  title Space settings
  section Command
    RetrieveSpaceSettings : Query, raises no event
    TeamFolderRevisions : Query from Proposal and decision, raises no event
    PreviewTeamFolderChange : Query, raises no event
    OpenTeamFolderPullRequest : opens the pull request of the change
  section Event
    none : the pull request is the record of the change
  section Read Model
    SpaceSettings : PR language, retention and their bounds
    TeamFolderChangePreview : config.yaml, its changed lines, the pull request text
    MicrocksConnection : the Microcks Foundry reads and whether it answers
```

## Show the settings of the space

Context: Team context. Trigger: a member opens the Settings screen.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveSpaceSettings` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `SpaceSettings` | `Language: text`, `LanguageValid: yes or no`, `RetentionDays: text`, `RetentionValid: yes or no`, `RetentionMinimum: number`, `RetentionMaximum: number`, `Manageable: yes or no` |

Rules:

- Every member of the team space reads them (`IUserAuthorization.RequireTeamMember`); `Manageable` says whether who reads them has « Team context: Manage », the right of an administrator of the space ([roles](../space-roles/README.md)). Without it the screen shows the values and the action disabled, with the right missing.
- Both are read from `.foundry/config.yaml` by the YAML reader the runtime uses (gateway `ITeamFolderFilesGateway`, `ConfiguredSettings`), so the screen shows what the reception and the pull requests apply: an inline block (`traffic: {retentionDays: 14}`) reads 14, a tag (`!!int 30`) reads 30, an alias reads as the YAML reader resolves it.
- `Language` is the top-level key `prLanguage`, `en` when absent (§11 Languages); a value other than `fr` or `en` is given as written with `LanguageValid` no, so that it can be fixed.
- `RetentionDays` is the key `retentionDays` of the block `traffic`, `7` when absent (§11 Données, H3); a value that is not a whole number of days from `RetentionMinimum` (1) to `RetentionMaximum` (30) is given as written with `RetentionValid` no; so is a quoted one (`"9"`) or one followed by a word (`30 days`), which the reception reads as text and replaces with 7 days.
- The traffic reception applies the same bound ([traffic reception](../traffic-reception/README.md)): a retention marked not valid here is read as 7 days, and it is the one to fix in the folder.
- The outputs (zone 3) are read from what governs them, not from this read model: the repositories the space allows and an administrator bound to it ([Team folder editing](../team-folder-editing/README.md#show-the-editable-team-folder), `Repositories`), one GitHub or Azure DevOps pull request per allowed repository of that forge, and the ZIP, always offered (E1.5). Nothing there is changed from the screen.

Refusals: `NotATeamSpaceMember` (403) for anyone outside the team space; the screen always opens for a member, whatever `config.yaml` holds.

Observed: `SpaceSettings.Language` (`fr`), `.RetentionDays` (`30`), `.RetentionValid`.

## Revise the settings of the space

Context: Team context. Trigger: Proposal and decision, through the open host service `Foundry.Application.Shared.TeamContext`, before it previews or opens the change.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `TeamFolderRevisions` (settings) | `TeamSpaceId: TeamSpaceId`, `Language: text?`, `RetentionDays: text?` |
| Outcome | Read Model | `TeamFolderRevision` | `Path: text` (`.foundry/config.yaml`), `Current: text`, `Revised: text` |

Rules:

- Only the settings given change; one left out keeps its line, or its absence.
- A language is `fr` or `en`, else `PrLanguageNotSupported`. It is written on the top-level line `prLanguage:`, replaced in place, or added at the end of the file when the key is absent.
- A retention is a whole number of days from 1 to 30, else `RetentionDaysInvalid`, naming the bound it breaks: `at least 1 day`, `at most 30 days`, or both for what is not a whole number. It is written on the line `retentionDays:` of the block `traffic`, replaced in place; added as the first line of that block, at the indentation of its other lines, when the block lacks it; added with its block at the end of the file when there is no block `traffic`. A block written inline (`traffic: {…}`) cannot be changed line by line: `SettingNotEditable` (the key), and the team changes it in its folder.
- A value line holding more than the value and a comment (an anchor `&l fr`, a tag `!!int 30`, a second word `30 days`) cannot be changed line by line either: `SettingNotEditable`. A quoted value is replaced by the plain one.
- The revised text is read back by the YAML reader of the runtime (as a revised dictionary is, [team folder editing](../team-folder-editing/README.md#revise-a-file-of-the-team-folder)): unless it is one YAML document whose `prLanguage` and `traffic.retentionDays` read as intended (the given ones, the others as they were), it is `ConfigurationNotEditable` and nothing is prepared.
- Every other line stays byte for byte, line endings included. A team space without a `config.yaml` of its own is refused with `ConfigurationNotFound`, as for the confidence threshold.

Observed: `TeamFolderRevision.Revised` (`retentionDays: 14` in place of `retentionDays: 30`); the refusals and the bound they name.

## Preview and open the pull request of the settings

Context: Proposal and decision. Trigger: an administrator of the space presses « Save » on the Settings screen, then opens the pull request from its preview.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `PreviewTeamFolderChange` | `TeamSpaceId: TeamSpaceId`, `Edit: SpaceSettingsEdit (Language: text?, RetentionDays: text?)`, `Author: Reviewer` |
| Trigger | Command | `OpenTeamFolderPullRequest` | `TeamSpaceId: TeamSpaceId`, `Edit: SpaceSettingsEdit`, `Author: Reviewer`, `Base: RepositoryBranch` |
| Reads | Port | `IUserAuthorization.RequireChange`, `AdministeredTeamSpaces` | the right « Team context: Manage » |
| Then | Query | `TeamFolderRevisions` (settings) | to Team context |
| Outcome | Read Model | `TeamFolderChangePreview`, then `OpenedPullRequest` | as in [Team folder editing](../team-folder-editing/README.md) |

Rules:

- The settings decide for everyone who works in the space: the preview and the opening ask « Team context: Manage », checked by the use case before anything is read. A contributor is refused with `ContextManagementMissing`, naming the space; a reader with `ReaderMayNotChange`.
- Everything the [team folder edit](../team-folder-editing/README.md#preview-the-pull-request-of-a-change) does applies unchanged: one file, its line differences, the branch `foundry/config-<digest>`, the title and body in the space's pull request language, the strict no-secret check (E1.10, the configuration is never relaxed), `TeamFolderUnchanged` when no line changes, the repository the space allows checked before the forge is asked (§11 Isolation), `TeamFolderOutdated` when the base no longer holds the file as Foundry read it.
- One « Save » is one pull request holding every changed setting.
- Nothing is written in the team folder; the pull request is the record of the change.

Refusals: `ContextManagementMissing` (403), `ReaderMayNotChange` (403), `NotATeamSpaceMember` (403); those of `TeamFolderRevisions` (settings: `PrLanguageNotSupported`, `RetentionDaysInvalid`, `SettingNotEditable`, `ConfigurationNotEditable`, `ConfigurationNotFound`), plus those of the team folder edit. None prepares a pull request.

Observed: `TeamFolderChangePreview.Diff` (`- retentionDays: 30`, `+ retentionDays: 14`), `.Title`; on the forge the one file `.foundry/config.yaml`; on a refused value, no call to the forge.

## Show the Microcks Foundry reads

Context: entry point (the Foundry instance). Trigger: a member opens the Settings screen; zone 6 asks on its own, so that a Microcks that does not answer never holds the other zones back.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveMicrocksConnection` | none |
| Outcome | Read Model | `MicrocksConnection` | `Configured: yes or no`, `Url: text?`, `ServiceAccount: text?`, `Reachable: yes, no or unknown` |

Rules:

- The Microcks is the instance's (`foundry.microcks.url`), the one every space reads, with its read-only service account (`foundry.microcks.client-id`, none when Microcks is read anonymously). A team folder never redirects it: a space cannot point Foundry at another address (§11 Isolation).
- `Reachable` is the answer of the same check as the wellness probe (NFR-003), within `foundry.microcks.timeout`; unreachable is a state shown in zone 6, never a refusal; an address Foundry cannot ask (not a URL) is unknown, never a server error.
- Nothing about Microcks is changed from the screen: Foundry reads contracts and APIMetadata, it never triggers Microcks.

Observed: `MicrocksConnection.Reachable` yes, then no while Microcks is paused, `SpaceSettings` still answered.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Show the settings of the space | #198 AC-01 (§19 zones 3 to 5) |
| Revise the settings of the space | #198 AC-02, AC-03 (§10, §11 Données) |
| Preview and open the pull request of the settings | #198 AC-02 (E5.3, principle 1), #879 AC-02 (A2.2) |
| Show the Microcks Foundry reads | #198 AC-01 (§19 zone 6, NFR-003) |
