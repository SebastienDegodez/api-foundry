# API ownership

The repository belongs to the team: an administrator binds each repository to a team space (GitHub: `foundry.github.team-bindings`, Helm `teamSpaces.githubBindings`; Azure DevOps: `foundry.azure-devops.team-bindings`, Helm `teamSpaces.azureDevOpsBindings`; §11 Isolation), or attaches it from the Administration ([repositories of a team space](../space-repositories/README.md)). An API belongs to the team space an administrator assigned it to ([assignment of an API](../api-assignments/README.md)), else to the one bound to the repository its Microcks importer reads. Every team reads every API a team owns; only that team changes it — correcting its contract, proposing its examples (generated or from traffic), opening its pull request — and only that team sees its audit. An API imported without a repository, or from a repository no team is bound to, has **no owner** (« Sans propriétaire »): the company reads its name, its protocol, its version and its import date alone, and nobody changes it until an administrator of the instance assigns it to a team space or attaches its repository (see [« An API without owner »](#an-api-without-owner)). Microcks labels only filter the lists.

Contexts: [Team context](../teamcontext.md) (who owns a repository), [Test design](../design.md) (the owner of each API, the examples it proposes), [Contract governance](../contract.md) (the audit and the correction), [Traffic observation](../traffic.md) (through the candidates Test design draws from it). Tactical design: [teamcontext.md](../../../architecture/teamcontext.md), [design.md](../../../architecture/design.md), [contract.md](../../../architecture/contract.md). PRD: §11 Isolation, E1.1, E1.5, E1.9, E2.3, E5.6.

```mermaid
timeline
  title API ownership
  section Query
    ITeamSpaceRepositoryOwners : Team context, the team of a repository
    ListImportedApis : Test design, every API with its owner and labels
  section Command
    ProposeImportedApiExamples : refused for another team's API and for one without owner
    ProposeTrafficExamples : refused for another team's API
    AuditContracts : audits only the team's own APIs
    CorrectContract : refused once the API is another team's
  section Read Model
    OwnedApi : API, owner (teams, none or unknown), labels
    AuditOverview : the team's own contracts
```

## Tell the owner of a repository

Context: Team context. Trigger: Test design, through the open host service `Foundry.Application.Shared.TeamContext`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ITeamSpaceRepositoryOwners` | `Repository: RepositoryName?` |
| Reads | Gateway | `IInstanceBindings` | every binding of the instance, from its settings and from the decisions of its administrators, with the APIs assigned: `RepositoryOwners` (`TeamBinding`: `TeamSpace: TeamSpaceId`, `Scope: RepositoryScope`) |
| Outcome | Read Model | `ApiOwner` (shared kernel) | `Teams: list of TeamSpaceId` — empty: no owner; `Knowledge: known/unknown` (see « Tell the owner of each API ») |

Rules:

- GitHub names owners and repositories regardless of case: a binding, an allowed repository and an importer URL are compared in lower case (`Payments/*` covers `payments/order-api`). Azure DevOps names organizations, projects and repositories regardless of case too: its names stay as written, and a binding covers them whatever their case (`Contoso/*` covers `contoso/Payments/order-api`).
- An Azure DevOps binding names an organization (`contoso/*`), a project (`contoso/Payments/*`) or a repository (`contoso/Payments/order-api`); a binding of another number of segments than its forge names a repository by (`contoso/Payments` without `/*`, `owner/name/other` on GitHub) stops the start, naming its setting; on an Azure DevOps Server, its collection stands for the organization. A binding covers only the repositories of its own forge: `payments/*` on GitHub never covers `payments/order-api/order-api` on Azure DevOps.
- The narrowest binding wins: a repository bound by name (`payments/order-api`) belongs to that team even when another team holds its owner (`payments/*`). Two teams bound as narrowly both own it (an administrator's overlap; both may change the API).
- No repository, or no binding naming it: no owner. Deny by default still holds for reading a repository (`ITeamBindings`): ownership unlocks no read.

## Tell the owner of each API

Context: Test design (`IOwnedApis` of `Foundry.Application.Design`, published as `IDesignOwnedApis` in `Foundry.Application.Design.Published`). Trigger: any list or change of an API.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListImportedApis` | — |
| Reads | Gateway | `IMicrocksContractsGateway.ImportedApis` | `ImportedApi`: `Api: ApiIdentity`, `Repository: RepositoryName?` (the repository of its main artifact's importer), `Labels: list of text` (`key=value`), `Unlinked repositories: list of RepositoryName` (importers that lost their link and may import it) |
| Reads | Query | `ITeamSpaceRepositoryOwners` | as above |
| Outcome | Read Model | `ImportedApis` | `Apis: list of OwnedApi` (`Api: ApiIdentity`, `Owner: ApiOwner`, `Labels: list of text`) |

Rules:

- Every REST API Microcks imported is listed, whatever its owner: every team reads every API a team owns, but one private to another team, which is answered as absent ([visibility](../api-visibility/README.md#hide-a-private-api-from-the-other-teams)). One without owner is listed by its name and its version, without its labels.
- **One owner per name.** The owner of an API is the one of its most recent version, whatever its protocol, as the catalogue ranks the versions (`ImportedVersion.Precedence`): every version Microcks holds has it, and so has a version it does not hold yet.
- An API assigned to a team space belongs to it alone, and none of the rules below is asked: not even an importer that lost its link makes its owner unknown (`AssignedApis.OwnerOf`, `ITeamSpaceRepositoryOwners`).
- The repository is read from Microcks' importer jobs (`GET /api/jobs`: `repositoryUrl`, `serviceRefs`, `active`), only a job of a main artifact: a job of a secondary artifact (an APIExamples or APIMetadata file another team adds) never decides the owner. The active main-artifact jobs decide; when none of them names a repository, the switched-off ones do, so switching off an importer to stop its refresh never leaves the API without owner. When several of them name the API, every team that owns one of their repositories owns it (as for two equally narrow bindings); it has no owner only when no main-artifact importer names a bound repository. The URL names a GitHub repository in the forms GitHub gives a file (`www.github.com` read as `github.com`, the scheme's default port written or not) (`raw.githubusercontent.com/owner/name/…`, `github.com/owner/name/raw|blob/…`, the REST API `…/repos/owner/name/contents/…` of `foundry.github.url`, a GitHub Enterprise Server's web host). It names an Azure DevOps repository in the forms Azure DevOps gives a file: `dev.azure.com/organization/project/_apis/git/repositories/name/items?path=…` (with `versionDescriptor…`, `api-version`), `dev.azure.com/organization/project/_git/name?path=…`, the legacy `organization.visualstudio.com/project/_git/name` (an optional `DefaultCollection` segment) and its `_apis` form, and the same forms under the Azure DevOps Server of `foundry.azure-devops.url` (same host and port, under its path: `https://server/tfs/collection/project/_git/name`). Hosts are read in lower case, `www.` dropped, the scheme's default port written or not. The path is normalized first, as the forge resolves it when Microcks fetches the file, on both forges: a `.` or `..` segment left over (written or percent-encoded) names none, so a team cannot name its own repository in a URL that fetches another team's file; each segment is then percent-decoded apart, so an encoded `/` stays inside one segment and is no git name. A name that is not a git name (a project with a space, not supported yet), a repository given by its id (a UUID says nothing of the organization or project holding it), or the short form `organization/_git/name`, names none. Any other URL (GitLab, a plain HTTP server) names none: the API has no owner. An importer that names no repository is logged once as a warning (its name and why, never its URL, which may carry a token).
- An importer that lost its link never leaves an API without owner nor makes it another importer's (fail closed). Before each import, Microcks forgets the services a job imported and names them again only once the import succeeds: a failed import (repository or token unreachable, on its scheduled refresh every even hour or when started by hand) leaves the job with its `repositoryUrl`, a `lastImportError` and no `serviceRefs`, while the services stay. Only a main-artifact job with a `lastImportError` and no `serviceRefs` is unlinked, whether still active or switched off since: an importer created and never run has no error and changes nothing, so creating an importer never takes an API from anyone. It may import the services whose `sourceArtifact` is the artifact name Microcks gives its URL (what follows its last `/`); when no service has that name, it changes nothing and is logged. An API that no linked importer gives to a team, and that such a job of a bound repository may import, has an **unknown owner**: no team changes it (refused with `ApiOwnerUnknown`, 403) until the importer imports again. When the failed importer is active, a switched-off importer of the API never decides its owner in its place: its repository counts as unlinked too, so the API is of unknown owner when any of these repositories is bound, and without owner only when none is (a failed importer of an unbound repository never takes from a team an API a stopped importer gives it). An API that a linked active importer gives to a team keeps that team; an unlinked importer of an unbound repository changes nothing; an API no failed importer of a bound repository may import stays without owner. The job is logged once as a warning, by its name only.
- What an unknown owner admits: no team. The API stays in the list of the APIs of Microcks (`GET /api/microcks/apis`) and its contract is read there (`GET /api/microcks/apis/{name}/{version}`), but every listing and audit that keeps only the APIs a team's owner admits hides it from every team: the audit (`AuditContracts`, `OwnedAuditLists`), the contract sources (`ListContractSources`), the flows bound to contracts (`TrafficFlows`), the contract coverage (`MeasureContractCoverage`) and the field divergences (`ListFieldDivergences`).
- Accepted trade-offs. (a) The link is the file name: Microcks names a service's `sourceArtifact` `url.substring(url.lastIndexOf('/') + 1)` of its importer's URL, query string included, and Foundry compares it the same way (checked in Microcks' code); GitLab's naming from a response header is not covered (a GitLab importer names no repository anyway). (b) A failed importer of a bound repository freezes every API whose `sourceArtifact` has its file name (`openapi.yaml` shared by several repositories): fail closed, a loss of availability only, until the importer imports again.
- A contract read in the team's bound repository belongs to the team that repository is bound to (the same rule): `TeamContract.Owner`.
- Labels are the service's Microcks `metadata.labels`; they never decide an owner. The labels `foundry-service-name`, `foundry-service-host` and `foundry-service-version` bind a flow to its API ([Flow binding](../flow-binding/README.md), E2.4), within the APIs the team owns.

Observed: per API, its owner teams, `common`, `mine`, `changeable` for the caller's team, its labels (`GET /api/microcks/apis`); `common` says that no team owns it (the name of the field is kept for its readers); an API of unknown owner has no owner team and is not `common`.

## An API without owner

Trigger: a person, an agent or a pipeline reads an API no team owns, or tries to change it.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | every read of the catalogue, of an API, of its contract, of its changes, of its mock | `Api: ApiName` |
| Reads | Rule | `ApiOwner.RequireOneOf` (shared kernel), `InternalCatalogue.WithoutDetailOfTheUnowned` (Catalogue) | the owner as it is now, whatever the last pass kept |
| Outcome | Read Model | `CatalogueApiViewModel`, `ApiOperationViewModel`, `CatalogueResultViewModel` | the name, the protocol, the version, the import date, « Sans propriétaire » |
| Refusal | Exception | `ApiWithoutOwner` (403) | `[api]`: « api-stock has no owner » (FR: « api-stock n'a pas de propriétaire ») |

Rules:

- **Four facts.** The card, the page of the API, its Markdown, `llms.txt`, `foundry apis`, the search and the tool `search_apis` of API Foundry MCP say its name, its protocol, its version and its import date, and that it has no owner; the card leaves the import date to the page. No description, label, operation, field, audit, divergence, example, proposed contract, address of the mock or of the recette: Foundry keeps them for the day a team owns it. Microcks still answers its mock.
- **Everything else is refused**, with one reason: the page of an operation, the contract (also by the direct address of a version), the changes, the clients and their updates, the migrations, the subscriptions, the call of `foundry call`, the trial of the mock, the recette address, the visibility, the openings and masks, the release calendar, the generation, the correction and the proposals. A refused subscription keeps nothing. The CI of its SDK repository reads its contract no more than a person (`SdkContractReserved`). The refusal is decided by the use case; the screens only offer nothing.
- **Found by its name only.** The search never answers one of its operations or fields, which would tell its detail.
- **Counted, not detailed.** It counts among the APIs of the catalogue, never among « API avec propriétaire »; it enters neither « Changements récents », nor a state filter, nor the traffic lists, the coverage, the divergences and the audits of a team.
- **Nobody is above the rule**: an administrator of the instance reads the same page, and assigns it from « Affectation des API » ([assignment of an API](../api-assignments/README.md)). A team asks for it from this page ([claim](../api-claims/README.md)). A new version imported without repository changes the version shown, not the owner.
- **Nothing outside the company** (NFR-P07). For a partner company and for whoever is not signed in, an API without owner answers as one that does not exist: page, operation, client contract, changes, notices, search, `llms.txt`, Markdown. `ApisShownOutside` (Catalogue) lists the APIs that may be shown, and the views written by the passes are read through it at each request: an API it does not hold is not shown. The openings, the masks and the visibility are kept, and count again once a team owns the API. The [mocks of the partners](../partner-mocks/README.md) stay served by Microcks. One of unknown owner stays shown. A migration guide whose text names it is withheld, from the next pass on.
- **Private first.** A private API that loses its last owner stays hidden from every team, as an API that does not exist; the administrators see it in the list of the assignments.
- **At once.** Assigned, or its repository attached, it shows its detail and its team changes it from the next request on, without waiting for a pass.
- **A proposal opened before goes no further.** Its team still reads it, rejects its examples and withdraws an automatic acceptance; it no longer accepts, corrects or approves it, writes its pull request nor opens it (`ApiWithoutOwner`), and an automatic merge that awaits stops (`not-team-api`). It goes on once a team owns the API.
- **While the owners cannot be read** (a damaged line in the journal of the assignments or of the repositories), Foundry no longer tells which API has no owner: the owner of each is unknown, so its detail is read again until the line is repaired. No API is proposed on, nor corrected; a private one stays hidden. Nothing is shown to the partners nor to the people who are not signed in.
- **The command line on its own files.** `foundry generate` and `foundry audit` read a local file, or Microcks itself (`microcks:`), and write local files: they ask no Foundry server, propose nothing and ask no owner. Microcks serves its contracts to whoever reaches it.

## Propose the examples of an API

Trigger: the person generates the examples of an API Microcks imported (Generate screen), or opens its traffic candidates (Sources screen).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProposeImportedApiExamples` | `ProposalId: text`, `TeamSpaceId: TeamSpaceId`, `Api: ApiIdentity`, `Techniques: list of Technique` |
| Trigger | Command | `ProposeTrafficExamples` | as in [Traffic reception](../traffic-reception/README.md) |
| Trigger | Command | `GenerateExamples` through `ProposeContractExamples` | an uploaded contract (E1.1): checked against the owner Microcks gives its API |
| Trigger | Command | `GenerateExamplesFromScenarios` through `ProposeScenarioExamples` | a contract and its Gherkin scenarios (E1.3): same check |
| Trigger | Command | `ProposeRepositoryContractExamples` | `ProposalId`, `TeamSpaceId`, `Location: ContractLocation`, `Techniques`: the contract a repository branch holds, checked against the owner of the repository |
| Reads | Query | `ListImportedApis` / `ListTeamContracts` | the API's owner |
| Outcome | Command | `GenerateExamples` → `SubmitProposal` | the proposal, as before |

Refusals (no state change, no event):

- `RepositoryOwnedByAnotherTeam` (`Repository: RepositoryName`, `Owner: ApiOwner`): the repository is bound to another team, whatever the asking team's own settings list. HTTP 403, « The repository payments/order-api belongs to the team orders-team: only its team proposes examples of its contracts and opens pull requests onto it » (FR: « Le dépôt payments/order-api appartient à l'équipe orders-team : seule son équipe propose les exemples de ses contrats et y ouvre des pull requests »). A repository the team's settings do not list is still refused first, as absent (§11 Isolation).

- `ApiOwnedByAnotherTeam` (`Api: ApiIdentity`, `Owner: ApiOwner`): the API belongs to another team. HTTP 403, « Shop API 1.0 belongs to the team shop-team: only its team changes it » (FR: « Shop API 1.0 appartient à l'équipe shop-team : seule son équipe la modifie »). The screens disable the action and say so beside the API before any call. A contract sent under the name of an API private to another team is not refused: it gets its proposal, as under a name no API bears ([visibility](../api-visibility/README.md#hide-a-private-api-from-the-other-teams)).
- The check of a contract the team brings is a courtesy, not the barrier (a file can rename its API): the barriers are the team-scoped proposal space (P-I4) and the repository owner check of `OpenPullRequest`.
- A contract the team brings whose API, by its name, Microcks does not hold is the team's own file. A new version of an API it holds follows the owner of that API: a new number opens nothing. A Microcks that does not answer does not stop a file from being proposed (Foundry works without Microcks, E1.1); the proposal then goes no further when the catalogue shows its API without owner, and its pull request is checked against the repository's owner.
- `ApiWithoutOwner` (`Api: ApiName`): no team owns the API. HTTP 403, « api-stock has no owner » (FR: « api-stock n'a pas de propriétaire »); no proposal is created, and the contract is not even read.

## Open a pull request only onto one's own or an unbound repository

Context: Proposal and decision. Trigger: « Open PR ».

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `OpenPullRequest` | `ProposalId`, `TeamSpaceId`, `Base: RepositoryBranch` |
| Reads | Query | `ITeamSpaceRepositoryOwners` | the owner of the base repository |
| Outcome | Domain Event | the pull request opened, as before | only when the owner admits the team |

Refusals: an API no team owns any more, `ApiWithoutOwner` (403); a repository the team's settings do not list, `ForgeRepositoryNotFound` (as before); then a repository bound to another team, `RepositoryOwnedByAnotherTeam` (403); nothing is approved.

## Audit and correct only one's own APIs

Context: Contract governance. Trigger: « Run audit », the Audit list, « Corrected version ».

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AuditContracts` | `TeamSpaceId` |
| Reads | Query | `ListTeamContracts` | each `TeamContract` with its `Owner` |
| State change | Domain Event | `ContractAudited` | only for the contracts whose owner admits the team |
| Outcome | Read Model | `AuditOverview` | each `AuditSummary` of the team's own contracts |
| Trigger | Query | `CorrectContract` | refused with `ContractAuditNotFound` when the contract is no longer the team's (an importer moved it since the audit): its audit is no longer the team's to read |

Rules:

- Another team's API, or one without owner, is never audited for this team: its audit does not exist here, so reading it answers `ContractAuditNotFound` (404), as for any audit of another team space.
- The saved audits are checked again each time they are read (`OwnedAuditLists`): an audit of a Microcks API is listed, and its findings read, only while its current owner admits the team. An API whose importer moved to another team, or that Microcks no longer holds, stops showing its audit; its findings answer `ContractAuditNotFound` (404), and the correction is refused the same way. An audit of a repository contract is checked against the repository it was read from, which the store keeps with the audits of git (`IContractAuditsGateway.ReadFrom`): it is shown only while that repository is still the team's declared one and its owner admits the team. A repository since bound to another team hides its audits, and so does a team that declared another repository whose contracts could not be read yet: an audit of one repository is never listed, read nor corrected as another's.
- An audit of an API without owner is never listed, as the catalogue tells it (`IUnownedApis`), whether Microcks answers or not.
- While Microcks does not answer, the list keeps the team's other last audits (made when they were the team's); their findings fail closed (`MicrocksUnavailable`, 503).
- The preview, the compatibility check and the pull request of a correction all go through `CorrectContract`: none of them reaches another team's API.

## Filter the lists

Trigger: the Generate screen's list of the APIs of Microcks, the Sources screen's candidates.

Rules (the page applies them to what Foundry answers; it never decides an owner):

- « My APIs » (default): the APIs the team may change, its own. « APIs without owner »: those no team owns, so that nobody misses them. « All APIs ». « Label `key=value` »: one per Microcks label the listed APIs carry.
- Another team's API shows « belongs to shop-team » and its actions disabled; an API without owner shows « no owner », who gives it one, and its actions disabled; an API of unknown owner shows « owner unknown », why, and its actions disabled.

## Traceability

| Slice | Request and acceptance criteria |
| --- | --- |
| Tell the owner of a repository | Sebastien, 2026-12-03: « Le repos est à l'équipe » (api-ownership.feature S6) |
| Tell the owner of each API | Sebastien, 2026-12-03: every team sees every API (S1, S6, S9) |
| Propose the examples of an API | only the owner modifies; an API without owner by nobody (S2, S3, S7, S8; traffic-reception.feature S5; github-repositories.feature S8, S9) |
| Open a pull request only onto one's own or an unbound repository | github-repositories.feature S7 |
| Audit and correct only one's own APIs | the audit visible to its owner only (S4, S5) |
| An API without owner | PRD-access A4.2, A5.2; PRD-portal P1.1, P1.2; Sebastien, 2026-12: it replaces the « common API » rule (apis-without-owner.feature); #928: nothing outside the company (outside-without-owner.feature) |
| Filter the lists | the label only filters: « My APIs », by label, « All » |
| Tell the owner of each API (an importer that lost its link) | review finding, fail closed on team isolation: a failed re-import never leaves an API without owner (api-owner-unknown.feature S1 to S5) |
