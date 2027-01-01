# First launch

Stand-alone, a team space starts with a first launch (E5.6): its member names the forge (GitHub or Azure DevOps), the repository and the files that hold its contracts, chooses how examples leave Foundry (pull requests on that forge or a ZIP), connects Microcks or skips it, and leaves the AI on « none ». Foundry records these choices in the team space's own `.foundry/` folder; until then, nothing else is asked of the space. The person reaches it signed in with OIDC (PRD H12), and the team space is the one of their `groups` claim ([context-map.md](../../../architecture/context-map.md#team-spaces-and-identity)).

Contexts: [Team context](../teamcontext.md), [Test design](../design.md). Tactical design: [teamcontext.md](../../../architecture/teamcontext.md), [design.md](../../../architecture/design.md). PRD: E5.6 (FR-506), §11 Isolation (NFR-001), §10, §14 (H12, flow → contract mapping).

```mermaid
timeline
  title First launch
  section Command
    SetUpTeamSpace : the choices of the first launch
  section Query
    RetrieveTeamSetup : raises no event
    FindRepositoryContracts : raises no event
  section Event
    TeamSpaceSetUp : the team space is operational
  section Read Model
    SetupOverview : first launch or not, contracts, delivery, Microcks, AI
    FoundContracts : the contract files a pattern finds
```

## Read the first launch

