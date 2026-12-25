# Ask to join a team space

A person who has no role in a team space asks to join it. An administrator of the space, or of the instance, accepts with a role or
refuses. Nobody has to know whom to write to, and nobody types an address by hand.

Context: [Access](../access.md). An acceptance is a decision of the [journal of the roles](../space-roles/README.md), like a role given
directly. PRD: A2.10, A2.11, A3.4.

```mermaid
timeline
  title Ask to join a team space
  section Command
    AskToJoin : a person signed in to the web page asks to join a team space
    WithdrawJoinRequest : the person takes their request back
    AcceptJoinRequest : an administrator gives a role, which closes the request
    RefuseJoinRequest : an administrator refuses
  section Query
    ListJoinableSpaces : the person reads the spaces they may ask for, and their requests
    ListJoinRequests : an administrator reads the requests that wait for them
  section Read Model
    JoinRequests : what the journal of the requests and the roles in force make of each request
```

## When a request waits

A request waits as long as two things hold: it is the last thing recorded of this person for this space, and nobody gave them a role
there since. The journal of the requests keeps what was asked, withdrawn and refused. It never keeps an acceptance: the role is the
acceptance.

- **One write accepts.** The role is given and the request is closed by the same line, so no crash can leave one without the other.
- **A role given directly closes the request too**, whoever gives it and wherever. The next reading no longer shows the request. Given
  while the request is accepted, it is recorded before the acceptance, which is then refused, or after it, and then it stands.
- **A role withdrawn later does not bring the request back.** Each entry holds how many roles the person had been given there until
  then; no clock is compared.
- **One decision at a time.** Asking, withdrawing, refusing and accepting hold the same lock. Of two administrators who answer at once,
  one answer counts, and the other reads `JoinRequestNotWaiting`.

## Ask

Trigger: `POST /api/my-join-requests`, body `{ "space": "paiements" }`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AskToJoin` (new) | `Id: JoinRequestId` (given by the entry point), `Space: TeamSpaceId` |
| Reads | Port | `IPersonSignedIn` | the name of the person and their verified address |
| Reads | Port | `IUserAuthorization.TeamSpaces` | the spaces where the person, or one of their groups, has a role |
| Reads | Port | `IJoinableSpaces` (new) | the spaces Foundry knows, without the group of the administrators of the instance |
| State change | Journal | `IJoinRequestJournalGateway.Record` (new) | `JoinEntry` (new): the step, the request, who, when, and the roles given until then |
| Refusal | Exception | `WebSignInRequired` (403) | a token, an agent, a pipeline, or an identity that does not come from the web page |
| Refusal | Exception | `NotAnInternalUser` (403) | a person of a partner company, stopped at the entry point |
| Refusal | Exception | `AddressNotVerified` (403, new) | the provider does not say that it verified the address |
| Refusal | Exception | `AlreadyInTeamSpace` (409, new) | the person has a role there |
| Refusal | Exception | `JoinRequestAlreadyWaiting` (409, new) | a request of theirs waits for this space |
| Refusal | Exception | `TooManyJoinRequests` (429, new) | ten requests in the last 24 hours |
| Refusal | Exception | `SpaceUnknown` (404) | Foundry does not know the space |
| Refusal | Exception | `JoinRequestsUnreadable` (503, new) | the journal of the requests, or that of the roles, cannot be read |

Rules:

- **The address is the one the provider verified**, whatever its case, as for a role given by name. A provider that says nothing has
  not verified it: the person reads who to contact, and no name of a space.
- **One request at a time for a space, ten a day in all**, those withdrawn or refused included. A person refused may ask again.

`DELETE /api/my-join-requests/{id}` (`WithdrawJoinRequest`) takes a request back. The request of someone else is refused as one that
never was (`JoinRequestNotWaiting`, 404).

## Read the spaces to join

Trigger: `GET /api/my-join-requests`, page « Join a space ». A person of no space reads it in place of the screens of a team;
an administrator of the instance of no space arrives on the Administration (A3.4), and opens it from the menu. Inside Microcks nobody
joins a space: a person of none reads that it is done on the page of Foundry.

The answer (`JoinableSpacesViewModel`) holds the address the requests carry, null when it is not verified, and each space: its
identifier, its name, and the last request of the person, waiting or refused. It holds nothing else of a space: no member, no
administrator, no API. A space that no longer exists leaves the list, unless a request still waits for it, so that the person may take
it back.

## Answer

Trigger: `GET /api/admin/join-requests`, zone « Requests to join » of « Rights »; `POST …/{id}/acceptance`, body
`{ "role": "contributor" }`; `POST …/{id}/refusal`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AcceptJoinRequest` (new) | `Id: RoleDecisionId`, `Request: JoinRequestId`, `Role: SpaceRole?`, Contributor when none is named, `Person: text` |
| Trigger | Command | `RefuseJoinRequest` (new) | `Request: JoinRequestId`, `Person: text` |
| Reads | Port | `IPersonSignedIn` | the person who answers, and their verified address |
| Reads | Port | `IUserAuthorization.AdministeredTeamSpaces`, `AdministersTheInstance` | the right « Members: Manage » |
| State change | Journal | the journal of the roles | `RoleDecision`: the address of the person, the role given, who accepted and when |
| State change | Journal | `IJoinRequestJournalGateway.Record` | the refusal |
| Refusal | Exception | `WebSignInRequired` (403) | a token, an agent, or an identity that does not come from the web page |
| Refusal | Exception | `AddressNotVerified` (403, new) | an identity without a verified address, such as a service account |
| Refusal | Exception | `JoinRequestNotWaiting` (404, new) | answered, withdrawn, unknown, or for a space the caller does not administer: one same answer |
| Refusal | Exception | `SpaceUnknown` (404) | the space no longer exists: it opens to nobody, and the request may still be refused |

