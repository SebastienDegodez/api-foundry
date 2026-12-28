# Claim an API without owner

A team that recognises its API among those without owner claims it for its space, from the page of the API. An administrator of the
instance validates the claim, which assigns the API to the space, or refuses it. A person of another team validates it too, unless an
administrator disabled that. The space reads what was decided, and by whom.

Contexts: [Team context](../teamcontext.md), which keeps the claims; [Access](../access.md), which tells the person signed in and the
spaces; [Catalogue](../catalogue.md), which tells the APIs, their owner and the partner companies they are open to. A validation is an
[assignment](../api-assignments/README.md) like one given directly. PRD: A4.4 to A4.9.

```mermaid
timeline
  title Claim an API without owner
  section Command
    ClaimApi : a contributor claims an API without owner for their space
    WithdrawApiClaim : a contributor of the space takes the claim back
    ValidateApiClaim : an administrator of the instance gives the API to the space
    RefuseApiClaim : an administrator of the instance refuses
    ValidateOtherTeamClaim : a contributor of another space gives the API to the space
    DecideOtherTeamValidation : an administrator of the instance enables or disables that
  section Domain Event
    ApiAssignmentDecided : the API was assigned, as by a direct assignment
  section Query
    RetrieveApiClaim : how the last claim of a space on an API stands
    ListApiClaims : the claims that wait for an administrator
    ListOtherTeamClaims : the claims of the other teams, for a contributor
    ReadOtherTeamValidation : whether another team validates, and who decided it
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
| An administrator, or a person of another team, validated | « Validée par Nadia », « Validée par Léa » |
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

## Validate the claim of another team

Trigger: `GET /api/api-claims`, zone « À valider » beside the catalogue; `POST …/{id}/validation`, without body. It is the validation of an
administrator, with another person: the same line in the journal of the assignments, the same event.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ValidateOtherTeamClaim` (new) | `Id: ApiAssignmentDecisionId`, `Claim: ApiClaimId` |
| Reads | Port | `IPersonAtTheWebPage`, `IUserAuthorization`, `IRightsReadAgain` (new) | the person, the spaces they belong to and those they may change: `ClaimValidator` (new) |
| Reads | Port | `IRecognisedSpaces` (new, served by Access), the repositories and the assignments | the spaces an administrator vouched for, the only ones that make somebody « of another team » |
| Reads | Port | `IReadersOnceOwned` (new, served by Catalogue) | the partner companies the API is open to, and whether it is public |
| Reads | Port | `IOtherTeamClaimSources` (new) | all of these behind one port, with what the claims of any team read and `OtherTeamValidation` (new) |
| State change | Journal | the journal of the assignments | `ApiAssignmentDecision`, with the claim it answers |
| Outcome | Domain Event | `ApiAssignmentDecided` | as for an administrator |
| Refusal | Exception | `ClaimNeedsAPerson` (403) | a personal token, an agent, a pipeline, a person of a partner company, an identity without a verified address |
| Refusal | Exception | `MemberOfClaimingTeam` (403, new) | the person has a role in the space that claims, its readers included, through any group |
| Refusal | Exception | `ClaimMadeByThemselves` (403, new) | the person made the claim, and left the space since |
| Refusal | Exception | `OtherTeamNeeded` (403, new) | a reader, a right on a single API, a group no administrator vouched for, or an [archived](../space-archives/README.md) space: the person changes no other space |
| Refusal | Exception | `SeveralTeamsClaim` (409, new) | more than one space claims the API: the administrator chooses |
| Refusal | Exception | `ClaimKeptForAdministrator` (409, new) | partner companies, or people who are not signed in, would read the API again |
| Refusal | Exception | `OtherTeamValidationDisabled` (403, new) | an administrator of the instance disabled it |
| Refusal | Exception | `OtherTeamValidationUnreadable` (503, new) | the decisions about it cannot be read: only the administrators validate |
| Refusal | Exception | `ApiClaimNotWaiting` (404) | answered, withdrawn or closed; or the API is private, deleted, gone or of an unknown owner: one same answer |

Rules:

- **The person reads the API, the space and the date.** Neither who asked, nor a content, nor a partner company.
- **Only a space an administrator vouched for makes somebody « of another team »**: created or named in the Administration, given a role,
  bound to a repository (by the settings too) or assigned an API. The session proves nothing: any group of the identity provider whose name
  looks like an identifier makes its members contributors of a space nobody wanted. Nor does a folder or some work kept under that name,
  which these members can write themselves. Belonging to the space that claims is read widely instead: there, a doubt forbids.
