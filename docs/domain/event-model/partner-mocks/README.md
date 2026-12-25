# Mocks dedicated to partner companies

Each partner company an API is open to has a mock of its own, `<api>--<company>`, that serves the open part of the API
alone: neither what is masked, nor its examples, nor a name of a team. Foundry writes it from what the partners may read,
proposes it by a pull request to one git repository, the sandbox repository, and merges that pull request once its check
succeeds; the CI of that repository imports it into Microcks, or removes it. Foundry never writes to Microcks. The
« Partenaires » tab of the API tells where each mock stands (FR-604, FR-602, NFR-07).

Contexts: [Catalogue](../catalogue.md), which keeps the openings
([Openings of an API to partner companies](../partner-openings/README.md)), the masks
([Masks on an API for its partners](../partner-masks/README.md)) and the text of the contracts it read
([Operation page](../operation-page/README.md)). PRD: FR-604, FR-602, NFR-07.

```mermaid
timeline
  title Mocks dedicated to partner companies
  section Command
    DeclareSandboxRepository : an administrator gives Foundry the git repository the CI imports from
    ProjectPartnerMocks : the contract and the examples of each mock, written from the open part
    PublishPartnerMocks : the sandbox repository brought to these mocks, by pull requests
  section Query
    ReadPartnerMocks : where the mock of each company stands, in the « Partenaires » tab
    ReadSandboxRepository : the repository and its workflow, in the Administration
  section Read Model
    PartnerMocks : the mocks last written for a company
```

## Declare the sandbox repository

