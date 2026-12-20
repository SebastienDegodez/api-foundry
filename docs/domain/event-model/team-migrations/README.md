# Teams migrated to the new version

The « Calendrier » panel of the « Changements » page of an API counts the consuming teams that moved to the new version
over the total (« 2 / 5 équipes migrées ») and, for the owner team, names those that stay on the old version with their
calls by version. It builds on the [release calendar](../release-calendar/README.md) (the new version and the old one
are those of the most recent comparison of the API), on the [traffic counts](../traffic-counts/README.md) (the calls
each named service made of each version, in the window of the instance) and on the [notices to the
consumers](../consumer-notices/README.md) (the services each team declares, the subscriptions it declares). Counts are
dated facts, never a verdict; no value of the traffic ever leaves the counts (FR-305, FR-303, NFR-02, NFR-03).

Contexts: [Catalogue](../catalogue.md), which keeps the calls of each version by calling service beside the
availabilities of the calendar, reads the calls through its port `IOperationTrafficGateway` (Test design's published
`IDesignOperationTraffic.CountSince`), and reads the services and the subscriptions of each team through its port
`IConsumerTeamsGateway` (Team context's published `ITeamSpaceServices` and `ITeamSpaceSubscriptions`). PRD: FR-305,
FR-303, NFR-02, NFR-03.

```mermaid
timeline
  title Teams migrated to the new version
  section Command
    ProjectVersionCalls : each pass counts the calls of the old and the new version of each API by calling service
  section Query
    ReadTeamMigrations : the teams migrated over the total, the teams remaining for the owner team
  section Read Model
    VersionCalls : on the internal view of the catalogue, beside the availabilities, dated by its pass
    TeamMigrationsViewModel : the count, the remaining teams and the teams subscribed without traffic
```

## Count the calls of each version by calling service

Context: Catalogue. Trigger: each pass of the projection, after `ProjectApiOperations`, under its lock.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectVersionCalls` (new) | `PassId` |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the most recent comparison of each API, the date of the pass |
| Reads | Gateway | `IOperationTrafficGateway.CountedUntil` | the calls of each operation of each API version by named caller, in the window of the staleness threshold that ends at the pass |
| State change | Read Model | `InternalCatalogue` | `VersionCalls` (new: `CountedAt: date`, list of `VersionCall` (new: `Api: ApiIdentity`, `Service: ServiceName`, `Calls`)), beside `MockAvailabilities` in `CalendarFacts` (new) |
| Writes | Gateway | `ICatalogueStoreGateway.Write` | the internal view: `.catalogue/internal.json`, or the row of `catalogue` in SQLite or PostgreSQL, `calls` and `callsCountedAt` beside `availabilities`, absent when none; no new table |

Rules:

- **The window (Q2).** The calls of the window of the staleness threshold of the instance (7 days by default), so that a
  weekly batch is not taken for a migration.
- **The version called (Q4).** The version prefix of the path of the operation (the major of the old or of the new
  version) names the version of the comparison whose major it is; failing that, the version of the contract the call was
  counted under.
- **Only the two versions.** The calls of the old and the new version of the most recent comparison of each API; a call
  that names no caller is not counted for any team.
- **Dated and kept.** The calls carry the date of the pass that counted them; a pass of the catalogue keeps them until the
  next count. A pass while the catalogue keeps no comparison counts and writes nothing.

## Read the teams migrated

Context: Catalogue. Trigger: a signed-in person opens the « Calendrier » panel
(`GET /api/portal/apis/{name}/calendar/migrations`); the teams of their identity are read through `IUserAuthorization`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadTeamMigrations` (new) | `Api: ApiName` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the most recent comparison of the API, its owner, `VersionCalls` |
| Reads | Gateway | `IConsumerTeamsGateway.Declared`, `.Subscribed` | the services each team space declares in `.foundry/services.yaml`, the subscriptions |
| Reads | Port | `IUserAuthorization.TeamSpaces` | the teams of the caller |
| Outcome | Read Model | `TeamMigrationsViewModel` (new) | `OldVersion?`, `NewVersion?`, `VerifiedAt: date?`, `Migrated`, `Total`, `Silent` (the teams subscribed without traffic), `Remaining: list of (Team, Services: list of (Service, OldCalls, NewCalls))?` and `SilentTeams: list of team?`, both for the owner team only |

Rules:

- **Migrated (Q1).** A team is migrated when none of its services called the old version over the window; a team that
  calls both versions is not. `Total` counts the teams seen calling either version.
- **The team of a service (Q5).** The team space that declares it in `.foundry/services.yaml`; a service no team
  declares counts as a team apart, under its own name; a service two teams declare counts for each.
- **Subscribed, no traffic seen (Q1).** A team subscribed to the API, none of whose services is seen, is shown apart,
  « abonnée, pas de trafic vu », never counted as migrated nor in `Total`.
- **Owner team only (Q3).** The names of the remaining teams and of the teams subscribed without traffic go to the owner
  team of the API alone; any other caller reads the counts only, `Remaining` and `SilentTeams` absent.
- **Ordered.** The remaining teams by their calls of the old version, the most first, then by name.
- Names and numbers only: a team, a service, a version and calls, never a value, a field nor a body (NFR-02).

Observed: `oldVersion`, `newVersion`, `verifiedAt`, `migrated`, `total`, `silent`, `remaining` (`team`, `services`:
`service`, `oldCalls`, `newCalls`), `silentTeams`. The panel shows « 2 / 5 équipes migrées · vérifié le 2026-12-09 à
10:20 », then for the owner team « Équipes restantes » with « billing-team — billing-service : 870 appels sur » the old
version and « fraud-team — fraud-service : 12 appels sur » the old version « · 30 appels sur » the new version, and apart
« qa-team · abonnée, pas de trafic vu ».

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Count the calls of each version by calling service | #563 AC-01, AC-03, AC-04 (the pass that follows), AC-05; Q2, Q4 |
| Read the teams migrated | #563 AC-01, AC-02 (the remaining teams, counts only), AC-03, AC-04, AC-05; Q1, Q3, Q5 |
