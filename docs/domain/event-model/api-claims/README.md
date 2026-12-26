# Claim an API without owner

A team that recognises its API among those without owner claims it for its space, from the page of the API. An administrator of the
instance validates the claim, which assigns the API to the space, or refuses it. The space reads what was decided, and by whom.

Contexts: [Team context](../teamcontext.md), which keeps the claims; [Access](../access.md), which tells the person signed in and the
spaces; [Catalogue](../catalogue.md), which tells the APIs, their owner and the partner companies they are open to. A validation is an
[assignment](../api-assignments/README.md) like one given directly. PRD: A4.4, A4.5, A4.8, A4.9.

```mermaid
timeline
  title Claim an API without owner
  section Command
    ClaimApi : a contributor claims an API without owner for their space
    WithdrawApiClaim : a contributor of the space takes the claim back
    ValidateApiClaim : an administrator of the instance gives the API to the space
    RefuseApiClaim : an administrator of the instance refuses
  section Domain Event
    ApiAssignmentDecided : the API was assigned, as by a direct assignment
  section Query
    RetrieveApiClaim : how the last claim of a space on an API stands
    ListApiClaims : the claims that wait for an administrator
  section Read Model
    ApiClaims : what the journals of the claims, the assignments and the repositories make of each claim
```

## When a claim waits

A claim waits as long as two things hold: it is the last thing recorded of this space for this API, and the API had no owner since. The
journal of the claims keeps what was claimed, withdrawn and refused. It keeps neither a validation nor a closing: the owner of the API
tells both.

- **One write validates.** The line that assigns the API names the claim it answers. The API is given and every claim on it is closed by
  the same line, so no crash can leave one without the other.
- **An owner received otherwise closes the claims too**: an assignment given directly, or a repository attached. The next reading shows
  it, and nothing is written.
- **An owner lost later does not bring the claim back.** Each entry holds how many decisions the journals of the assignments and of the
  repositories counted until then, and the repositories the API was imported from; no clock is compared. So a decision on one of
  these closes the claim even when the API is imported from elsewhere since. The space claims again.
- **One decision at a time.** Claiming, withdrawing, refusing and validating hold the same lock. Of two administrators who answer at
  once, one answer counts, and the other reads `ApiClaimNotWaiting`. A validation then holds the assignments too: an API assigned
  directly at the same moment is recorded before it, which refuses the validation, or after it, and then it stands.

## Claim, and take back

Trigger: `POST /api/my-api-claims`, body `{ "api": "api-stock" }`, for the team space the person works in.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ClaimApi` (new) | `Id: ApiClaimId` (given by the entry point), `Space: TeamSpaceId`, `Api: ApiName` |
| Reads | Port | `IPersonAtTheWebPage` (new, served by Access) | the name of the person signed in to the web page, their address verified |
| Reads | Port | `IUserAuthorization.RequireChange` | whether they may change the space |
| Reads | Port | `IApiProvenances` (new, served by Catalogue) | the APIs with their owner and their repositories, and the private ones |
| Reads | Gateway | `IApiClaimJournalGateway` (new) | `ApiClaims` (new): the claims, read under their lock with the journals that give an owner |
| State change | Journal | `IApiClaimJournalGateway.Record` | `ApiClaimEntry` (new): the step, the claim, who, when, the decisions counted until then and the repositories the API was imported from |
| Refusal | Exception | `ClaimNeedsAPerson` (403, new) | a personal token, an agent, a pipeline, or an identity without a verified address |
| Refusal | Exception | `NotATeamSpaceMember`, `ReaderMayNotChange` (403) | not a contributor of the space; a right on a single API is not enough |
| Refusal | Exception | `ClaimedApiUnknown` (404, new) | the catalogue holds no such API, or it is private: one same answer |
| Refusal | Exception | `ApiOwnerUnknown` (403) | nobody can tell whether the API has an owner |
| Refusal | Exception | `ClaimedApiOwned` (409, new) | the API has an owner |
| Refusal | Exception | `ApiClaimAlreadyWaiting` (409, new) | a claim of the space on this API waits |
| Refusal | Exception | `ApiClaimsUnreadable` (503, new) | one of the three journals cannot be read |

`DELETE /api/my-api-claims/{id}?api=api-stock` (`WithdrawApiClaim`) takes a claim back. Any contributor of the space may, whoever claimed.
For anybody else, the claim is one that never was (`ApiClaimNotWaiting`, 404).

## Read a claim

Trigger: `GET /api/my-api-claims?api=api-stock`, on the page of the API, for a member of the space, its readers included.

| What happened | What the space reads |
| --- | --- |
| Nobody answered yet | « Revendication déjà en cours », who asked and when |
| An administrator refused | « Refusée par Nadia », and it may claim again |
| An administrator validated | « Validée par Nadia » |
| The API received this space otherwise | « Close, api-stock vous appartient » |
| The API received another space | « Close, api-stock appartient à une autre équipe » |
| The claim was withdrawn, or the API lost the owner that closed it | nothing: it may claim |

A refusal is no longer told once the API has had an owner since. A private API is told to nobody outside its team: one without owner
answers as an API nobody claimed.

## Answer

Trigger: `GET /api/admin/api-claims`, zone « Revendications d'API » of the Administration; `POST …/{id}/validation`, body
`{ "confirmed": ["lumen-bank"] }`; `POST …/{id}/refusal`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ValidateApiClaim` (new) | `Id: ApiAssignmentDecisionId`, `Claim: ApiClaimId`, `Read: PartnersRead` |
| Trigger | Command | `RefuseApiClaim` (new) | `Claim: ApiClaimId` |
| Reads | Port | `IUserAuthorization.RequireAdministrator`, `IPersonAtTheWebPage` | the person who answers |
| Reads | Port | `IKnownTeamSpaces`, `IApiProvenances`, `IAssignableApis.PartnersOf` | whether the space exists, the owner of the API, the companies it is open to |
| State change | Journal | the journal of the assignments | `ApiAssignmentDecision`, with the claim it answers |
| State change | Journal | `IApiClaimJournalGateway.Record` | the refusal |
| Outcome | Domain Event | `ApiAssignmentDecided` | as for an [assignment](../api-assignments/README.md): Access withdraws the rights given on this API alone |
| Refusal | Exception | `NotAnAdministrator`, `ClaimNeedsAPerson` (403) | anyone else, an agent or a service account of the administrators included |
| Refusal | Exception | `ApiClaimNotWaiting` (404, new) | answered, withdrawn, closed or unknown |
| Refusal | Exception | `ApiOpenToPartners` (409) | the API is open to a company that was not confirmed |
| Refusal | Exception | `ClaimedApiUnknown` (404), `ApiOwnerUnknown` (403), `SpaceUnknown` (404) | the API or the space is no longer there, or nobody can tell the owner; the claim can still be refused |

