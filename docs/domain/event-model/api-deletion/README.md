# Delete an API from the catalogue, and restore it

An administrator of the instance takes an API out of everything Foundry shows, then may bring it back as it was. Foundry writes nothing in
Microcks: the API stays there, its mock is still served, and importing a new version does not bring it back.

Context: [Catalogue](../catalogue.md), which keeps the deletions and answers the others. [Team context](../teamcontext.md) hides the claims
and the assignments of a deleted API, [Access](../access.md) the rights given on it and its trusted pipelines. PRD: A2.9.

```mermaid
timeline
  title Delete an API from the catalogue, and restore it
  section Command
    DeleteApi : an administrator of the instance deletes an API, its partners confirmed
    RestoreApi : an administrator of the instance restores it, its partners confirmed
  section Query
    ListDeletedApis : the APIs to delete, those deleted and the journal
  section Read Model
    ApiDeletions : what the journal makes of each name
```

## One rule

`IDeletedApis` answers « which APIs are deleted now? » from the journal, read again on every call. A name is deleted when the last decision
about it is a deletion, whatever its version. The rule is applied where the APIs are read, once for every screen, command and tool:

| Read | What it holds of a deleted API |
| --- | --- |
| The kept catalogue (`IKeptCatalogueGateway`): catalogue, search, pages, contract, Markdown and `llms.txt`, changes, MCP, command line, SDK | nothing: the API is unknown |
| What is shown outside (`IApisShownOutsideGateway`): partners, readers signed out | nothing |
| What Microcks holds (`IMicrocksContractsGateway`): generation, traffic | nothing; its traffic is of no known API |
| The claims, the assignments and the rights on a single API | hidden, and kept |
| The audits, the notices, the replays | hidden, and kept; nothing is proposed to a repository |
| The SDK repositories, in the Administration and on the page of the API, with whether each SDK is up to date | hidden, and kept |
| The [mocks of the partners](../partner-mocks/README.md) in the sandbox repository | the last one written stays as it is, whatever version is imported |
| The [trusted pipelines](../trusted-pipelines/README.md), their list and their journal | hidden, and kept; the pipeline is refused as for an API that does not exist, and neither GitHub nor Azure DevOps is asked for the repository |

An address of a deleted API answers as one of an API that does not exist: same status, same headers, same body.

The passes read the whole: they keep the API up to date, in its last version, so that a restoration gives it back at once. The rule that
keeps the contract of an API to its team reads the whole too, so no other team takes the API over meanwhile.

## Delete, then restore

Trigger: `POST /api/admin/deleted-apis`, body `{ "api": "api-legacy", "confirmed": ["lumen-bank"] }`; `DELETE
/api/admin/deleted-apis?api=api-legacy`, body `{ "confirmed": ["lumen-bank"] }`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DeleteApi`, `RestoreApi` (new) | `Id: ApiDeletionDecisionId` (given by the entry point), `Api`, `Told`: the slugs of the companies the person read, `Person` |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | whether the person administers the instance |
| Reads | Gateway | `IDeletableApisGateway` (new) | the whole catalogue, the private APIs, the companies each API is open to |
| Reads | Gateway | `IApiDeletionJournalGateway` (new) | `ApiDeletions` (new), read under its lock |
| State change | Journal | `IApiDeletionJournalGateway.Record` | `ApiDeletionDecision` (new): deleted or restored, the API and the team spaces that owned it then, who and when |
| Refusal | Exception | `NotAnAdministrator` (403) | anyone else, whatever they ask |
| Refusal | Exception | `ApiNotInCatalogue` (404) | to delete: no such API with a contract, or a private one of a team the administrator is not in |
| Refusal | Exception | `ApiNotDeleted` (404, new) | to restore: the API is not deleted, or is a private one of a team the administrator is not in |
| Refusal | Exception | `ApiAlreadyDeleted` (409, new) | someone deleted it before |
| Refusal | Exception | `DeletedApiReadByPartners`, `RestoredApiReadByPartners` (409, new) | a company that reads the API, or will read it again, was not confirmed; the refusal names them all |
| Refusal | Exception | `DeletedApisUnreadable` (503, new) | the journal cannot be read |

Rules:

- **The person reads the partners first.** « Lumen Bank n'y aura plus accès. Microcks continue de servir son mock. », then what becomes of
  the rest. The companies are read again under the lock, so one that came meanwhile is told before it loses the API.
- **Nothing else is deleted.** The team, the openings, the masks, the visibility, the rights, the claims and the trusted pipelines stay in their own
  journals: a restoration has nothing to give back. A pipeline revoked before stays revoked.
- **The SDK repositories stay** on their forge with the packages already published. Foundry proposes them no new version, and their
  pipelines no longer read the contract, until a restoration.
- **A sandbox repository keeps the mocks of the partners.** Foundry proposes nothing there for a deletion, nor for a version imported since:
  the mock stays the one written before, and the first pass after a restoration writes the version then in force. What the team closed or
  masked after its last writing, or a partnership withdrawn, still takes the mock away.
- **A private API is told of to its team alone.** While Microcks holds it, its team is the one that owns it now. Once Microcks holds it no more, it
  is the one the last decision wrote: an administrator of that team still reads the deletion and restores the API.
- **A proposed contract is not deleted**: an API deduced from the traffic is rejected with its proposal.

## Read

Trigger: `GET /api/admin/deleted-apis`, zone « API supprimées » of the Administration (`ListDeletedApis`). Each deleted API gives the version
Microcks holds now, « absente de Microcks » once it holds none, its team, who deleted it and when, and the partners who will see it again. Once
restored, an API that Microcks holds no more is not in the catalogue: the screen says so, and it is back when Microcks imports it again.

## Limits

- Nobody is notified, neither the team nor the partners.
- What already happened is still told where it was written: the decisions, the contract changes, the delivered examples and the proposals of
  the team. A contract in the repository of the team is still read there by its own team.
- The traffic of a deleted API is not counted meanwhile. It is not made up after a restoration.
- The guides of other APIs that name it stop at the next pass of the partner portals.
- `foundry` run beside a Microcks, without an instance of Foundry, reads Microcks and knows no deletion.
- An SDK repository of a deleted API is still refused to another API, by a message that names the deleted one to the administrator.
- The list « My team spaces » may still name a deleted API to a person who holds a right on it alone.

## Storage

| Storage | Deletions |
| --- | --- |
| Files | `.catalogue/api-deletions.jsonl`, appended |
| SQLite, PostgreSQL | table `api_deletion_decisions` |

A line that cannot be read is never skipped, since a deleted API would be shown again. Until an operator repairs it, the catalogue answers
`DeletedApisUnreadable` (503), the partners and the readers signed out see no API, and nothing is deleted or restored. The log says it once.

## Traceability

| Criterion | PRD | Story |
| --- | --- | --- |
| A deleted API leaves the catalogue and the search; the journal tells who and when | A2.9 | #922 AC-01 |
| Reading Microcks again does not bring it back | A2.9 | #922 AC-02 |
| Restored, it has its team, and its partners see it again | A2.9 | #922 AC-03 |
| Who does not administer the instance deletes nothing | A2.9 | #922 AC-04 |
| The administrator reads the partners who lose it before confirming | A2.9 | #922 AC-05 |
| A new version is imported and shown in the list of the deleted APIs only | A2.9 | #922 example 6 |
| The trusted pipelines of a deleted API read nothing, as for an unknown one, and read again once it is restored | A2.9, EP-007 | #922 AC-01, AC-03 |
