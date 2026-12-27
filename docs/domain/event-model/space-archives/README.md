# Archive a team space, and restore it

An administrator of the instance closes a team space whose APIs were transferred, then may bring it back as it was. Nothing is erased, and the
identifier of the space is never given to another one.

Context: [Access](../access.md), which keeps the archivings and answers the others. [Team context](../teamcontext.md) stops the
repositories, the assignments and the claims of the space, [Catalogue](../catalogue.md) tells which APIs it owns, [Traffic](../traffic.md)
refuses its exports. PRD: A2.2, A2.9, principle 7.

```mermaid
timeline
  title Archive a team space, and restore it
  section Command
    ArchiveTeamSpace : an administrator of the instance archives a space that owns no API
    RestoreTeamSpace : an administrator of the instance restores it
  section Query
    ListArchivedSpaces : the spaces archived and the journal
    ListClosedApiClaims : the claims that closed with an archived space, for who had a role in it
  section Read Model
    SpaceArchives : what the journal makes of each space
```

## One rule

`IArchivedSpaces` answers « is this space archived? » from the journal, read again on every call. A space is archived when the last decision
about it is an archiving. The rule is applied where the spaces, or what they hold, are read, once for every screen, command and tool:

| Read | What it holds of an archived space |
| --- | --- |
| The rights of the person (`IUserAuthorization`): my spaces, every screen, the MCP server, the command line, the personal tokens | no role, even when they are read again while the claim of another team is validated: its contributors are no longer « another team »; the instance keeps its administrators |
| The journal of the [roles](../space-roles/README.md) | kept; none is decided, no more than a right on a single API |
| The [spaces Foundry knows](../space-creation/README.md), with their names | not listed, not renamed; the identifier stays taken |
| The [requests to join](../join-requests/README.md) | those that waited are closed; none is made nor answered |
| The [repositories](../space-repositories/README.md), attached here or bound by the settings | kept, without effect: they give the space no API; none is attached nor detached |
| The [assignments](../api-assignments/README.md) | an API assigned to the space has no owner; none is assigned to it nor withdrawn from it |
| The [claims](../api-claims/README.md) | those that waited are closed: none is made, listed nor validated, by an administrator or by another team, nor counted among several teams |
| The owner of each API, and so its partners, its private APIs and its [trusted pipelines](../trusted-pipelines/README.md) | never an archived space |
| The tokens of the [traffic](../traffic-reception/README.md) | refused; nothing of the export is kept |
| The pull requests Foundry follows | neither followed nor merged; none is opened, since nobody has a role there |
| The APIs the space uses, and the notices to their consumers | not told |

## Archive, then restore