Rules:

- **A person answers, by themselves.** An agent or a service account with the rights of an administrator does not. An administrator whose
  address is not verified gives the role directly.
- **The administrators of the space answer; those of the instance answer for every space.**
- **A space has no administrator when no group and no person has that role there.** Its requests are marked for the administrator of the
  instance. A group with the role counts, since Foundry does not know who is in it.
- **The request of another space is not told**, not even by its identifier.
- **Any role that could be given directly**, and no other.
- **The person reads « Request refused », not by whom.**

## Limits

- A role that reaches the person by one of their groups does not close their request: Foundry does not know who is in a group. The
  request waits until it is answered or withdrawn. Accepting it then gives the person a role by name, which stays once they leave the
  group: refuse it when the group is enough.
- Nobody is notified. An administrator reads the requests in « Rights », and the person asks on the page whether they were answered.

## Storage

| Storage | Requests | Acceptances |
| --- | --- | --- |
| Files | `.access/join-requests.jsonl`, appended | `.access/roles.jsonl` |
| SQLite, PostgreSQL | table `space_join_requests` | table `space_role_decisions` |

The files hold the lock of the requests, then that of the roles, while an acceptance is decided and written; the databases do both in
one transaction. A role given directly takes the lock of the roles in files, and that of the requests in PostgreSQL. A line that cannot be read
stops the requests (503) and nothing else, since skipping a refusal would make the request wait again. The log says it once.

## Traceability

| Criterion | PRD | Story |
| --- | --- | --- |
| A person without a space asks, reads « Request pending », and the administrator sees the request | A2.10 | #916 AC-01 |
| Accepting gives Contributor by default, in the journal of the roles with who and when | A2.11 | #916 AC-02 |
| A refused person reads « Request refused » and has no access | A2.11 | #916 AC-03 |
| One request at a time for a space | A2.10 | #916 AC-04 |
| The administrator of another space does not see the request | A2.11, A3.4 | #916 AC-05 |
| An address that is not verified asks nothing | A2.10 | #916 example 6 |
| A space without administrator goes to the administrator of the instance | A2.11 | #916 example 7 |
| A request withdrawn is no longer seen, and may be made again | A2.10 | #916 example 8 |
| A role given directly closes the request | A2.11 | #916 example 9 |
| An administrator of the instance of no space arrives on the Administration | A3.4 | #916 |
