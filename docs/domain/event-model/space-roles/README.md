# Roles in a team space

An administrator of the instance says what the members of a group may do in a team space: read it (reader), work in it
(contributor) or manage it (administrator of the space). Each decision is an entry of the journal of the roles: who, when, which group, the role
replaced and the new one (principle 7 of the access PRD). A team no one set up works as before: the group the space takes
its name from is contributor.

A role gives nothing yet beyond this journal: the use cases still ask `IUserAuthorization` whether the user belongs to the
team space.

Contexts: [Access](../access.md) (new), which keeps the decisions through its port `IRoleJournalGateway` (new). PRD: A2.2,
A2.3, A2.5.

```mermaid
timeline
  title Roles in a team space
  section Command
    DecideSpaceRole : an administrator of the instance gives a group a role, or withdraws it
  section Query
    ListSpaceRoles : the groups that have a role and the journal of the decisions
  section Read Model
    SpaceRoles : the roles the decisions give, the team's own group contributor before any
```

## Give or withdraw a role

Context: Access. Trigger: an administrator of the instance gives a role
(`PUT /api/admin/team-spaces/{space}/roles`, body `{ "group": "GRP-SEC-AUDIT", "role": "reader" }`) or withdraws one
(`DELETE /api/admin/team-spaces/{space}/roles?group=GRP-SEC-AUDIT`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DecideSpaceRole` (new) | `Id: RoleDecisionId` (new, given by the entry point), `Space: TeamSpaceId`, `Choice: GroupRoleChoice` (new: `Group: GroupName` (new), `Role: SpaceRole?` (new: `Reader`, `Contributor`, `Administrator`), none to withdraw), `Person: text` (the name of the caller) |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | the administrators of the instance alone |
| Reads | Gateway | `IRoleJournalGateway.Read` (new) | `SpaceRoles` (new): the roles the decisions of the space give |
| Reads | Clock | `TimeProvider` | the instant of the decision |
| State change | Journal | `IRoleJournalGateway.Record` (new) | `RoleDecision` (new): `RoleChange` (the group, the role replaced and the new one) and `RoleTrace` (who, when). `<foundry.decisions.directory>/.access/roles.jsonl`, one line per decision, appended; or one row of `space_role_decisions` in the database of the state (SQLite or PostgreSQL); never rewritten |
| Refusal | Exception | `NotAnAdministrator` (403) | anyone but an administrator of the instance, a member of the space included |
| Refusal | Exception | `MalformedRequest` (400) | `space`, `group` or `role` cannot be read |

Rules:

- **The strongest role wins.** A person who belongs to several groups has the strongest of their roles; no role takes a right
  away.
- **The team is contributor at the start.** Its group is a line like any other: it is lowered, raised or withdrawn as one.
- **A group is named as the identity provider names it**, compared as written, `acme/payments` included; Foundry does not
  check that it exists.
- **The role in force again records nothing.** Two administrators who decide at the same instant may each leave an entry; the
  last recorded is in force.
- **A whole line that cannot be read stops the reading.** Skipped, the withdrawal of a role would give the role back. The end
  of an append a crash cut short was never acknowledged: it is not read.

## Read the roles

Context: Access. Trigger: `GET /api/admin/team-spaces/{space}/roles`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListSpaceRoles` (new) | `Space: TeamSpaceId` |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | the administrators of the instance alone |
| Reads | Gateway | `IKeptRolesGateway.Read` (new) | the roles the decisions of the space give |
| Outcome | Read Model | `SpaceRolesViewModel` (new) | `Space`; `Roles` (`Group`, `Role`), the team's own group first, then by name; `Decisions` (`Person`, `At`, `Group`, `From`, `To`), the most recent first |
