# Mocks dedicated to partner companies

Each partner company an API is open to has a mock of its own, `<api>--<company>`, that serves the open part of the API
alone: neither what is masked, nor its examples, nor a name of a team. Foundry writes it from what the partners may read,
proposes it by pull requests to one git repository, the sandbox repository, and merges each once its check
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
- **An API that loses its owner keeps its mocks.** They stay served as they are, and the loss writes nothing in the repository; the
  portal of the partner no longer shows the API.
- **An API deleted from the catalogue keeps its mocks as they are** ([deletion](../api-deletion/README.md)). A version imported meanwhile
  writes nothing and proposes nothing; the first pass after a restoration catches up.
- **The workflow is merged by a person.** Foundry proposes it, with the script it runs, in a pull request of its own that
  Foundry never merges; nothing else is proposed before. A newer version of it is proposed the same way, while the one in
  place keeps serving. Closed without a merge, a version is not proposed again.
- **One at a time.** The last declaration is in force. One that can no longer be read is told in the Administration, and
  put right by declaring the repository again; nothing is proposed meanwhile. The former repository keeps its workflow: archive it, or it goes on
  removing what it does not hold.

## Write the mocks

Context: Catalogue. Trigger: the pass that writes the views of the partner companies, a minute apart by default.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectPartnerMocks` | `Pass: PassId` |
| Reads | Gateway | `IKeptCatalogueGateway`, `IKeptPartnerDecisionsGateway`, `IPartnerCompaniesGateway` | the APIs, the openings, the masks, the companies |
| Reads | Port | `IPartnerMockProjectionSources` | whether a repository is declared, the text of the contract and what tells it changed, the names no partner reads |
| Domain | Value object | `PartnerMockName` | `<api>--<company>` |
| State change | Read Model | `PartnerMocks` | for each API: its version, `openapi.json`, `examples.yaml`, what they count, when it was asked for, the last decision taken into account, the contracts written since that decision; and the print of what they were all written from |

Rules:

- **A white list.** The contract is written anew from the operations the partners read: their parameters, bodies and
  schemas, by the keywords that say their shape. No description, tag, server, security, callback nor extension is copied.
- **Verified examples only.** An example Foundry delivered, reviewed, that no mask hides; its masked fields are removed,
  each compared by its path in the response it really answers (its status, then its range, then the default), and an
  example whose place cannot be decided, as a body that is not JSON of a response with a masked field, is left out. So is one whose
  body is not the JSON the contract says, cut or with a member written twice, masked field or not.
  One whose values name what is masked, a team, a repository, a service or another company is left out. None comes from the
  traffic.
- **The values of the dictionary are served.** An example whose values come from the business dictionary of the team is in
  the mock as it is in the page of the partner. The page names it and shows no value; the mock answers with them.
- **Internal names.** A property or a media type that names a team, a repository, a service or another company is withheld
  or written as `application/json`. A path, an `operationId`, the name of a parameter and that of a field of a request stay:
  the partner portal shows them already.
- **Names of the schemas.** A schema keeps its name, unless it cites a team, a repository, a service, another company, a
  masked field or operation, or a schema that only something masked, or a field withheld for its name, uses. A word the partner reads anyway withholds nothing, in
  the singular or in the plural: in a path, an `operationId`, a tag, a field, a parameter, the name of the API; not in the verb of an operation. So
  `OrderRequest` stays when the only operation that gives an `Order` is masked, since `/orders` is read. A schema nobody
  uses, or that a `mapping` alone names, withholds nothing.
- **Names of the places.** The name withheld is replaced by the one of its place, made of what the partner reads:
  `Schema_RefundsCreateResponse201` for the answer 201 of `refunds.create`, `Schema_Refund_Owner` for the field `owner` of
  `Refund`. The schema is written once for each parameter, body, response or schema that uses it, under its first place
  there: an error shared by the answers 404 and 422 gives two types. Masking another operation does not change that name,
  but removing `owner` renames the type a field `approver` of `Refund` shares with it. A name longer than 100 characters
  keeps its end, after a print of the whole.
- **A mock does not swell.** When the schemas so written would take more than three times the length of the contract of the
  API, or make the mock larger than one may be, each is written once for the whole contract, under its first place in it:
  masking the operation that gives the name then changes it. A small contract reaches it when many operations share many
  schemas that lead to one another, each with a name withheld.
- **Names a client could not tell apart.** Two schemas the partner receives whose names differ by their case or a separator
  alone, `Refund` and `refund`, are both named by their place, since a generator would write one type for the two. So is a
  name that starts with `Schema`, or that no component may bear (a space, an accent). Schemas at one place, as the members
  of a `oneOf`, follow in their order (`_or2`). No title, discriminator nor mapping is copied, and a schema with a masked
  field is written in place, without a name.
- **What a mask cannot reach is served.** A mask names the fields of the first media type of a body, those of `allOf`
  included. The members of a `oneOf` or an `anyOf`, the fields of `additionalProperties`, those of another media type and of
  an array at the root cannot be masked, and are served: mask the operation when one must stay internal.
- **No contract opened for nothing.** The print of the pass of the catalogue, the contracts kept, the verified examples, the
  decisions, the companies and the names of the teams is kept with the mocks of each company. While each print is that of what a
  pass reads, by any replica, it opens no contract and writes nothing; mocks another replica dropped, or lost, are written again.
- **A private API has no mock**, whatever its openings.
- **An API [assigned](../api-assignments/README.md) to another team space keeps its mocks**: what is open follows the API, and the new
  space alone opens and masks. The identifier of that space becomes a name no partner reads, and the mocks are written again without
  it at the next pass; it stays one once the assignment is withdrawn.
- **Never the former content for want of the new one.** A mock that cannot be written after a decision is dropped, and the
  sandbox repository loses it.

## Bring the sandbox repository to them

Context: Catalogue. Trigger: the same pass, next.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `PublishPartnerMocks` | `Pass: PassId` |
| Reads | Port | `IPartnerMockPublicationSources` | the repository, the mocks last written, the companies, the private APIs, the workflow |
| Reads | Gateway | `ISandboxRepositoryForgeGateway.Read` | `SandboxTree`: the files of the default branch; `SandboxProposal`: each pull request of the mocks, and how it stands |
| Domain | Value object | `SandboxChange` | what to write and to remove, at most 20 mocks written and 200 files removed at once |
| State change | Gateway | `Propose`, `Merge`, `Close` | a pull request from `foundry/mocks-removed`, `foundry/mocks`, or `foundry/mock-<name>` |

Rules:

- **The removals apart, and first.** They go through the branch `foundry/mocks-removed`, the mocks to write through
  `foundry/mocks`. A forge gives a branch one open pull request: opened, rewritten when what is wanted changed, closed when
  nothing is left to change.
- **A refused mock delays no other.** When its check refuses the pull request of the mocks, each of them gets its own,
  `foundry/mock-<name>`, ten at most: the right ones are merged, the refused one stays open.
- **The former version of a refused mock goes only when a decision is newer.** Its contract is then none of those written
  since the last decision, and it may serve what was masked: it is removed, whether the mock has a pull request of its own or
  comes past the ten. When only a new version is refused, the former one stays served, and the tab says « en préparation ».
- **A check that did not succeed is asked again.** Red, cancelled or timed out, the same change is proposed again: a removal
  5 minutes later, a mock 30 minutes later. No decision waits for a person because of it.
- **Merged only as Foundry wrote it.** Foundry merges a pull request, whoever opened it, when it changes exactly what is
  wanted now, every commit is Foundry's, and the check `foundry-mocks` succeeded on the very commit it names. A commit of
  someone else is written over, a draft replaced; a pull request from a fork is not looked at.
- **A refused merge is told.** One the forge refuses twice at the same commit is written once in the log, with its reason,
  and the Administration shows it waiting, as one whose check is red.
- **One replica at a time** writes the mocks and brings the repository to them.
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
