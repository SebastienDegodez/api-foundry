# API visibility

Who may read an API: everyone, without signing in, person or agent (public); every signed-in person of the company
(internal, the level of an API no decision changed); or its owner team alone (private). A person who manages the API for its owner team chooses it on the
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
    ChooseApiVisibility : an administrator of the owner team's space chooses public, internal or private, for public one who also administers the instance
    ProjectPublicCatalogue : at each pass and after each decision, the « public » view, the public APIs alone
  section Query
    ReadApiVisibility : the visibility in force, the owner team of the caller and the journal of the decisions
    ReadPublicCatalogue : without signing in, the index of the public APIs (llms.txt)
    ReadPublicApi : without signing in, the Markdown of a public API, any other as a missing one
  section Read Model
    VisibilityDecisions : the journal of the visibility of an API, internal before the first decision
    ApiVisibilityViewModel : the level in force and its decisions, the most recent first
    PublicCatalogueView : the public APIs, their version, protocol and operations, nothing of a team
```

## Choose the visibility of an API

Context: Catalogue. Trigger: a person who manages the APIs of the owner team chooses it on the page of the API
(`PUT /api/portal/apis/{name}/visibility`, body `{ "visibility": "public" }`); the teams of their identity are read, no
team space is asked; their name is the one of their identity.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ChooseApiVisibility` (new) | `Id: VisibilityDecisionId` (new, given by the entry point), `Api: ApiName`, `Visibility: ApiVisibility` (new: `Internal`, `Public`, `Private`), `Person: text` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the owner team of the API among the team spaces the caller administers (`IUserAuthorization.ManageableTeamSpaces`) |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | for public only: the caller administers the instance |
| Reads | Gateway | `IApiVisibilityJournalGateway.Read` (new) | `VisibilityDecisions` (new): the decisions of the API |
| Reads | Clock | `TimeProvider` | the instant of the decision |
| State change | Journal | `IApiVisibilityJournalGateway.Record` (new) | `VisibilityDecision` (new): `VisibilityChange` (the visibility replaced and the new one) and `VisibilityTrace` (the person and the owner team, `VisibilityDecider`, and the instant). `<foundry.decisions.directory>/.catalogue/visibilities.jsonl`, one line per decision, appended; or one row of `api_visibility_decisions` in the database of the state (SQLite or PostgreSQL), the same line; never rewritten |
| Refusal | Exception | `MalformedRequest` (400) | `visibility` missing or none of `public`, `internal`, `private` |
| Refusal | Exception | `VisibilityReservedToOwnerTeam` (403) | `[api]`: « réservé à l'équipe propriétaire »; the caller belongs to no team that owns the API, or the API has none |
| Refusal | Exception | `ApiManagementMissing` (403) | `[team space]`: the caller belongs to the owner team without the right « API: Manage » |
| Refusal | Exception | `NotAnAdministrator` (403) | making it public: the caller does not administer the instance |

Rules:

- **Internal by default.** An API no decision changed is internal, as every API was before this feature.
- **The owner team alone, by who manages its APIs.** The first owner team whose space the caller administers decides (the
  right « API: Manage », [roles in a team space](../space-roles/README.md)); a reader or a contributor of the owner team, and
  any other team, are refused, the visibility unchanged.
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
| Answer | Read Model | `ApiVisibilityViewModel` (new) | `Visibility`, `Team` (the owner team the caller manages the API for, none for anyone else), `MissingRightIn` (the owner team they belong to without the right, none otherwise), `Decisions` (person, team, instant, from, to; the most recent first) |
| Refusal | Exception | `ApiNotInCatalogue` (404) | the catalogue holds no API of that name, or it is private to a team the caller is not of |

## Write the « public » view

