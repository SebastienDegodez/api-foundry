# Assignment of an API to a team space

An administrator of the instance gives an API to one team space, transfers it to another or withdraws its assignment, from the
Administration. The assignment comes before the repository of the API ([API ownership](../api-ownership/README.md)) from the next
request on, on every replica. Each decision is an entry of a journal: who, when, which API, which space (principle 7 of the access
PRD). The zone lists the APIs without owner first.

Contexts: [Team context](../teamcontext.md), which keeps the journal and tells the assignments; [Access](../access.md), which says
which team spaces exist and withdraws the rights given on the API alone; [Catalogue](../catalogue.md), which tells the APIs, their
owner and the partner companies they are open to. PRD: A4.1, A4.3.

```mermaid
timeline
  title Assignment of an API to a team space
  section Command
    AssignApi : an administrator of the instance assigns an API, or transfers it
    WithdrawApiAssignment : an administrator of the instance withdraws its assignment
  section Domain Event
    ApiAssignmentDecided : Access withdraws the rights given on this API alone in the spaces that lose it
  section Query
    ListApiAssignments : the APIs with their owner, and the journal
  section Read Model
    ApiAssignments : the APIs without owner, those assigned, the decisions
```

## Assign an API, or transfer it

Context: Team context. Trigger: `PUT /api/admin/api-assignments`, body
`{ "api": "api-paiement", "space": "paiements", "confirmed": ["lumen-bank"] }`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AssignApi` (new) | `Id: ApiAssignmentDecisionId` (given by the entry point), `Api: text`, `Space: text`, `Read: PartnersRead` (new: the slugs of the partner companies the person read), `Person: text` |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | asked before what was typed is read |
| Reads | Port | `IAssignmentSources` (new): `Knows`, `Apis`, `PartnersOf` | whether Foundry knows the space (Access), the APIs with a contract the person may be told of and the companies the API is open to (Catalogue, through `IAssignableApis`, new) |
| Reads | Gateway | `IAssignmentJournalGateway` (new) | `ApiAssignments` (new): the decisions, read under the lock of the journal |
| Reads | Clock | `TimeProvider` | the instant of the decision |
| State change | Journal | `IAssignmentJournalGateway.Record` | `ApiAssignmentDecision` (new): `ApiAssignmentChange` (assigned or withdrawn, the API, the space) and `ApiAssignmentTrace` (who, when). `<foundry.decisions.directory>/.access/api-assignments.jsonl`, one line per decision, appended; or one row of `api_assignment_decisions` in the database of the state; never rewritten |
| Outcome | Domain Event | `ApiAssignmentDecided` (new) | the API, the space, assigned or withdrawn, who, when |
| Refusal | Exception | `NotAnAdministrator` (403) | anyone else, the administrator of a space included: the same answer whatever they typed |
| Refusal | Exception | `SpaceUnknown` (404) | Foundry knows no such space |
| Refusal | Exception | `AssignedApiUnknown` (404, new) | the catalogue has no such API with a contract, or it is private to a team the person is not in |
| Refusal | Exception | `ApiAlreadyAssigned` (409, new) | the API is already assigned to this space |
| Refusal | Exception | `ApiOpenToPartners` (409, new) | the API is open to a company that was not confirmed; its parameter names every company it is open to |
| Refusal | Exception | `ApiAssignmentsUnreadable` (503, new) | the journal cannot be read, or does not open to record the decision |

Rules:

- **One space only.** Assigned to another space, the API leaves the first one: that is the transfer. An API two repositories share
  between two spaces belongs to one alone once assigned.
- **The name is the API.** The assignment covers every version under this name. Removed from Microcks then imported again under the
  same name, whatever its repository, the API is still assigned; imported under another name, it is another API, which its
  repository gives to a space. An API the catalogue holds no more stays listed, to be withdrawn.
- **An API without contract is not assigned.** One deduced from the traffic stays with the team that received the traffic.
- **The owner is told in one place**, `AssignedApis.OwnerOf` (shared kernel): the assignment, else what the repositories tell. The
  catalogue, the reading of Microcks, the contracts of the repositories, the audits, the pull requests and the automatic merge all
  ask it, and so do the screens and the command line, which show what they answer.
- **The partners, the masks and the visibility follow the API.** None of them is rewritten: the new space manages them.
- **The confirmation is the server's.** The companies are read again under the lock of the journal: one the API was opened to since the
  person read it asks for another confirmation. An opening recorded at the very same instant is not seen.
- **No repository is opened.** An assignment gives the API, not its repository: the new space reads and delivers to that
  repository once it holds it too ([repositories of a team space](../space-repositories/README.md)), and downloads its archive
  meanwhile. The former space opens no pull request about the API any more, and a pull request that waited for its automatic
  merge is stopped.
- **A proposal already kept stays in the space that made it**, where it may still be decided.

## Withdraw an assignment

Context: Team context. Trigger: `DELETE /api/admin/api-assignments?api=api-paiement&confirmed=lumen-bank`, `confirmed` repeated.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `WithdrawApiAssignment` (new) | `Id`, `Api`, `Read`, `Person`, as above |
| Reads | Port, Gateway | `IUserAuthorization.RequireAdministrator`, `IAssignmentSources`, `IAssignmentJournalGateway` | as above |
| State change | Journal | `IAssignmentJournalGateway.Record` | `ApiAssignmentDecision`, as above |
| Outcome | Domain Event | `ApiAssignmentDecided` | as above |
| Refusal | Exception | `ApiNotAssigned` (404, new) | the API is assigned to no space, or it is private to a team the person is not in |
| Refusal | Exception | `NotAnAdministrator`, `ApiOpenToPartners`, `ApiAssignmentsUnreadable` | as above |

Rule: **the repository tells the owner again.** The API belongs to the spaces its repository is attached to, or is without owner:
every space may then change it, a private one is seen by an administrator of the instance here alone, and nobody manages its
partners. The screen says which of the two happened.

## Withdraw the rights given on the API alone

Context: Access. Trigger: `ApiAssignmentDecided`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Domain Event | `ApiAssignmentDecided` | as above |
| Reads | Gateway | `IApiRightJournalGateway`, `ISpaceApis` | the rights given on this API, the APIs the space still owns |
| State change | Journal | `IApiRightJournalGateway.Record` | one `ApiRightDecision` that withdraws each of them, in the name of the administrator who decided |

Rules:

- **A [right on a single API](../api-rights/README.md) does not follow the API, nor comes back with it.** Once an API is assigned, the
  rights given on it in every other space are withdrawn, and the journal of each space says so. An assignment withdrawn takes those
  of its space, unless that space still owns the API by its repository.
- **It never counts meanwhile**: a right on one API counts only while the space owns it. When the withdrawal cannot be recorded, the
  log says so and the right stays listed without effect; it would count again if the API came back, until an administrator
  withdraws it.

## Read the assignments

Context: Team context. Trigger: `GET /api/admin/api-assignments`, for an administrator of the instance.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListApiAssignments` (new) | — |
| Reads | Gateway, Port | `IKeptAssignmentsGateway.Read` (new), `IAssignmentSources` | `ApiAssignments`, the APIs of the catalogue |
| Outcome | Read Model | `ApiAssignmentsViewModel` | `Apis` (`Api`, `Version`, `Teams`, `Ownerless`, `AssignedTo`, `Partners`), those without owner first; `Decisions` (`Person`, `At`, `Api`, `Space`, `Assigned`), the most recent first |

