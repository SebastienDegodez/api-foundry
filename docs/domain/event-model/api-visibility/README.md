# API visibility

Who may read an API: everyone, without signing in, person or agent (public); every signed-in person of the company
(internal, the level of an API no decision changed); or its owner team alone (private). The owner team chooses it on the
page of the API, and each change is a decision of the journal of the visibility: who, for which team, when, the visibility
replaced and the new one (A5.2, principle 7 of the access PRD). Opening an API to chosen partners is another dimension,
not a level: a private API cannot be opened to partners (A5.4).

Contexts: [Catalogue](../catalogue.md), which keeps the decisions through its port `IApiVisibilityJournalGateway` (new);
the owner team is the one the catalogue entry keeps ([API ownership](../api-ownership/README.md)). PRD: A5.2, A5.3, A5.4,
NFR-A02.

```mermaid
timeline
  title API visibility
  section Command
    ChooseApiVisibility : the owner team chooses public, internal or private, an administrator of it for public
  section Query
    ReadApiVisibility : the visibility in force, the owner team of the caller and the journal of the decisions
  section Read Model
    VisibilityDecisions : the journal of the visibility of an API, internal before the first decision
    ApiVisibilityViewModel : the level in force and its decisions, the most recent first
```

## Choose the visibility of an API

Context: Catalogue. Trigger: a person of the owner team chooses it on the page of the API
(`PUT /api/portal/apis/{name}/visibility`, body `{ "visibility": "public" }`); the teams of their identity are read, no
team space is asked; their name is the one of their identity.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ChooseApiVisibility` (new) | `Id: VisibilityDecisionId` (new, given by the entry point), `Api: ApiName`, `Visibility: ApiVisibility` (new: `Internal`, `Public`, `Private`), `Person: text` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the owner team of the API among the caller's teams |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | for public only: the caller administers the instance |
| Reads | Gateway | `IApiVisibilityJournalGateway.Read` (new) | `VisibilityDecisions` (new): the decisions of the API |
| Reads | Clock | `TimeProvider` | the instant of the decision |
| State change | Journal | `IApiVisibilityJournalGateway.Record` (new) | `VisibilityDecision` (new): `VisibilityChange` (the visibility replaced and the new one) and `VisibilityTrace` (the person and the owner team, `VisibilityDecider`, and the instant). `<foundry.decisions.directory>/.catalogue/visibilities.jsonl`, one line per decision, appended; or one row of `api_visibility_decisions` in the database of the state (SQLite or PostgreSQL), the same line; never rewritten |
| Refusal | Exception | `MalformedRequest` (400) | `visibility` missing or none of `public`, `internal`, `private` |
| Refusal | Exception | `VisibilityReservedToOwnerTeam` (403) | `[api]`: « réservé à l'équipe propriétaire »; the caller belongs to no team that owns the API, or the API has none |
| Refusal | Exception | `NotAnAdministrator` (403) | making it public: the caller does not administer the instance |

Rules:

- **Internal by default.** An API no decision changed is internal, as every API was before this feature.
- **The owner team alone.** The first owner team of the API the caller belongs to decides; any other team is refused, the
  visibility unchanged.
- **Public is for an administrator.** Making an API public exposes it to the whole Internet: the caller must also
  administer the instance (reversible, open question Q1 of the story).
- **Traced.** Each change is an entry of the journal, appended, never rewritten; the visibility in force again records
  nothing; an entry already recorded under its identifier is not recorded twice.

## Read the visibility of an API

Context: Catalogue. Trigger: the page of the API (`GET /api/portal/apis/{name}/visibility`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadApiVisibility` (new) | `Api: ApiName` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | whether the catalogue holds the API, and the owner team of the caller |
| Reads | Gateway | `IKeptVisibilitiesGateway.Read` (new) | the decisions of the API |
| Answer | Read Model | `ApiVisibilityViewModel` (new) | `Visibility`, `Team` (the owner team of the caller, none for anyone else), `Decisions` (person, team, instant, from, to; the most recent first) |
| Refusal | Exception | `ApiNotInCatalogue` (404) | the catalogue holds no API of that name |

## Traceability

| Issue | Acceptance criteria | Slices |
| --- | --- | --- |
| #810 | AC-01 (internal by default), AC-02 and AC-06 (the journal), AC-03 (owner team alone) | Choose the visibility of an API, Read the visibility of an API |