Context: Catalogue. Trigger: an administrator of the instance types the name of a repository the platform created, in
« Dépôt bac à sable » of the Administration (`PUT /api/admin/sandbox-repository`, `{ repository, forge }`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DeclareSandboxRepository` | `Id: SandboxDeclarationId`, `Repository: RepositoryName`, `By: PartnerDecider` |
| Reads | Port | `IUserAuthorization` | the caller administers the instance |
| Reads | Gateway | `ISandboxRepositoryForgeGateway.RequireRights`, `Read` | the rights of the application there, and the files of the default branch |
| State change | Journal | `ISandboxRepositoryJournalGateway.Record` | `SandboxRepository`: the repository, who and when |
| Refusal | Exception | `NotAnAdministrator` (403) | |
| Refusal | Exception | `SandboxForgeNotServed` (422) | `[forge]`: Azure DevOps, or no GitHub App on the instance |
| Refusal | Exception | `SandboxRepositoryNotReachable` (422) | `[repository]`: the application is not installed there |
| Refusal | Exception | `SandboxRightMissing` (422) | `[rights]`, each as the forge names it: `workflows: write` |
| Refusal | Exception | `SandboxRepositoryNotDedicated` (422) | `[what it holds]` |
| Refusal | Exception | `SandboxForgeUnavailable` (503) | `[forge]` |

Rules:

- **Dedicated.** The repository holds the mocks, `.github/`, and the files a repository is created with; Foundry removes
  from `mocks/` what is no mock.
- **The workflow is merged by a person.** Foundry proposes it, with the script it runs, in a pull request of its own that
  Foundry never merges; nothing else is proposed before. A newer version of it is proposed the same way, while the one in
  place keeps serving. Closed without a merge, a version is not proposed again.
- **One at a time.** The last declaration is in force. The former repository keeps its workflow: archive it, or it goes on
  removing what it does not hold.

## Write the mocks

Context: Catalogue. Trigger: the pass that writes the views of the partner companies, a minute apart by default.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectPartnerMocks` | `Pass: PassId` |
| Reads | Gateway | `IKeptCatalogueGateway`, `IKeptPartnerDecisionsGateway`, `IPartnerCompaniesGateway` | the APIs, the openings, the masks, the companies |
| Reads | Port | `IPartnerMockProjectionSources` | whether a repository is declared, the text of the contract, the names no partner reads |
| Domain | Value object | `PartnerMockName` | `<api>--<company>` |
| State change | Read Model | `PartnerMocks` | for each API: its version, `openapi.json`, `examples.yaml`, what they count, when it was asked for, the last decision taken into account |

Rules:

- **A white list.** The contract is written anew from the operations the partners read: their parameters, bodies and
  schemas, by the keywords that say their shape. No description, tag, server, security, callback nor extension is copied.
- **Verified examples only.** An example Foundry delivered, reviewed, that no mask hides; its masked fields are removed.
  One whose values name what is masked, a team, a repository, a service or another company is left out. None comes from the
  traffic.
- **A private API has no mock**, whatever its openings.
- **Never the former content for want of the new one.** A mock that cannot be written after a decision is dropped, and the
  sandbox repository loses it.

## Bring the sandbox repository to them

Context: Catalogue. Trigger: the same pass, next.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `PublishPartnerMocks` | `Pass: PassId` |
| Reads | Port | `IPartnerMockPublicationSources` | the repository, the mocks last written, the companies, the private APIs, the workflow |
| Reads | Gateway | `ISandboxRepositoryForgeGateway.Read` | `SandboxTree`: the files of the default branch; `SandboxProposal`: the pull request of the mocks |
| Domain | Value object | `SandboxChange` | what to write and to remove, the most 20 mocks and 200 files at once |
| State change | Gateway | `Propose`, `Merge`, `Close` | the one pull request from the branch `foundry/mocks` |

Rules:

- **One pull request.** Every change goes through the branch `foundry/mocks`, which a forge gives one open pull request:
  opened, rewritten when what is wanted changed, closed when nothing is left to change. Several replicas share it.
- **Merged only as Foundry wrote it.** Foundry merges the pull request it opened, when it changes exactly what is wanted
  now, every commit is Foundry's, and the check `foundry-mocks` succeeded on the very commit it names. A commit of someone
  else is written over.
- **What cannot be read stops, or removes.** The table below.

| What cannot be read | What happens |
| --- | --- |
| The journal of the openings and masks, or that of the companies | nothing is proposed; the next pass starts again |
| The forge | nothing is proposed nor merged; the next pass starts again |
| The names no partner reads, or the contract | the mock stays when nothing was decided since; else it is removed, at most 5 minutes later |
| Microcks | no mock is told imported nor removed |

The CI of the repository, delivered with Foundry (`foundry-mocks.yml`, `mocks.py`):

- on a pull request, without a secret: each file belongs to the mocks, each contract is OpenAPI 3 under its own name, runs
  no script, and holds the examples it was written with;
- on the default branch, and once an hour: removes from Microcks the mocks no longer there, then imports those served
  otherwise than they are written. It touches only the services that carry its label `foundry: partner-mock`.

## Read where the mocks stand

Context: Catalogue. Trigger: a person opens the « Partenaires » tab (`GET /api/portal/apis/{name}/partner-mocks`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadPartnerMocks` | `Api: ApiName` |
| Reads | Port | `IPartnerMockStandingSources` | the repository, the mocks last written, the services of Microcks |
| Outcome | Read Model | `PartnerMocksViewModel` | whether Microcks was read; for each company the mock, its standing, since when, and once imported its version, its operations and its examples |

Rule: a mock is `Imported` when Microcks serves that one version alone, with the contract last written, by its fingerprint,
and as many examples, and nothing was decided since. The standing is derived at each reading, never kept.

Observed: « mock Lumen Bank en attente · aucun dépôt bac à sable déclaré », « … en préparation · demandé le 2026-12-09
14:00 », « … importé · v2.3.0 · 2026-12-09 · 14 opérations · 12 exemples vérifiés », « … en cours de retrait · demandé le
2026-12-16 11:00 », then no line.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Declare the sandbox repository | #596 AC-01, AC-05 |
| Write the mocks | #596 AC-01, AC-02, AC-03, AC-04 |
| Bring the sandbox repository to them | #596 AC-01, AC-03, AC-04, AC-05; Q4 |
| Read where the mocks stand | #596 AC-01, AC-03, AC-04, AC-05; Q2 |