Context: Team context. Trigger: a member opening the web page stand-alone; the page shows the first launch while the team space has none recorded, the screens of the team space otherwise.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveTeamSetup` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `SetupOverview` | `TeamSpace: text`, `FirstLaunch: yes/no`, `Forge: one of github \| azure-devops ?`, `Repository: text?`, `ContractFiles: text?`, `Delivery: one of pull-requests \| zip ?`, `MicrocksUrl: text?`, `WithoutMicrocks: yes/no`, `GitHubAppRequired: yes/no`, `Ai: one of none` |

`FirstLaunch` is yes only for a team space whose `.foundry/` folder holds no `config.yaml` yet. A team space configured by hand in its repository (a `config.yaml` without the choices of a first launch) is not at its first launch and is never asked them. `WithoutMicrocks` is yes when the first launch skipped Microcks; the page then shows the banner « Working without Microcks ». `GitHubAppRequired` is yes only for the delivery `pull-requests` to a GitHub repository: on Azure DevOps, Foundry opens pull requests with the token an administrator configured (E1.5).

Observed: `SetupOverview.FirstLaunch`, `SetupOverview.WithoutMicrocks`, `SetupOverview.GitHubAppRequired`, `SetupOverview.Ai`.

## Find the contracts of a repository

Context: Test design. Trigger: the member filling the step « Contracts » of the first launch: a repository and a file pattern (`**/openapi.{yaml,json}`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `FindRepositoryContracts` | `TeamSpaceId: TeamSpaceId`, `Branch: RepositoryBranch`, `ContractFiles: ContractFilePattern` |
| Outcome | Read Model | `FoundContracts` | `Count: count`, `Paths: list of text`, `Truncated: yes/no` |

The files are those of the branch (`main`) whose path the pattern matches; `**/` also matches the root folder. They are listed on GitHub (its tree) or on Azure DevOps (its items, folders left out), the forge being GitHub unless the member chose Azure DevOps. The repository is read only when an administrator bound it to the team space (the instance setting `foundry.github.team-bindings`, an owner `payments/*` or a repository `payments/order-api`; `foundry.azure-devops.team-bindings` on Azure DevOps, §11 Isolation). Deny by default: the first launch itself unlocks nothing. A repository outside the binding is refused with `RepositoryNotReached` (404) exactly like one the forge does not know, with no path listed, so the answer never tells whether another team's repository exists. `Truncated` is yes when GitHub listed only part of the tree, or when Foundry stopped at its bound of entries read (on Azure DevOps, only that bound): the count may then be short.

Refusals: `RepositoryNotReached` (404); `ContractFilePatternInvalid` (400), also for a pattern longer than 200 characters, with more than 8 wildcards, or standing for more than 16 globs once its groups `{a,b}` are expanded. A path longer than 1,024 characters is never counted.

Observed: `FoundContracts.Count`, `FoundContracts.Truncated`.

## Set up the team space

Context: Team context. Trigger: the member pressing « Finish setup ».

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `SetUpTeamSpace` | `TeamSpaceId: TeamSpaceId`, `Author: SetupAuthor`, `Repository: RepositoryName`, `ContractFiles: ContractFilePattern`, `Delivery: DeliveryChannel`, `Microcks: MicrocksLink?` |
| Event | Domain Event | `TeamSpaceSetUp` | `TeamSpaceId: TeamSpaceId`, `Delivery: DeliveryChannel`, `WithoutMicrocks: yes/no` |
| Outcome | Read Model | `SetupOverview` | as in [Read the first launch](#read-the-first-launch), `FirstLaunch` no |

`TeamSpaceSetUp` is the fact the team folder records: `.foundry/config.yaml` gains the choices under its key `setup` (`contracts`, `delivery`, `microcks`, `traffic: skipped`, `ai: none`), the repository under `repositories` (so the space may read it, E1.1; a new run replaces the repository of the previous run rather than adding to it), and a seed when it had none (its team space name, so that generation works at once, E1.7). Microcks skipped, the folder gains a `.foundry/mappings.yaml` with an empty `traffic` section when it had none: without Microcks, flows reach their contract by `service.name` or by that file (§14). A team space set up by a first launch may run it again (« Connect Microcks » from the banner); the AI stays « none »: providers are enabled by an administrator.

Each run is journaled beside the decisions (§11 Audit), before the team folder is written, so no setup is ever written without its line: who (`SetupAuthor`, the OIDC principal), when, and what (repository, contract files, delivery, Microcks URL or skipped), one line in `<decisions directory>/<team space>/setups.jsonl`, or a row of the instance's database with the `sqlite` storage mode.

Refusals: `TeamSpaceConfiguredInRepository` (409) for a team space whose `config.yaml` was written by hand; `RepositoryNotReached` (404) for a repository outside those an administrator bound to the team space; `ContractFilePatternInvalid` (400) for a blank pattern or one that is not a glob; `DeliveryChannelNotSupported` (400) for a delivery other than `pull-requests` or `zip`; `MicrocksAddressInvalid` (400) for a Microcks URL that is not an absolute `http` or `https` URL, or a service account left blank; `RepositoryLocationInvalid` (400). None changes state. `TeamFolderNotWritable` (503) when the `.foundry` folder cannot be written: the run is in the journal already, and `config.yaml` may be written when `mappings.yaml` alone is not.

Observed: `SetupOverview.FirstLaunch` (no), `SetupOverview.WithoutMicrocks`, `SetupOverview.GitHubAppRequired`; the `setup` key and the `mappings.yaml` of the team folder.

## Rules

- Every query and the command take the caller's `TeamSpaceId`, resolved from the OIDC identity at the entry point; they read and write only that team space's folder (§11 Isolation).
- A user who may change the team space runs the first launch ([roles](../space-roles/README.md)); the others are refused with `ReaderMayNotChange` or `NotATeamSpaceMember` (403). Running it again changes settings already made: it asks « Team context: Manage », else `ContextManagementMissing` (403).
- The repositories a team space may use are an administrator's instance setting, never the member's choice: the first launch picks one of them (§11 Isolation).
- The configuration is written atomically (a temporary file in the same folder, then moved), one write at a time per team space; a `.foundry` folder or `config.yaml` that is a symbolic link, or whose real path leaves the team space's folder, is treated as configured in the repository and never written. So is a `config.yaml` that is present but empty, not YAML or not a mapping: only a missing `config.yaml` is a first launch, so a hand-written file with a typo is refused (409) rather than overwritten.
- « ZIP only » asks for no GitHub App installation (`GitHubAppRequired` no); generation never needs an AI (§9: the deterministic chain).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Read the first launch | #64 AC-01, AC-02, AC-03 |
| Find the contracts of a repository | #64 AC-01 (example 1, « 3 contracts found ») |
| Set up the team space | #64 AC-01, AC-02, AC-03 |
| Find the contracts of a repository, Set up the team space (Azure DevOps) | E5.6, E1.1, E1.5; decision of 2026-12-03 « Azure DevOps treated like GitHub » (no issue): a declared Azure DevOps repository is counted, audited and listed like a GitHub one |
