# Creation and name of a team space

An administrator of the instance creates the space of a team, by an identifier that never changes and a name that may, so that a
team is welcomed whatever its groups are called at the identity provider. Each creation and each new name is an entry of the
journal of the spaces: who, when, which space, the name replaced and the new one (principle 7 of the access PRD).

A space born elsewhere stays as it was: a group whose name is a valid identifier opens the space of its name as contributor,
before and after this feature.

Contexts: [Access](../access.md), which keeps the decisions through its port `ISpaceJournalGateway` (new). PRD: A2.2, A2.3.

```mermaid
timeline
  title Creation and name of a team space
  section Command
    CreateTeamSpace : an administrator of the instance creates a space
    RenameTeamSpace : an administrator of the instance changes the name of a space
  section Query
    ListTeamSpaces : the team spaces, their names and the journal
    ListMyTeamSpaces : the team spaces of a person, with their names
  section Read Model
    SpaceRegister : the spaces the decisions created or named, and the name of each
```

## Create a space

Context: Access. Trigger: `POST /api/admin/team-spaces`, body `{ "space": "paiements", "name": "Équipe Paiements" }`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `CreateTeamSpace` (new) | `Id: RoleDecisionId` (given by the entry point), `Typed: TypedSpace` (new: the identifier and the name, as typed), `Person: text` (the name of the caller) |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | asked before what was typed is read |
| Reads | Port | `IExistingSpaces.Read`, `Reserved` (new) | the spaces born elsewhere (below), and the group of the administrators |
| Reads | Gateway | `ISpaceJournalGateway.Read` (new) | `SpaceRegister` (new): the spaces the decisions created or named |
| Reads | Clock | `TimeProvider` | the instant of the decision |
| State change | Journal | `ISpaceJournalGateway.Record` (new) | `SpaceDecision` (new): `SpaceChange` (the step, the identifier and the name) and `RoleTrace` (who, when). `<foundry.decisions.directory>/.access/spaces.jsonl`, one line per decision, appended; or one row of `team_space_decisions` in the database of the state (SQLite or PostgreSQL); never rewritten |
| Refusal | Exception | `NotAnAdministrator` (403) | anyone else: the same answer whatever they typed, so that nothing tells them which spaces exist |
| Refusal | Exception | `SpaceIdentifierTaken` (409, new) | a space has this identifier, whatever it was born from |
| Refusal | Exception | `SpaceJournalDamaged` (503, new) | a line of the journal whose identifier nobody can read: no identifier is known to be free until an operator repairs it |
| Refusal | Exception | `SpaceIdentifierUnreadable` (422, new) | not a `TeamSpaceId`, or longer than 63 characters |
| Refusal | Exception | `SpaceIdentifierReserved` (422, new) | the group of the administrators of the instance, never a team space |
| Refusal | Exception | `SpaceNameUnreadable` (422, new) | no letter nor digit, more than 100 characters, or a character nobody sees |

Rules:

- **An identifier is taken whatever the space was born from.** Created or named here; a role or a right on an API was decided in it; the settings
  bind a repository to it; it has a folder under the directory of the team spaces; the state of the instance keeps anything under it
  (proposals, delivered examples, audits, AI calls, counts, memory, decisions, setups), long after its last proposal is forgotten;
  or it is one of the administrator's own spaces.
- **A group that left no trace is not known.** The identity provider does not list its groups: a space created with the name of
  such a group has that group as contributor from the start. The form says so.
- **Of two administrators who create a space at once, one is refused.** The journal admits a creation again under its lock,
  whatever the storage; the other one reads that the identifier is taken.
- **A role gives birth to no space.** An administrator of the instance creates a space before they give a role or a right in it: one
  Foundry does not know is refused with `SpaceUnknown` (404), so that a mistyped identifier opens nothing.
- **Creating a space names nobody.** It opens to the group or the person then [given a role](../space-roles/README.md) in it; until
  then only the administrators of the instance see it.
- **A name is any text a person can read whole**, in any language, kept as typed and shown as text, never as HTML nor Markdown.
  Control characters, line breaks, zero-width characters, the fillers drawn as blanks and those that reverse the direction of the text are refused.
