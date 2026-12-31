# Roles in a team space

An administrator of the space, or of the instance, says what the members of a group, or one person named by their e-mail address, may do in a team space: read it (reader), work in it
(contributor) or manage it (administrator of the space). Each decision is an entry of the journal of the roles: who, when, whom, the role
replaced and the new one (principle 7 of the access PRD). A team no one set up works as before: the group the space takes
its name from is contributor.

The roles are read again at each request: one given or withdrawn counts from the next request on.

Contexts: [Access](../access.md) (new), which keeps the decisions through its port `IRoleJournalGateway` (new). PRD: A2.2,
A2.3, A2.5.

```mermaid
timeline
  title Roles in a team space
  section Command
    DecideSpaceRole : an administrator of the space or of the instance gives a group or a person a role, or withdraws it
  section Query
    ListMyTeamSpaces : the team spaces of a person, those they may change, and the single APIs given to them
    ListTeamSpaces : the team spaces whose members the person may see
    ListSpaceRoles : who has a role and the journal of the decisions
  section Policy
    Rights of a role : a reader sees the team space and changes nothing there
  section Read Model
    SpaceRoles : the roles the decisions give, the team's own group contributor before any
```

## Give or withdraw a role

Context: Access. Trigger: an administrator of the space or of the instance gives a role
(`PUT /api/admin/team-spaces/{space}/roles`, body `{ "kind": "group", "name": "GRP-SEC-AUDIT", "role": "reader" }`, or `"kind": "person"` with an address) or withdraws one
(`DELETE /api/admin/team-spaces/{space}/roles?kind=group&name=GRP-SEC-AUDIT`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DecideSpaceRole` (new) | `Id: RoleDecisionId` (new, given by the entry point), `Space: TeamSpaceId`, `Choice: RoleChoice` (new: `Holder: RoleHolder` (new: a `GroupName` or a `PersonEmail`), `Role: SpaceRole?` (new: `Reader`, `Contributor`, `Administrator`), none to withdraw), `Person: text` (the name of the caller) |
| Reads | Port | `IUserAuthorization.AdministeredTeamSpaces`, `AdministersTheInstance` (new) | the right « Members: Manage »: the team spaces the person administers, every one for an administrator of the instance |
| Reads | Gateway | `IRoleJournalGateway.Read` (new) | `SpaceRoles` (new): the roles the decisions of the space give |
| Reads | Clock | `TimeProvider` | the instant of the decision |
| State change | Journal | `IRoleJournalGateway.Record` (new) | `RoleDecision` (new): `RoleChange` (the group or the person, the role replaced and the new one) and `RoleTrace` (who, when). `<foundry.decisions.directory>/.access/roles.jsonl`, one line per decision, appended; or one row of `space_role_decisions` in the database of the state (SQLite or PostgreSQL); never rewritten |
| Refusal | Exception | `MembersManagementMissing` (403, new) | a member who administers neither the space nor the instance |
| Refusal | Exception | `NotATeamSpaceMember` (403) | anyone else; the answer is the same for a team space that does not exist |
| Refusal | Exception | `SpaceUnknown` (404) | an administrator of the instance names a team space Foundry does not know: `CheckSpaceKnown` answers before the rest, so that a mistyped identifier gives birth to no space |
| Refusal | Exception | `MalformedRequest` (400) | `space`, `kind`, `name` or `role` cannot be read |

Rules:

- **A space is run by its own administrators.** They name its members, themselves included, without the administrator of the
  instance; and nothing of another team space is told to them.
- **An administrator of the instance keeps the right in every team space**, so a space left without an administrator is never
  blocked.
- **The strongest role wins.** A person who belongs to several groups has the strongest of their roles; no role takes a right
  away.
- **The team is contributor at the start.** Its group is a line like any other: it is lowered, raised or withdrawn as one.
- **A group is named as the identity provider names it**, compared as written, `acme/payments` included; Foundry does not
  check that it exists.
- **A person is named by their address before they ever sign in**, compared whatever its case. The role counts only when the
  identity provider says it verified that address (`email_verified`), in the token of the request: one it leaves unsaid opens
  nothing. An address given to someone else gives them the role: withdraw it when the person leaves.
- **The role in force again records nothing.** Two administrators who decide at the same instant may each leave an entry; the
  last recorded is in force.
- **A whole line that cannot be read stops the reading.** Skipped, the withdrawal of a role would give the role back. The end
  of an append a crash cut short was never acknowledged: it is not read.

## Read the roles

Context: Access. Trigger: `GET /api/admin/team-spaces/{space}/roles`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListSpaceRoles` (new) | `Space: TeamSpaceId` |
| Reads | Port | `IUserAuthorization.TeamSpaces`, `AdministersTheInstance` | the members of the space, and the administrators of the instance |
| Reads | Gateway | `IKeptRolesGateway.Read` (new) | the roles the decisions of the space give |
| Outcome | Read Model | `SpaceRolesViewModel` (new) | `Space`; `Manageable`, whether the person may change them; `Roles` (`Kind`, `Name`, `Role`), the team's own group first, then the groups, then the persons, each by name; `Decisions` (`Person`, `At`, `Kind`, `Name`, `From`, `To`), the most recent first |
| Refusal | Exception | `NotATeamSpaceMember` (403) | neither a member of the space nor an administrator of the instance |
| Refusal | Exception | `SpaceUnknown` (404) | an administrator of the instance names a team space Foundry does not know; an archived one is still read |

## Choose a team space

Context: Access. Trigger: `GET /api/admin/team-spaces`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListTeamSpaces` (new) | none |
| Reads | Port | `IUserAuthorization.TeamSpaces`, `AdministersTheInstance` | the person's own team spaces; an administrator of the instance is also offered every one Foundry knows |
| Reads | Port, Gateway | `IExistingSpaces.Read`, `IKeptSpacesGateway.Read` | the team spaces Foundry knows and their names ([creation and name of a team space](../space-creation/README.md)) |
| Outcome | Read Model | `TeamSpacesViewModel` (new) | `Spaces`, by identifier, with their names |

The identity provider does not list its groups: a team space that left no trace in Foundry is not offered.

## What a role allows

Context: Access decides, `IUserAuthorization` answers the use cases of every context. Trigger: any request of a signed-in
person.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Gateway | `IKeptRolesGateway.ReadAll` (new) | `InstanceRoles` (new): the roles decided in every team space, once per request |
| Decision | Domain | `InstanceRights.HeldBy` | the groups and the verified address of the person give `UserRights`: the team spaces they belong to, those they may change, those whose APIs they manage, and the [rights on single APIs](../api-rights/README.md) |
| Reads | Port | `IUserAuthorization.RequireChange` (new), `ChangeableTeamSpaces` (new) | asked by the use cases that change something; with an API, they also let through a reader who was given it |
| Reads | Port | `IUserAuthorization.ManageableTeamSpaces` (new) | asked by the use cases that manage an API: the team spaces the person administers, and those where they were given this API |
| Refusal | Exception | `NotATeamSpaceMember` (403) | neither the person nor their groups have a role in the team space |
| Refusal | Exception | `ReaderMayNotChange` (403, new) | the person only reads the team space: the right « API: Modify » is missing, on the API too when the request is about one |
| Refusal | Exception | `TrafficChangeMissing` (403, new) | the person only reads the team space whose traffic they would change: the right « Traffic: Modify » is missing |
| Refusal | Exception | `ApiManagementMissing` (403, new) | the person belongs to the team that owns the API, neither administers its space nor was given this API: the right « API: Manage » is missing |

```mermaid
flowchart LR
  P[Groups and verified address of the person] --> H{Strongest role in the space}
  H -- none --> N[Not a member: 403]
  H -- reader --> R[Reads; a change is refused: 403]
  H -- contributor --> C[Reads and changes]
  H -- administrator of the space --> M[Reads, changes, manages the APIs and the members]
```

Rules:

- **The use case refuses, not the API.** Each use case that changes something for a team space asks the right itself, for the
  person it runs for; no filter of the API refuses first. An architecture rule names a command that would not. Two change a
  team space for no person: the automatic acceptance and the automatic merge, which apply the rule the team wrote.
- **Previewing a contract from the traffic keeps the document shown**, for any member, a reader included: the traffic alone decides
  what it says, and only a contributor accepts it.
- **A reading refuses too.** Each use case that reads a team space asks that the person belongs to it before it reads anything; the
  API only chooses the team space of the request among the person's own.
- **An API is managed by an administrator of the space that owns it**, or by someone given this very API ([rights on a single API](../api-rights/README.md)). Its visibility, its recette address and the end of a version
  ask the right « API: Manage », which adds to the ownership of the API and never replaces it: administering another space, or the
  instance, does not give it, and making an API public asks for an administrator of the instance too. A member of the owner
  team without the right reads them, and the pages show the action disabled with the right missing.
- **The members are managed by an administrator of the space**, or of the instance: « Members: Manage ». Every member sees
  them, and the « Droits » screen shows a member the changes disabled with the right missing.
- **What partners see is decided by an administrator of the space that owns the API**: « Partners: Manage », for its openings and
  its masks. It is not given with a single API; the other members of the owner team see the openings.
- **The traffic is changed by a contributor**: « Traffic: Modify », to import a HAR file, decide a divergence, confirm or correct a path
  pattern. The right given on a single API does not give it: the traffic belongs to the team space. Accepting a contract proposed from the
  traffic, auditing the contracts and opening the pull request that corrects or updates one ask « API: Modify ».
- **The settings of the space are changed by an administrator of it**: « Team context: Manage », for the language of its pull
  requests, the retention of its traffic, and its setup once made. The rest of the team context (dictionaries, memory, confidence threshold, first
  launch) is changed by a contributor.
- **The rest of an API is changed by its owner.** Its migration guides and its SDK
  repository are decided by a person who may change the team space that owns it; a reader of that space is answered as anyone
  outside the owner team, and the pages offer them no change.
- **A role in a second team space asks the person to choose.** A request that names no team space is refused with
  `TeamSpaceNotChosen` (400) when the person belongs to several. The web page reads their team spaces
  (`ListMyTeamSpaces`, `GET /api/my-team-spaces`), lets them choose one, keeps the choice in the browser and names it in the
  `Foundry-Team-Space` header of every request, downloads included.
- **A reader reads why before they try.** The web page keeps the actions that change the team space shown and disabled, each
  described by the right missing; Foundry refuses them all the same.
- **A token does not administer by default.** It says who the person is, not that they are the one who acts: an agent they connected, or a program, reads and
  proposes as a contributor does, never [decides on a proposal](../proposal-review/README.md#rules), and manages neither a space, nor an API, nor the instance. Only a person's choice changes that: a [personal token « Administration »](../personal-tokens/README.md), or [what they gave an agent to administer](../agent-connection/README.md#give-something-to-administer). The person administers from the web page, or from
  a page whose client the instance names (`FOUNDRY_OIDC_PERSON_CLIENTS`). Naming there the client of a script lets it administer: possible, discouraged. A token that carries `foundry_space` is an agent's, whatever its client.
- **The administrators' group of the instance is never a team space**, whatever its role.
- **A journal of the roles that cannot be read fails every request that asks a right in a team space** (500): no right is
  guessed. The roles are awaited five seconds at most. The Settings screen still says that the database does not answer.

## Who administers the instance

`IUserAuthorization.AdministersTheInstance` answers from the configuration of the instance alone (A2.1). A person administers it when the
identity provider says, in the identity of the request:

- they belong to the group `foundry.admin.group` (`foundry-admins` by default), or
- their address is one of `foundry.admin.emails`, whatever its case, and the provider verified it (`email_verified` at `true`). An address
  it leaves unsaid opens nothing. A person signed in with GitHub is known by
  their primary address, when it is verified.

Rules:

- **Never a partner, a personal token nor an agent**, whatever the group or the address they carry.
- **Nobody withdraws them from the Administration.** A member of the group leaves with the group, at the provider; a person named leaves
  when the configuration no longer names them, at the next start. An address given to someone else makes them an administrator: remove it
  when the person leaves.
- **A value that is no address stops the start**, naming it.

### Traceability

| Criterion | PRD | Story |
| --- | --- | --- |
| A person named administers the instance without any group | A2.1 | #1075 AC-01 |
| The group keeps its effect | A2.1 | #1075 AC-02 |
| An address the provider does not say verified gives nothing | A2.1 | #1075 AC-03 |
| Never a partner, never a personal token | A2.1 | #1075 AC-04 |
| Nothing withdraws a person named from the Administration | A2.1 | #1075 AC-05 |
| A value that is no address stops the start | A2.1 | #1075 AC-06 |
| The agent of an administrator does not administer the instance | principle 5 | #1089 AC-01 |
| An agent does not administer a space | principle 5 | #1089 AC-02 |
| An agent does not manage an API | principle 5 | #1089 AC-03 |
| A token does not administer by default, whatever the provider writes in it | principle 5 | #1101 AC-01 |
| The person administers from the web page | principle 5 | #1101 AC-02 |
| The client of a page the instance names keeps the administration of the person | principle 5 | #1101 AC-03 |
| A token that carries `foundry_space` is an agent's, whatever its client | principle 5 | #1101 AC-04 |
| An agent keeps what a contributor does, less the review | principle 5 | #1089 AC-04 |