Trigger: `POST /api/admin/archived-team-spaces`, body `{ "space": "livraison" }`; `DELETE /api/admin/archived-team-spaces?space=livraison`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ArchiveTeamSpace`, `RestoreTeamSpace` (new) | `Id: RoleDecisionId` (given by the entry point), `Space`, `Person` |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | whether the person administers the instance |
| Reads | Port | `IKnownTeamSpaces` | whether Foundry knows the space, whatever it was born from |
| Reads | Port | `IApisToTransfer` (new) | the APIs of the space, from the catalogue and from the assignments of the very moment |
| State change | Journal | `ISpaceArchiveJournalGateway.Archive`, `Restore` (new) | `SpaceArchiveDecision`: archived or restored, the space, who and when |
| Refusal | Exception | `NotAnAdministrator` (403) | anyone else, whatever they ask |
| Refusal | Exception | `SpaceUnknown` (404) | to archive: Foundry knows no such space |
| Refusal | Exception | `SpaceOwnsOneApi`, `SpaceOwnsApis`, `SpaceOwnsPrivateApis`, `SpaceOwnsPrivateApisToo` (409, new) | the space owns APIs: how many, their names in order, and how many are private |
| Refusal | Exception | `SpaceAlreadyArchived` (409), `SpaceNotArchived` (404, new) | someone was faster |
| Refusal | Exception | `ArchivedSpacesUnreadable` (503, new) | the journal cannot be read |
| Refusal | Exception | `CatalogueNotReadYet`, `ApiAssignmentsUnreadable`, `TeamRepositoriesUnreadable`, `DeletedApisUnreadable` (503) | to archive alone: nobody can tell which APIs the space owns |
| Query | Read | `ListSharedRepositories` (new) | once restored: the repositories the space shares with others |

Rules:

- **The APIs are transferred first.** « 2 API à transférer d'abord : api-facture, api-paiement ». A private API of a team the administrator is
  not in is counted, never named. An API [deleted](../api-deletion/README.md) does not count: restored later, it comes back without owner. Neither does an
  API only proposed from the traffic, which has no contract yet.
- **A space is not archived on a doubt.** Before the first pass of the catalogue, Foundry cannot tell which APIs the space owns, and refuses. An
  API assigned to the space that the last pass did not find is still its own, and is to be transferred or withdrawn first.
- **An archived space never owns an API.** The archiving is recorded under the lock of the assignments, so an assignment made at the same time
  either stops it or is refused, whatever the replica. An API imported later from a repository of the space is without owner, by the reading.
- **What was asked closes for good.** A request or a claim made before an archiving stays closed after the restoration. Each entry holds how many
  times its space had been archived, so no clock is compared. While the space is archived, who asked reads « Demande close : espace archivé »; once it
  is restored, they may ask again. A claim already closed, by its validation or by any decision on the API or on its repository, is not told so.
- **A restoration gives back what is noted**: the roles, the rights, the repositories and the assignments, as they were decided. So nothing of an
  archived space changes: whatever an administrator tries on it is refused with `SpaceArchived` (409). An API given to another space alone
  takes with it what was noted of it here, its assignment and the rights on it.
- **A repository may go to another space meanwhile, never in silence.** Attaching it there asks for a confirmation that names the archived
  space and what its restoration will do: share the APIs when it names the repository (`RepositoryNotedByArchived`), not get them back when a
  wider binding of the settings covers it (`RepositoryCoveredByArchived`). The restoration then says which repositories are shared, and with whom.
- **Any space is archived alike**, one the settings of the instance or a folder declare as one created in the Administration. The settings are not
  changed: they have no effect on it while it is archived.

## Read

Trigger: `GET /api/admin/archived-team-spaces`, list « Espaces archivés » of the zone « Espaces » (`ListArchivedSpaces`), with the journal. `GET
/api/my-api-claims/closed?api=api-stock`, on the page of the API (`ListClosedApiClaims`): for who had a role in the archived space, which they
no longer enter.

## Limits

- Nobody is notified, neither the members nor who asked.
- An API assigned to an archived space does not fall back to the space of its repository. A repository also attached to another space, or
  covered by a wider binding of another one, gives its APIs to that one, as after a detachment. Restored, the space owns them too.
- A repository shared by a restoration stops the automatic merges into it, as any shared repository.
- A claim closed by the archiving is no longer told so once the API, or its repository, is given to a space.
- A pull request that waited to be merged by itself when the space was archived is no longer merged once it is restored: people merge it.
- What the space wrote is still purged at the end of its retention.
- The name of an archived space may be given to another one, as two spaces may have the same name. Its identifier may not.
- `foundry` run beside a Microcks, without an instance of Foundry, knows no archiving.

## Storage

| Storage | Archivings |
| --- | --- |
| Files | `.access/space-archives.jsonl`, appended |
| SQLite, PostgreSQL | table `space_archive_decisions` |

A line that cannot be read is never skipped, since an archived space would open again. Until an operator repairs it, nobody enters any space
(`ArchivedSpacesUnreadable`, 503), the owner of each API is unknown, the exports of traffic are asked again later (503) and nothing is archived nor
restored. The partner portals and the public catalogue show no API meanwhile. The log says it once. A damaged journal of the assignments stops the
archivings alone, under its own name: a restoration does not read it.

## Traceability

| Criterion | PRD | Story |
| --- | --- | --- |
| A space without API is archived, its members no longer see it, the journal tells who and when | A2.2 | #921 AC-01 |
| A space that owns APIs is not archived, and the refusal names them | A2.2, A2.9 | #921 AC-02 |
| Restored, each member has the role they had | A2.2 | #921 AC-03 |
| Who administers the space alone does not archive it | A2.2 | #921 AC-04 |
| An archived space receives no traffic and opens no pull request | A2.2 | #921 |
| The requests and the claims that wait close with the space, for good | A2.2 | #921 |
| The members of an archived space validate no claim of another team, and do again once it is restored | A2.2, A4.6 | #921 |
| An API deleted then restored after the archiving has no owner | A2.9 | #921 |