- **Two spaces may have the same name**: the identifier is always shown beside it, « Paiements Europe · paiements ».

## Rename a space

Context: Access. Trigger: `PUT /api/admin/team-spaces/{space}`, body `{ "name": "Paiements Europe" }`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `RenameTeamSpace` (new) | `Id`, `Typed`, `Person`, as above |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | asked before what was typed is read |
| Reads | Port, Gateway | `IExistingSpaces.Read`, `ISpaceJournalGateway.Read` | the spaces Foundry knows |
| State change | Journal | `ISpaceJournalGateway.Record` | `SpaceDecision`, as above |
| Refusal | Exception | `NotAnAdministrator` (403) | anyone else, whatever the space |
| Refusal | Exception | `SpaceUnknown` (404, new) | Foundry knows no such space |
| Refusal | Exception | `SpaceArchived` (409) | the space is [archived](../space-archives/README.md) |
| Refusal | Exception | `SpaceIdentifierUnreadable`, `SpaceNameUnreadable` (422) | as above |

Rules:

- **Only the name changes.** The identifier, the addresses, the APIs, the members and their roles stay.
- **Any space Foundry knows takes a name**, one born from a group included.
- **The name in force again records nothing.** Of two administrators who rename a space at once, the last recorded wins; the name
  replaced is read from the order of the journal, so the trace stays true.

## Read the spaces and their names

Context: Access. Triggers: `GET /api/admin/team-spaces`, `GET /api/my-team-spaces`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListTeamSpaces`, `ListMyTeamSpaces` | none |
| Reads | Port | `IUserAuthorization.TeamSpaces`, `AdministersTheInstance` | the person's own team spaces; every known one for an administrator of the instance |
| Reads | Port | `IExistingSpaces.Read` | answered by Access itself (roles, rights on an API), Team context (`IDeclaredTeamSpaces`: bindings and folders) and the layout of the state, by team space, whatever the store (`IStateSpaces`, identifiers only) |
| Reads | Gateway | `IKeptSpacesGateway.Read` (new) | the names and the journal |
| Outcome | Read Model | `TeamSpacesViewModel` | `Spaces`, by identifier; `Manageable`, whether the person creates and renames them; `Names` (`Space`, `Name`), for those that have one; `Decisions` (`Person`, `At`, `Space`, `Created`, `From`, `To`), the most recent first, none for a member |
| Outcome | Read Model | `MyTeamSpacesViewModel` | each space with its `DisplayName`, none without one |

Rules:

- **The name is for who works in the space or administers the instance**: the top bar, the choice of the space, the Settings, the rights and the
  Administration.
- **The identifier alone goes elsewhere**: the owner team of an API, `llms.txt`, the Markdown of the portal, the CLI, the notices and the
  exports. The name enters neither the catalogue nor what a partner reads.
- **A guide that writes a name is withheld from the partners.** Every identifier and every name ever given, present or past, is
  told to the pass of the partner views (`IGivenSpaceNames`), which withholds the texts that write one
  ([Change notices of the partner portal](../partner-changes/README.md)). A name that is a common word, « Paiements » for example,
  withholds the texts of every guide that writes that word, for good: the hint of the form says so.
- **A line of the journal this version cannot apply stops nobody**: a step a later version adds, or a damaged line. The spaces and the
  other names are read, the identifier the line holds stays taken, and the space keeps the last name that reads. The texts of the guides are then withheld
  from every partner, since the line may hold a name, and the log says so.
- **A source of the spaces that cannot be read is left out of the list**, and the operator is told; a creation or a new name fails
  instead, since an identifier must not be taken for a free one.

## Traceability

| Criterion | PRD | Story |
| --- | --- | --- |
| A space created opens to the group named in it, and the journal keeps its creation | A2.2, A2.3 | #914 AC-01 |
| The name changes, the identifier and the APIs stay | A2.2 | #914 AC-02 |
| A taken identifier is refused, whatever the space was born from | A2.2 | #914 AC-03 |
| Only an administrator of the instance creates or renames a space | A2.2 | #914 AC-04 |
| A space born from its group keeps its role | A2.2 | #914 AC-05 |