Rules:

- **An API whose owner cannot be told is not without owner**: it is listed so, and may be assigned.
- **A private API is told to its team.** An administrator of the instance who is not in it reads its name neither among the APIs nor
  in the journal, and may neither transfer it nor withdraw its assignment. One that no team owns is told, since nobody else could
  give it one; once assigned, it leaves their list, and the screen says so.

## A journal that cannot be read

A line that is damaged, or of a step a later version adds, is never skipped: that would give an API back to the space it was taken
from. The journal then answers nobody, and the log says why, once. This is the choice made for the repositories.

| Reader | Meanwhile |
| --- | --- |
| Changing an API, proposing its examples, a pull request, an audit, this zone | refused, `ApiAssignmentsUnreadable` (503) |
| The catalogue | readable; the owner of every imported API is unknown, so that it admits no team |
| The automatic merge | waits |
| The texts written for the partners | withheld from every partner company |

A team space an API was ever assigned to is a name of the company: it is withheld from the texts of the partners, and stays so once
the assignment is withdrawn (`ITeamSpaceNames`).

## Traceability

| Criterion | PRD | Story |
| --- | --- | --- |
| An API without owner assigned belongs to its space, leaves the list and is traced | A4.1 | #917 AC-01 |
| An assignment comes before the repository | A4.1 | #917 AC-02 |
| Withdrawn, the API goes back to the space of its repository | A4.1 | #917 AC-03 |
| Only an administrator of the instance assigns an API | A4.1 | #917 AC-04 |
| Withdrawn without an attached repository, the API is without owner | A4.1 | #917 AC-05 |
| A right on a single API does not follow the API | A4.1 | #917 example 6 |
| The partners are named before the API is transferred | A4.3 | #917 example 7 |
