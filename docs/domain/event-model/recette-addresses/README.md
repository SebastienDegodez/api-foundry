# Recette address of an API

Where `foundry call --target recette` sends its calls: the address of the test environment of an API, declared by the team that
owns it on the page of the API. The person who calls never types an address. Each declaration, change and withdrawal is a
decision of a journal: who, for which team, when, the address replaced and the new one. Foundry keeps the address and never
calls it: the command line does, from the machine of the person ([Call of an operation](../operation-call/README.md)).

Contexts: [Catalogue](../catalogue.md), which keeps the decisions through its port `IRecetteJournalGateway` (new); the owner
team is the one the catalogue entry keeps ([API ownership](../api-ownership/README.md)). PRD: FR-502, NFR-04, NFR-07.

```mermaid
timeline
  title Recette address of an API
  section Command
    DecideApiRecette : an administrator of the owner team's space declares, changes or withdraws the address
  section Query
    ReadApiRecette : the address in force, the owner team of the caller and the journal of the decisions
    ListTeamPartnerDecisions : in the decision journal of the team space, the declarations and withdrawals of its APIs, without the address
  section Read Model
    RecetteDecisions : the journal of the recette of an API, none before the first decision
    ApiRecetteViewModel : the address in force and its decisions, the most recent first
```

## Declare the recette address of an API

Context: Catalogue. Trigger: a person who manages the APIs of the owner team, on the page of the API
(`PUT /api/portal/apis/{name}/recette`, body `{ "address": "https://recette.acme-payments.example/v2" }`;
`DELETE` on the same path withdraws it).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DecideApiRecette` (new) | `Id: RecetteDecisionId` (new, given by the entry point), `Api: ApiName`, `Address: RecetteAddress?` (new; none withdraws it), `Person: text` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the owner team of the API among the team spaces the caller administers (`IUserAuthorization.ManageableTeamSpaces`) |
| Reads | Gateway | `IRecetteJournalGateway.Read` (new) | `RecetteDecisions` (new): the decisions of the API |
| Reads | Clock | `TimeProvider` | the instant of the decision |
| State change | Journal | `IRecetteJournalGateway.Record` (new) | `RecetteDecision` (new): `RecetteChange` (the address replaced and the new one) and `RecetteTrace` (`RecetteDecider`, the person and the owner team, and the instant). `<foundry.decisions.directory>/.catalogue/recettes.jsonl`, one line per decision, appended; or one row of `api_recette_decisions` in the database of the state (SQLite or PostgreSQL); never rewritten |
| Refusal | Exception | `RecetteAddressRefused` (422) | not an address a secret may be sent to; the address is not repeated |
| Refusal | Exception | `RecetteReservedToOwnerTeam` (403) | `[api]`: the caller belongs to no team that owns the API; the same answer when the API has no owner |
| Refusal | Exception | `ApiNotInCatalogue` (404) | `[api]`: the catalogue does not hold the API, or it is private to a team the caller does not belong to: `CheckApiSeen` answers before the rest, the same for both |
| Refusal | Exception | `ApiManagementMissing` (403) | `[team space]`: the caller belongs to the owner team without the right « API: Manage » |

Rules:

- **An address a secret may be sent to.** Absolute, `https`, without credentials, query nor fragment, in visible ASCII
  characters, 2000 at most; a final `/` is dropped.
- **Foundry never calls it.** Declaring a private address gives no reach into the network of the instance: nothing on the
  server resolves nor asks it. A feature that would call it from the server decides its own check of where it leads.
- **The owner team alone, by who manages its APIs.** The secrets of the persons who call go to that address, so choosing it is
  managing the API: the first owner team whose space the caller administers decides (the right « API: Manage »,
  [what a role allows](../space-roles/README.md#what-a-role-allows)). A reader or a contributor of the owner team, any other
  team, and an administrator of the instance alone, read the address and are refused, the address unchanged.
- **Nothing recorded for nothing.** The address in force again, or a withdrawal without an address, records nothing.
- **Two decisions at once**: the last one recorded is in force, and the address it says it replaced may not be the one just
  recorded, as for the visibility and the openings.

## Read the recette address of an API

Context: Catalogue. Trigger: the page of the API, or `foundry call --target recette` (`GET /api/portal/apis/{name}/recette`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadApiRecette` (new) | `Api: ApiName` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | whether the caller sees the API, and its owner team among the team spaces they administer |
| Reads | Gateway | `IKeptRecettesGateway.Read` (new) | the decisions of the API |
| Answer | Read Model | `ApiRecetteViewModel` (new) | `Address` (none before a declaration), `Team` (the owner team the caller manages the API for, none for anyone else), `MissingRightIn` (the owner team they belong to without the right, none otherwise), `Lapsed` (the former owner team whose address is no longer in force, none otherwise), `Decisions` (person, team, instant, from, to; the most recent first) |
| Refusal | Exception | `ApiNotInCatalogue` (404) | no API of that name, or a private one of another team |

Rules:

- **An address is worth only what the team that declared it is.** It is in force while that team is one of the owners of the
  API. Once the API has changed owner, or has none that is known, it is no longer served: the page says whose address lapsed,
  and the command line answers that none is declared, until the new team declares one, even the same. The journal keeps it.
- **Internal only.** Every signed-in person of the company who sees the API reads its address. The « public » view, the views
  of the partner companies, the Markdown for agents, `/llms.txt`, the catalogue and the search do not hold it.
- **The journal of the team** names the API, the person and the instant, never the address.

## Show the recette on the page of an API

Context: entry point (webui). Under « Opérations », a card after the mock: the address, the command that calls it, the
environment variable each person puts their secret in, and the journal; « aucune recette déclarée » before a declaration, or whose address no longer serves once the API changed owner. For
the owner team only, the field that declares or changes the address and « Retirer l'adresse », shown disabled with the right
missing to a member who does not manage its APIs (`missingRightIn`). A refusal is the shell's, and what was typed stays; a failed reading hides the card and leaves the page shown.

## Traceability

| Issue | Acceptance criteria | Slices |
| --- | --- | --- |
| #588 | AC-01 (the recette the team declared) | Declare the recette address of an API, Read the recette address of an API, Show the recette on the page of an API |
