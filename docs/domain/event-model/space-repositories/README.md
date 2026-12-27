# Repositories of a team space

An administrator of the instance attaches a repository to a team space, or detaches it, from the Administration: the APIs imported
from it belong to the space from the next request on, without touching the settings of the instance nor restarting Foundry. Each
decision is an entry of a journal: who, when, which repository, which space (principle 7 of the access PRD). The settings
(`teamSpaces.githubBindings`, `teamSpaces.azureDevOpsBindings`) keep their meaning and give the starting values: a repository they
bind is read here, and is taken off there alone.

Contexts: [Team context](../teamcontext.md), which owns the bindings and keeps the journal; [Access](../access.md) says which team
spaces exist. PRD: A2.8.

```mermaid
timeline
  title Repositories of a team space
  section Command
    AttachRepository : an administrator of the instance attaches a repository to a space
    DetachRepository : an administrator of the instance detaches it
  section Query
    ListSpaceRepositories : the repositories of a space and their journal
  section Read Model
    SpaceRepositories : what the settings bind and what the decisions attach
```

## Attach a repository

Context: Team context. Trigger: `PUT /api/admin/team-spaces/{space}/repositories`, body
`{ "forge": "github", "repository": "acme/payments-api", "confirmed": ["checkout"] }`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AttachRepository` (new) | `Id: RepositoryDecisionId` (given by the entry point), `Typed: TypedRepository` (new: the space, the forge and the repository, as typed), `Confirmed: ConfirmedSpaces` (new: the other spaces the person read it belongs to), `Person: text` |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | asked before what was typed is read |
| Reads | Port | `IKnownTeamSpaces.Knows` (new, served by Access) | whether Foundry knows the space, whatever it was born from |
| Reads | Gateway | `IRepositoryJournalGateway` (new) | `SpaceRepositories` (new): every binding in force, read under the lock of the journal |
| Reads | Clock | `TimeProvider` | the instant of the decision |
| State change | Journal | `IRepositoryJournalGateway.Record` | `RepositoryDecision` (new): `RepositoryChange` (attached or detached, the space, the repository) and `RepositoryTrace` (who, when). `<foundry.decisions.directory>/.access/repositories.jsonl`, one line per decision, appended; or one row of `team_repository_decisions` in the database of the state; never rewritten |
| Refusal | Exception | `NotAnAdministrator` (403) | anyone else, the administrator of a space included: the same answer whatever they typed |
| Refusal | Exception | `SpaceUnknown` (404) | Foundry knows no such space |
| Refusal | Exception | `SpaceArchived` (409) | the space is [archived](../space-archives/README.md) |
| Refusal | Exception | `RepositoryNotedByArchived`, `RepositoryCoveredByArchived` (409) | archived spaces still note it, until the person confirms them |
| Refusal | Exception | `RepositoryNameUnreadable` (422, new) | an address, a pattern (`acme/*`), an unknown forge, a name without its owner or its project, or one with a space or an accent |
| Refusal | Exception | `RepositoryAlreadyAttached` (409, new) | the space has it by name, from the settings or from a decision |
| Refusal | Exception | `RepositoryAttachedElsewhere` (409, new) | other spaces own it by name and were not all confirmed; its parameter names them |
| Refusal | Exception | `RepositoryCoveredElsewhere` (409, new) | other spaces hold it by a wider setting and were not all confirmed; its parameter names them |
| Refusal | Exception | `TeamRepositoriesUnreadable` (503, new) | the journal cannot be read, or does not open to record the decision |

Rules:

- **Both origins weigh the same.** The narrowest binding still tells who owns a repository, and two spaces bound as narrowly share
  its APIs. A repository nothing binds stays closed: no team space reads nor writes it.
- **Attaching unlocks no read alone.** A member reads the contracts of the repository once the settings of their space name it too,
  as before; at the first launch, the binding is enough.
- **The confirmation is the server's.** The person confirms the spaces they read, and the journal decides again under its lock: a
  space that got the repository since is asked about, and of two administrators who attach one repository to two spaces at once one
  is asked.
- **Two consequences, two questions.** A repository attached by name to other spaces is shared with them. One that they hold by a
  wider setting (`acme/*`) leaves them, since the attachment is narrower: the screen says so.
- **One repository at a time, by its name**: only the settings bind every repository of an owner. A name is read as the settings read
  it: GitHub names in lower case, Azure DevOps names as typed, compared whatever their case. The `.git` that ends the address a GitHub repository is cloned by is left out, since GitHub names no
  repository so; Azure DevOps keeps it.
- **A name with a space or an accent is not attached**, frequent as it is on Azure DevOps: the settings refuse it too. The screen says
  which characters are read.

## Detach a repository

Context: Team context. Trigger:
`DELETE /api/admin/team-spaces/{space}/repositories?forge=github&repository=acme/payments-api`, body
`{ "confirmed": ["lumen-bank:api-facture"] }`, none the first time. In the body, since an address is bounded in length.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DetachRepository` (new) | `Id`, `Typed`, `Person`, as above; `Read: LossesRead` (new: the APIs the person read that partner companies lose, each with its company) |
| Reads | Port | `IPartnerAccess.Read` (new, served by Catalogue) | the APIs the detachment would leave without owner, and the companies each is open to |
| Reads | Port, Gateway | `IUserAuthorization.RequireAdministrator`, `IRepositoryJournalGateway` | as above |
| State change | Journal | `IRepositoryJournalGateway.Record` | `RepositoryDecision`, as above |
| Refusal | Exception | `RepositoryBoundByConfiguration` (409, new) | the settings of the instance bind it by name to this space |
| Refusal | Exception | `RepositoryNotAttached` (404, new) | nothing attaches it to this space by name |
| Refusal | Exception | `PartnersLoseAccess` (409, new) | an API would have no owner and is open to a company that was not confirmed; its first parameter names the APIs and their companies, the next ones what to confirm |
| Refusal | Exception | `ApiAssignmentsUnreadable` (503) | nobody can tell which APIs would lose their owner |
| Refusal | Exception | `NotAnAdministrator`, `SpaceUnknown`, `SpaceArchived`, `RepositoryNameUnreadable`, `TeamRepositoriesUnreadable` | as above |

Rule: **it holds at the next request, on every replica.** No reader keeps the bindings. The catalogue keeps, beside each API, the
repositories its importers read, and tells its owner again at every reading: it does not wait for the next pass.

Rule: **the detachment takes back what it gave, and nothing else.** A wider setting of the space (`acme/*`), or another repository of
the same API, still gives it the API; a wider setting of another space gives it to that space again. The screen says so once detached.

Rule: **an API that no space owns any more has no owner**, as one that nothing ever bound, and the screen says it above the list as soon
as a repository can be detached:

- the company reads four facts of it, and nobody changes it nor sees its audit;
- private to its team, it is hidden from everybody, its former team included;
- public or open to a partner company, it is no longer shown outside the company, as an API that does not exist.

Attaching the repository again gives all of it back, the openings and the masks included.

Rule: **the partners are named before they lose an API** (A4.2). The detachment is refused with the APIs and their companies until each
is confirmed; one opened since the person read them is asked about in turn. Who holds a repository is told under the lock
of the journal: of two repositories of one API detached at once, the second asks. What is open and assigned is read just before it: an
opening, or the withdrawal of an assignment, recorded at that very instant is not asked about. A detachment that takes an API from no partner asks nothing.

## Read the repositories of a space

Context: Team context. Trigger: `GET /api/admin/team-spaces/{space}/repositories`, for an administrator of the instance.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListSpaceRepositories` (new) | the space |
| Reads | Gateway | `IKeptRepositoriesGateway.Read` (new) | `SpaceRepositories` |
| Outcome | Read Model | `SpaceRepositoriesViewModel` | `Repositories` (`Forge`, `Repository`, `Configured`), first what the settings bind; `Decisions` (`Person`, `At`, `Forge`, `Repository`, `Attached`), the most recent first |

## A journal that cannot be read

A line that is damaged, or of a step a later version adds, is never skipped: skipping a detachment would give the repository back, and
skipping an attachment would leave an API of a space without owner, which nobody changes any more. The whole journal then answers nobody, not
even with what the settings bind, and the log says why, once. This is the choice made for the roles; the journal of the spaces,
which opens nothing by itself, stays readable around such a line. A file or a database that does not open answers the same.

| Reader | Meanwhile |
| --- | --- |
| Reading a contract, changing an API, a pull request, an audit, the first launch, this zone | refused, `TeamRepositoriesUnreadable` (503) |
| The list of the APIs Microcks imported (`GET /api/microcks/apis`) | refused, the same: it tells who owns each one |
| The team folder (`GET /api/team-folder`): the dictionaries, the confidence threshold and the repositories allowed, which the screens Context and Settings and the choice of a repository for a pull request read | refused, the same. Answering without a repository would read as « this space reaches none », and no pull request could leave anyway |
| The language and the retention of the space (`GET /api/team-folder/settings`), its memory, its skills and its audit rules | read as usual: they need no repository |
| The catalogue | readable; the owner of every imported API is unknown, so that it admits no team |
| The pass of the catalogue | fails; the last catalogue stays |
| What the partners and the people who are not signed in read | no API at all, since nobody can tell which one lost its owner |
| The list of the team spaces | shown without the spaces known by a binding alone; a creation or a new name fails |

## Names withheld from the partners

A repository attached here is a name of the company: it is withheld from the texts of the partners with the repositories of the
settings, and stays so once detached, as its space does (`ITeamSpaceNames`).

## Traceability

| Criterion | PRD | Story |
| --- | --- | --- |
| A repository attached gives its APIs to the space, and the journal keeps who and when | A2.8 | #915 AC-01 |
| Detached, it takes its APIs and its contracts away at the next request | A2.8 | #915 AC-02 |
| A repository of the settings is read as such and not detached here | A2.8 | #915 AC-03 |
| Only an administrator of the instance attaches, detaches or lists | A2.8 | #915 AC-04 |
| A repository of another space is shared once confirmed | A2.8 | #915 AC-05 |
| A repository of Azure DevOps is attached as one of GitHub | A2.8 | #915 example 6 |
| The partners are named before a detachment takes an API from them | A4.2 | #928 |