Context: Catalogue. Trigger: the end of each pass of the projection, as a step of its own (it runs even when the pass
failed, from the internal view kept), and each decision on a visibility, right after it (the entry point runs it), so
that a decision is read without signing in at once, not at the next pass. The pass of the views of the partner companies
writes it too, after them ([Masks on an API for its partners](../partner-masks/README.md)).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectPublicCatalogue` (new) | `Pass: PassId` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the entries of the internal view and the date of its pass |
| Reads | Gateway | `IKeptVisibilitiesGateway.Read` | the visibility in force of each API |
| Reads | Port | `IPublicContentSources` (new) | the operations the pass kept of each public API; the names of the teams, of their services and of their repositories, the services seen calling, none when a source of names cannot be read; the partner companies |
| Domain | Value object | `KnownNames`, `InternalNames` | the names nobody who is not signed in may read ([Change notices](../partner-changes/README.md)) |
| State change | Read Model | `IPublicCatalogueStoreGateway.Write` (new) | `PublicCatalogueView` (new): `VerifiedAt`, and per public API its name, version, protocol and operations (`CatalogueOperationDescription`). `<foundry.decisions.directory>/.catalogue/public.json`, or the one row of `public_catalogue` in the database of the state; replaced whole |

Rules:

- **One document per audience.** The public view is written, never the internal one filtered at reading time; what the
  owner team masks from its partners is not written in it either ([Masks on an API for its partners](../partner-masks/README.md)).
- **Only what a team owns.** An API without owner is left out when the view is read, not when it is written ([API ownership](../api-ownership/README.md#an-api-without-owner)): public again as soon as a team owns it.
- **Nothing of a team.** No owner, no traffic, no divergence, no audit, no example, no mock address.
- **Without a text that names the inside.** Anyone reads this view, a partner who signs out among them: each text of the contract
  is judged as it is for a partner ([Open part of an API](../partner-content/README.md)), and one that names a team, a service, a
  repository, a partner company or an API that is not public is left out whole; the operations and the fields stay. The name of
  a public API that is shown, and a name the API bears itself, in a path, an operation or a field of a request, withhold nothing. The
  names are read once for a pass. While they cannot be read, no text goes out, and the next pass that reads them gives
  the texts back. The owner team is not told how many: it reads what anyone does at the Markdown of the API, signed out.
- **Internal and private never.** Only an API whose visibility in force is public is written.

## Read the public APIs without signing in

Context: Catalogue, entry point. Trigger: a request without identity to `GET /llms.txt` or to
`GET /api/portal/apis/{name}/context.md`; signed in, the same addresses read the internal view as before.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadPublicCatalogue` (new), then `WritePublicCatalogueIndex` (new) | the index in the format of llmstxt.org: one entry per public API, « - [name](address): version · protocol » |
| Trigger | Query | `ReadPublicApi` (new), then `WritePublicApiContext` (new) | `Api: ApiName`; the Markdown: name, version, protocol, the date of the pass, what the contract says, the operations and the fields of their requests |
| Reads | Gateway | `IKeptPublicCatalogueGateway.Read` (new) | the public view; empty before the first projection |
| Refusal | Exception | `ApiNotInCatalogue` (404) | an API that is not public, the very answer of an API that does not exist (NFR-A02) |

## Hide a private API from the other teams

A private API exists for its owner team alone (A5.2, NFR-A02). Every use case that reads the catalogue for a person reads it
as that person sees it: the rule is the domain's (`InternalCatalogue.SeenBy`), called in the use case with the caller's teams
(`IUserAuthorization.TeamSpaces`); no view is written per team. The catalogue, the search, `/llms.txt` signed in, the page of
an API and its tabs (changes, calendar, subscriptions, migrations, migration guides, proposed contract, trial on the mock,
contract of the typed client, visibility) all go through it. So does whoever starts from an API of Microcks: the list
`GET /api/microcks/apis` leaves it out, and reading its contract, generating its examples or having its gaps filled is refused with
`ImportedApiNotFound` (404), as for an API Microcks does not hold, never with `ApiOwnedByAnotherTeam` (`IHiddenApis` of Test design and
`IUnlistedApis` of the imported APIs, answered by the published `ITeamSpaceApis`). There, the owner Microcks tells now decides before
the last pass of the catalogue (`HiddenApis.Hide`): a private API imported again, or whose repository changed team, is seen by its team at
once. The passes of the projection read the whole catalogue.