Rules:

- **A person answers, by themselves.** `PUT /api/admin/api-assignments` stays open to whoever administers the instance.
- **The partners read the API again.** An API without owner is hidden from the companies it was open to; given to a space, it is shown to
  them again. The administrator reads their names first, and the server reads them again under the lock.
- **The [trusted pipelines](../trusted-pipelines/README.md) of the former team read nothing.** An authorisation holds only while the team
  that gave it owns the API: without owner, or given to another space by a claim, the API is read by none of them, and the list shows them
  « suspended ». The space that received the API revokes them and authorises its own. Given back to the team that authorised them, they read
  again, unless they were revoked.

## Limits

- Nobody is notified. The administrator reads the claims in the Administration, the team on the page of the API.
- Several claims may wait on one API, one for each space. Validating one closes the others.
- An owner that comes and goes without any decision recorded (an import from another repository, a change of the settings) closes the
  claim only while it lasts. So does an owner received through a repository the API was imported from neither when the claim was made nor
  now.
- A repository attached or detached after the API left it for another one closes the claim for nothing. The space claims again.
- A claim is validated on the catalogue as it was read just before the lock. An API that a pass of the catalogue gives an owner within
  these milliseconds, by a repository its settings bind, is assigned to the space of the claim, as by a direct assignment.
- The number of claims a day has no limit, and the journal, read again on every call, only grows.

## Storage

| Storage | Claims | Validations |
| --- | --- | --- |
| Files | `.access/api-claims.jsonl`, appended | `.access/api-assignments.jsonl`, with a field `claim` |
| SQLite, PostgreSQL | table `api_claims` | table `api_assignment_decisions` |

A line of the claims that cannot be read stops the claims (503) and nothing else, since skipping a refusal would make the claim wait
again. The log says it once. The assignments go on.

## Traceability

| Criterion | PRD | Story |
| --- | --- | --- |
| A contributor claims an API without owner; the administrator reads it, and the API stays without owner | A4.4 | #919 AC-01 |
| Validated, the API belongs to the space, which reads who validated | A4.5, A4.9 | #919 AC-02 |
| Refused, the space reads who refused, and may claim again | A4.5, A4.9 | #919 AC-03 |
| Validating one claim closes the others | A4.8 | #919 AC-04 |
| One claim of a space on an API at a time, which any contributor takes back | A4.4 | #919 AC-05 |
| A reader does not claim | A4.4 | #919 example 6 |
| A claim withdrawn may be made again | A4.4 | #919 example 7 |
