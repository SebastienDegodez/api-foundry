# First launch

Stand-alone, a team space starts with a first launch (E5.6): its member names the repository and the files that hold its contracts, chooses how examples leave Foundry (pull requests on GitHub or a ZIP), connects Microcks or skips it, and leaves the AI on « none ». Foundry records these choices in the team space's own `.foundry/` folder; until then, nothing else is asked of the space. The person reaches it signed in with OIDC (PRD H12), and the team space is the one of their `groups` claim ([context-map.md](../../../architecture/context-map.md#team-spaces-and-identity)).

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
| Outcome | Read Model | `SetupOverview` | `TeamSpace: text`, `FirstLaunch: yes/no`, `Repository: text?`, `ContractFiles: text?`, `Delivery: one of pull-requests \| zip ?`, `MicrocksUrl: text?`, `WithoutMicrocks: yes/no`, `GitHubAppRequired: yes/no`, `Ai: one of none` |

`FirstLaunch` is yes for a team space whose `.foundry/` folder holds no `config.yaml` yet. A team space configured by hand in its repository (a `config.yaml` without the choices of a first launch) is not at its first launch and is never asked them. `WithoutMicrocks` is yes when the first launch skipped Microcks; the page then shows the banner « Working without Microcks ». `GitHubAppRequired` is yes only for the delivery `pull-requests`.

Observed: `SetupOverview.FirstLaunch`, `SetupOverview.WithoutMicrocks`, `SetupOverview.GitHubAppRequired`, `SetupOverview.Ai`.

## Find the contracts of a repository

Context: Test design. Trigger: the member filling the step « Contracts » of the first launch: a repository and a file pattern (`**/openapi.{yaml,json}`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `FindRepositoryContracts` | `TeamSpaceId: TeamSpaceId`, `Branch: RepositoryBranch`, `ContractFiles: ContractFilePattern` |
| Outcome | Read Model | `FoundContracts` | `Count: count`, `Paths: list of text` |

The files are those of the branch (`main`) whose path the pattern matches; `**/` also matches the root folder. The repository is read only when the team space may reach it (`RepositoryAccess`), or while the team space is at its first launch and is about to name it (§11 Isolation): any other repository finds no contract, so the answer never tells whether another team's repository exists.

Observed: `FoundContracts.Count`.

## Set up the team space

Context: Team context. Trigger: the member pressing « Finish setup ».

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `SetUpTeamSpace` | `TeamSpaceId: TeamSpaceId`, `Repository: RepositoryName`, `ContractFiles: ContractFilePattern`, `Delivery: DeliveryChannel`, `Microcks: MicrocksLink?` |
| Event | Domain Event | `TeamSpaceSetUp` | `TeamSpaceId: TeamSpaceId`, `Delivery: DeliveryChannel`, `WithoutMicrocks: yes/no` |
| Outcome | Read Model | `SetupOverview` | as in [Read the first launch](#read-the-first-launch), `FirstLaunch` no |

`TeamSpaceSetUp` is the fact the team folder records: `.foundry/config.yaml` gains the choices under its key `setup` (`contracts`, `delivery`, `microcks`, `traffic: skipped`, `ai: none`), the repository under `repositories` (so the space may read it, E1.1), and a seed when it had none (its team space name, so that generation works at once, E1.7). Microcks skipped, the folder gains a `.foundry/mappings.yaml` with an empty `traffic` section when it had none: without Microcks, flows reach their contract by `service.name` or by that file (§14). A team space set up by a first launch may run it again (« Connect Microcks » from the banner); the AI stays « none »: providers are enabled by an administrator.

Refusals: `TeamSpaceConfiguredInRepository` (409) for a team space whose `config.yaml` was written by hand; `ContractFilePatternInvalid` (400) for a blank pattern or one that is not a glob; `DeliveryChannelNotSupported` (400) for a delivery other than `pull-requests` or `zip`; `MicrocksAddressInvalid` (400) for a Microcks URL that is not an absolute `http` or `https` URL, or a service account left blank; `RepositoryLocationInvalid` (400). None changes state.

Observed: `SetupOverview.FirstLaunch` (no), `SetupOverview.WithoutMicrocks`, `SetupOverview.GitHubAppRequired`; the `setup` key and the `mappings.yaml` of the team folder.

## Rules

- Every query and the command take the caller's `TeamSpaceId`, resolved from the OIDC identity at the entry point; they read and write only that team space's folder (§11 Isolation).
- « ZIP only » asks for no GitHub App installation (`GitHubAppRequired` no); generation never needs an AI (§9: the deterministic chain).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Read the first launch | #64 AC-01, AC-02, AC-03 |
| Find the contracts of a repository | #64 AC-01 (example 1, « 3 contracts found ») |
| Set up the team space | #64 AC-01, AC-02, AC-03 |