- **An archived space counts for nothing** (A2.2): its contributors are not « another team », its claims are closed, neither listed nor counted
  among several teams, even when it is archived while the validation waits. Restored, its members count again, on either side; its claims stay
  closed.
- **Who made the claim never validates it from another space**, even after leaving the space that claims (principle 4). The journal keeps
  their login: somebody whose login the provider changed since is not recognised.
- **The administrator decides when the API would be read outside the company again**, by partners it is open to or, when it is public, by
  people who are not signed in. An [assignment](../api-assignments/README.md) asks the administrator to confirm the partners by name, and
  only an administrator of the instance may read these names while the API has no owner. The rule is one method,
  `OtherTeamClaims.KeptForAdministrator`.
- **What the reason lets one guess.** The person reads « Un administrateur de l'instance tranche : la valider montrerait de nouveau l'API
  hors de l'entreprise ». So a contributor of any space learns that the API was public or open to at least one partner; the reason is the
  same for both, and no company is named.
- **Everything that forbids is read under the lock of the claims**: the option, the other claims, the roles of the person, the partners and
  the visibility. A second claim, or a role received in the space that claims, is seen even when it comes while the validation waits. The
  groups are those of the session.
- **The claim of a space Foundry no longer knows is not shown**, since nobody can validate it. It still counts among « several teams »
  until an administrator refuses it.
- **Who belongs only to the space that claims reads nothing to validate.** Who also contributes to another space reads the claim, with the
  reason why they do not validate it.
- **Refusing stays with the administrators of the instance.**

`PATCH /api/admin/api-claim-validation`, body `{ "active": false }` (`DecideOtherTeamValidation`), under the claims of the Administration.
The option is active until an administrator decides. Each change is an `OtherTeamValidationDecision` (new): who, when and what; deciding what
already holds records nothing. `GET` and `PATCH` give the version of the option in `ETag`; a `PATCH` that names it in `If-Match` is refused
(`SettingChanged`, 412) once someone else decided. A decision holds the lock of the claims: once it is recorded, no validation by another team follows.

## Limits

- The « À valider » zone writes the space by its identifier: the names of the spaces are read by their members and by the administrators.
- A person who administers the instance and belongs to the space that claims does not validate in « À valider », but does in the
  Administration, as for any claim (principle 4 lets the administrator decide).
- The spaces an administrator vouched for are read just before the lock: one that is no longer bound to anything since still counts for that
  validation.
- Nobody is notified. The administrator reads the claims in the Administration, the other teams beside the
  catalogue, the team on the page of the API.
- Several claims may wait on one API, one for each space. Validating one closes the others.
- An owner that comes and goes without any decision recorded (an import from another repository, a change of the settings) closes the
  claim only while it lasts. So does an owner received through a repository the API was imported from neither when the claim was made nor
  now.
- A repository attached or detached after the API left it for another one closes the claim for nothing. The space claims again.
- A claim is validated on the catalogue as it was read just before the lock, which may be waited for half a minute when others write. The
  assignments and the repositories attached are read again under it, so an owner they give is seen. An API that a pass of the catalogue gives
  an owner meanwhile, by a repository the settings bind, or that becomes private or deleted, is assigned to the space of the claim all the
  same, as by a direct assignment.
- The number of claims a day has no limit, and the journal, read again on every call, only grows.

## Storage

| Storage | Claims | Validations |
| --- | --- | --- |
| Files | `.access/api-claims.jsonl`, appended | `.access/api-assignments.jsonl`, with a field `claim` |
| SQLite, PostgreSQL | table `api_claims` | table `api_assignment_decisions` |

Whether another team validates is kept apart: `.access/other-team-validation.jsonl`, or table `other_team_validation_decisions`. A line of it
that cannot be read, the last one cut short included, keeps the validation for the administrators, since it may have disabled it, until an
operator repairs the file. What leaves no trace cannot be noticed: a journal lost, lines removed whole, or another storage mode, which starts
without any decision, and the validation is active again.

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
| A person of another team validates, and the space reads who | A4.6 | #920 AC-01 |
| Nobody of the space that claims validates | A4.6 | #920 AC-02 |
| Several claims go back to the administrator | A4.8 | #920 AC-03 |
| An administrator disables the validation by another team, and the change is traced | A4.7 | #920 AC-04 |