A contract sent under the name of an API private to another team is answered as one whose name no API bears: its proposal is generated, then its
pull request opened, merged automatically and its examples followed in Microcks as for that name, on the repository of the team that sent it
(`ITeamSpaceApis.PrivateToOthers`, new). A person who also belongs to the owner team sees the API, and is refused from another space as for an
internal one. An API deleted from the catalogue is not private for that alone: its contract is still refused, naming its team. A private
API is answered this way too once it is deleted, or when no team owns it; in this last case its proposal goes no further (`ApiWithoutOwner`). The
retry of the merges, which runs with no person, sees no private API either.

The traffic of another team tells nothing of a private API either. Its contract is not among those the traffic is matched with
(`ITeamContractSources`): it is not in the traffic candidates, a proposal asked for it is refused with `TrafficCandidatesNotFound` as for an
unknown API, the calls of a HAR file to its host alone are ignored as those to an unknown host, and its path templates name no path. A contract
of the team's own repository that bears its name stays the team's, as under a name no API bears: neither the
labels nor the service Microcks holds for the private API are told on it. The team space itself counts as one of the
person's teams, so that the passes that run with no person still count the private APIs of the team they run for. The audit and the evolution of
a contract read them whole (`IWholeTeamContractSources`, new): they keep those the team space owns alone.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | every query that reads the catalogue for a person | |
| Reads | Port | `IUserAuthorization.TeamSpaces` | the caller's teams |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the internal view of the last pass |
| Reads | Gateway | `IKeptCatalogueGateway.PrivateApis` (new) | `PrivateApis` (new): the APIs whose last decision made them private, read in the journal of the visibility (`IKeptVisibilitiesGateway.PrivateApis`, new) |
| Answer | Domain | `InternalCatalogue.SeenBy` (new) | the catalogue without the private APIs none of the caller's teams owns, nor their comparisons and replays; a private API whose owner is no longer known is hidden from everyone |
| Refusal | Exception | `ApiNotInCatalogue` (404) | a private API of another team: the very answer of an API that does not exist, which does not repeat the name asked |

## Show the visibility on the page of an API

Context: entry point (webui). Beside the name of the API, its level, « Visibilité : Interne », and the ⓘ icon, a button that
opens who may read the API at each level, the level in force marked: unless public, neither a person nor an agent (LLM)
reads it without signing in. Below, the journal of the decisions and, for the owner team only (`team` of
`ReadApiVisibility`), the new level and « Changer la visibilité » (`PUT /api/portal/apis/{name}/visibility`); a member of the owner
team who does not manage its APIs (`missingRightIn`) sees them disabled, with the right missing. A refusal is
the shell's; a failed reading hides the zone and leaves the page shown.

## Traceability

| Issue | Acceptance criteria | Slices |
| --- | --- | --- |
| #810 | AC-01 (internal by default), AC-02 and AC-06 (the journal), AC-03 (owner team alone) | Choose the visibility of an API, Read the visibility of an API |
| #810 | AC-01, AC-02, AC-04, AC-06 (read without signing in) | Write the « public » view, Read the public APIs without signing in |
| #810 | AC-03 (hidden from the other teams), AC-06 (back to internal) | Hide a private API from the other teams |
| #810 | AC-01 (the help), AC-02, AC-06 (the level and the journal on the page) | Show the visibility on the page of an API |
| #1209 | AC-01, AC-02, AC-03, AC-04 (the traffic another team imports) | Hide a private API from the other teams |
| #876 | AC-01, AC-03, AC-04 (who manages the API), AC-02 (a contributor reads it) | Choose the visibility of an API, Read the visibility of an API, Show the visibility on the page of an API |
