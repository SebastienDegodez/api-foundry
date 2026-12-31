# Rights on a single API

A [role](../space-roles/README.md) counts for the whole team space. An administrator of the space, or of the instance, may also give a group, or
one person by their e-mail address, a right on a single API of the space: it adds to the role, for that API alone. Foundry then
says where each right comes from.

Contexts: [Access](../access.md), which keeps the decisions through its port `IApiRightJournalGateway` (new);
[Catalogue](../catalogue.md), which tells the APIs a team space owns. PRD: A2.2, A2.3.

```mermaid
flowchart LR
  P[Groups and verified address of the person] --> S{Role in the space}
  S -- none --> N[Nothing, whatever they were given]
  S -- administrator --> M[Manages every API of the space]
  S -- reader or contributor --> G{Given this API?}
  G -- modify --> C[Works on the examples and proposals of this API]
  G -- manage --> A[Also manages this API]
  G -- no --> R[The rights of the role]
```

## Give or withdraw a right

Context: Access. Trigger: `PUT /api/admin/team-spaces/{space}/api-rights`, body
`{ "kind": "person", "name": "karim@acme.example", "api": "acme-payments", "right": "manage" }`, or
`DELETE /api/admin/team-spaces/{space}/api-rights?kind=person&name=karim@acme.example&api=acme-payments`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DecideApiRight` (new) | `Id: RoleDecisionId`, `Space: TeamSpaceId`, `Choice: ApiRightChoice` (new: `On: HeldApi` (new: a `RoleHolder` and an `ApiName`), `Right: ApiRight?` (new), none to withdraw), `Person: text` |
| Reads | Port | `IUserAuthorization.AdministeredTeamSpaces`, `AdministersTheInstance` (new) | the right « Members: Manage »: the team spaces the person administers, every one for an administrator of the instance |
| Reads | Port | `ISpaceApis.OwnedBy` (new, published by Catalogue as `ITeamSpaceApis`) | to give a right: the APIs the space owns that the caller sees |
| Reads | Gateway | `IApiRightJournalGateway.Read` (new) | `ApiRights` (new): the rights the decisions of the space give |
| State change | Journal | `IApiRightJournalGateway.Record` (new) | `ApiRightDecision` (new): who, when, whom, the API, the right replaced and the new one. `<foundry.decisions.directory>/.access/api-rights.jsonl`, one line per decision, or one row of `api_right_decisions` in the database of the state; never rewritten |
| Refusal | Exception | `MembersManagementMissing` (403, new) | a member who administers neither the space nor the instance |
| Refusal | Exception | `NotATeamSpaceMember` (403) | anyone else; the answer is the same for a team space that does not exist |
| Refusal | Exception | `SpaceUnknown` (404) | an administrator of the instance names a team space Foundry does not know: `CheckSpaceKnown` answers before the rest, so that a mistyped identifier gives birth to no space |
| Refusal | Exception | `ApiNotOwnedBySpace` (404, new) | the space does not own the API, or the caller does not see it |
| Refusal | Exception | `MalformedRequest` (400) | what cannot be read, a right other than `modify` and `manage` included |

Rules:

- **It adds, it never takes away.** To give less, lower the role in the team space.
- **It covers one API, every version included**, and no other API of the space.
- **It opens no team space.** Someone without a role in the space is given nothing by it: their role is given first.
- **It counts while the space owns the API.** Once the API belongs to another team, the right gives nothing on it; it is
  still shown and can be withdrawn. Until then the person may still decide on the proposals this team space keeps about the API, and
  add some, as its contributors may; none of them opens a pull request.
- **An [assignment](../api-assignments/README.md) withdraws it.** Once an administrator of the instance assigns the API to another space, or
  withdraws an assignment that gave it to this one, the right is withdrawn, in their name: it does not come back with the API.
- **« API: Modify » lets a reader work on this API**: propose examples, decide on its proposals, open their pull requests, review
  its migration guides. « API: Manage » adds who may read the API, its recette address
  and the end of a version. « API: Read » is not given on a single
  API: every role reads them all.
- **The API is the one the examples are for**: the API the contract describes, whatever brought it (file, repository, Microcks,
  scenarios, Arazzo), the one the proposal is about.
- **The pages say it first.** `ListMyTeamSpaces` names, for a team space the person only reads, the APIs they may change. Their
  actions are active on the screens about such an API (generation, review, preview, candidates of the traffic), and everywhere
  else disabled with the reason. A contract file names its API only to Foundry: the action stays active, and Foundry refuses it
  for another API.
- **The rest of the space stays closed**: its settings, dictionaries, traffic, audits and subscriptions ask a role. So does the pull
  request that corrects a contract from its audit or updates it from the traffic, which rests on both.
- **A private API is not told to an administrator who is not of its team**: refused as one that does not
  exist, and what was decided on it is left out of the rights and of the journal they read. Someone of its team who administers the
  instance sees and withdraws it.
- **Withdrawn, it stops at the next request.** The rights are read again at each request; a journal that cannot be read fails
  every request that asks a right (500), as the journal of the roles does.
- **The decisions have a journal of their own.** In that of the roles, a replica of an earlier version would read one as the
  withdrawal of a role.

## Read the rights

Context: Access. Trigger: `GET /api/admin/team-spaces/{space}/api-rights`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListApiRights` (new) | `Space: TeamSpaceId` |
| Reads | Port | `IUserAuthorization.TeamSpaces`, `AdministersTheInstance` | the members of the space, and the administrators of the instance; anyone else is refused with `NotATeamSpaceMember` (403), and a space Foundry does not know, for these administrators, with `SpaceUnknown` (404) |
| Reads | Port | `ISpaceApis.OwnedBy` and `HiddenFrom` (new), `IKeptApiRightsGateway.Read` (new) | the APIs a right may be given on, the decisions |
| Outcome | Read Model | `ApiRightsViewModel` (new) | `Space`; `Apis`, by name; `Given` (`Kind`, `Name`, `Api`, `Right`, `Person`, `At`), by API; `Decisions`, the most recent first |

## Say where a right comes from

Context: Access. Trigger: `GET /api/admin/team-spaces/{space}/api-rights/explained?api=acme-payments`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ExplainApiRights` (new) | `Space: TeamSpaceId`, `Api: ApiName` |
| Reads | Port | `IUserAuthorization.TeamSpaces`, `AdministersTheInstance` | the members of the space, and the administrators of the instance; anyone else is refused with `NotATeamSpaceMember` (403), and a space Foundry does not know, for these administrators, with `SpaceUnknown` (404) |
| Decision | Domain | `ApiRights.Explain` (new) | for each group and person, their role in the space and the decision on this API, kept only when it gives more than the role |
| Outcome | Read Model | `ExplainedApiRightsViewModel` (new) | `Rights` (`Kind`, `Name`, `Role`, `Right`, `Given` (`Person`, `At`), none when the right comes from the role) |

Foundry does not know who belongs to a group: it explains the group, never its members. Someone shown
without a role was only given the API: the right counts when one of their groups has a role in the space.

## The « Droits » screen

`#rights`, for every member of the space and the administrators of the instance. Below the roles of the space, « Droits sur {API} » shows for the API chosen who
has which right and why, adds an exception and withdraws it. The table of the roles names the exceptions of each group and
person, and the journal holds the decisions on the roles and on the exceptions, the most recent first. An exception on an API
that left the space is listed apart, without effect, still to withdraw. When the rights on the APIs cannot be read, the roles stay
shown.

A member who administers neither the space nor the instance sees all of it and changes nothing: the forms are left out, the other
actions disabled, described by the right missing, « Members: Manage », and by who can give it.
