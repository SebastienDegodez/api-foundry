# Release calendar

The « Calendrier » panel of the « Changements » page of an API tells the teams that consume it how long they have to
migrate: since when the new version is available on the mock Microcks serves, a fact each pass of the projection notes in
Microcks, read only, and until when the old version stays served, a date its owner team fixes and moves in the portal.
Each information carries the date of its last verification or of its last change, and the panel is « ancienne » beyond
the staleness threshold of the instance (FR-305, NFR-03). The [teams that migrated](../team-migrations/README.md) are another feature, which builds on
this panel.

Contexts: [Catalogue](../catalogue.md), which reads the comparisons of the proposed versions it keeps ([API
catalogue](../api-catalogue/README.md)) and the versions Microcks holds of each API, already listed by each pass, and keeps
the dates of the calendar through its port `IServiceEndJournalGateway` (new). The owner team is the one the catalogue
entry keeps ([API ownership](../api-ownership/README.md)). PRD: FR-305, FR-301, NFR-03.

```mermaid
timeline
  title Release calendar
  section Command
    ProjectCatalogue : each pass dates the availability on the mock of each version proposed, from the first pass that sees it
    AnnounceServiceEnd : an administrator of the owner team's space fixes or moves the date until which the old version stays served
  section Query
    ReadApiCalendar : the « Calendrier » panel, dated by the last pass, stale beyond the threshold
  section Read Model
    MockAvailabilities : on the internal view of the catalogue, beside the replays
    ServiceEndAnnouncements : the journal of the dates of the calendar of an API
    ApiCalendarViewModel : the new version and its availability, the old version and its end of service
```

## Note the availability of a new version on the mock

Context: Catalogue. Trigger: each pass of the projection (`ProjectCatalogue`, unchanged entry point), under its lock.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectCatalogue` | `Pass: PassId` |
| Reads | Gateway | `IServedApiOwnerships.Served` | every version of every API Microcks holds, as the pass already reads them (read only) |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the availabilities the previous pass kept |
| Reads | Clock | `TimeProvider` | the date of the pass |
| State change | Read Model | `InternalCatalogue` | `MockAvailabilities` (new, beside the replays in `ProposedFollowUps`, new): one `MockAvailability` (new: the version, `ApiIdentity`, and `Since: date`) per version a kept comparison proposes that Microcks holds |
| Writes | Gateway | `ICatalogueStoreGateway.Write` | the one write of the pass: `.catalogue/internal.json`, or the row of `catalogue` in SQLite or PostgreSQL, `availabilities` beside `replays`, absent when none |

Rules:

- **A fact seen, never declared.** A version is available on the mock once Microcks holds it under the name of the API;
  Foundry writes nothing in Microcks and asks it nothing more than the list the pass already reads.
- **Dated by the portal.** The first pass that sees the version dates its availability; the next passes keep that date.
  Microcks' own import date is never used: it moves with each refresh of its importer.
- **Gone, then back.** A version Microcks no longer holds is no longer available; seen again, it is dated by that pass.
- **Kept with its comparison.** An availability is kept as long as a comparison proposing its version is kept.
- **Microcks stopped.** The pass fails and writes nothing: the internal view keeps the last pass that succeeded, with its
  date (NFR-03).

## Announce the end of service of the old version

Context: Catalogue. Trigger: a person who manages the APIs of the owner team fixes or moves the date in the panel
(`POST /api/portal/apis/{name}/calendar/service-end`, body `{ "version": "2.4.1", "servedUntil": "2027-06-30" }`); the
teams of their identity are read, no team space is asked.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AnnounceServiceEnd` (new) | `Id: AnnouncementId` (new, given by the entry point), `Api: ApiName`, `End: ServiceEnd` (new: `Version: ApiVersion`, `Until: day`), `Teams: list of TeamSpaceId` (the caller's) |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the owner of the API and its most recent comparison, whose version in force is the old version |
| Reads | Gateway | `IServiceEndJournalGateway.Read` (new) | `ServiceEndAnnouncements` (new): the dates announced for the API |
| Reads | Clock | `TimeProvider` | the instant of the announcement, and its day (UTC) |
| State change | Journal | `IServiceEndJournalGateway.Record` (new) | `ServiceEndAnnouncement` (new): `ServiceEndChange` (the date and the one it replaces) and `AnnouncementTrace` (the owner team, the instant). `<foundry.decisions.directory>/.catalogue/service-ends.jsonl`, one line per announcement, appended; or one row of `service_end_announcements` in the database of the state (SQLite or PostgreSQL), the same line; never rewritten |
| Refusal | Exception | `MalformedRequest` (400) | `version` blank, `servedUntil` missing or not a day `yyyy-MM-dd` |
| Refusal | Exception | `ServiceEndVersionUnknown` (404) | `[api, version]`: the API has no comparison kept whose version in force is that version |
| Refusal | Exception | `ServiceEndReservedToOwnerTeam` (403) | `[api]`: « réservé à l'équipe propriétaire »; the caller belongs to no team that owns the API, or its owner is unknown; an API without owner is refused with `ApiWithoutOwner` |
| Refusal | Exception | `ApiManagementMissing` (403) | `[team space]`: the caller belongs to the owner team without the right « API: Manage » |
| Refusal | Exception | `ServiceEndPassed` (409) | `[version, day]`: the date in force is already passed (Q2) |
| Refusal | Exception | `ServiceEndInThePast` (422) | `[day, today]`: the date is before the day it is announced (Q2) |

Rules:

- **The owner team alone (AC-03, AC-04).** The first owner team whose space the caller administers announces (the right
  « API: Manage », [roles in a team space](../space-roles/README.md)); a reader or a contributor of the owner team, and any
  other team, read the date and are refused, the date unchanged.
- **The date (Q2, reversible).** The day it is announced or later; no minimal delay; once passed, it is not moved any more.
- **Traced (Q4, reversible).** Each date fixed or moved is an entry of the journal of the calendar, with the owner team,
  the instant, the old and the new date, appended, never rewritten, beside the decisions of the team and never mixed with
  them, as the contract changes journal is; the same date announced again records nothing. An entry already recorded
  under its identifier is not recorded twice.
- **No notice (Q3, reversible).** Fixing or moving the date notifies nobody; the consuming teams read it on the page.

## Read the « Calendrier » panel

Context: Catalogue. Trigger: a signed-in person opens the « Changements » page of an API
(`GET /api/portal/apis/{name}/calendar`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadApiCalendar` (new) | `Api: ApiName`, `Teams: list of TeamSpaceId` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the most recent comparison of the API, the availabilities, the owner, the date of the last pass |
| Reads | Gateway | `IKeptServiceEndsGateway.Read` (new) | the dates announced |
| Reads | Setting | `StalenessThreshold` | `foundry.catalogue.stale-after` (`P7D` by default, Q1) |
| Reads | Clock | `TimeProvider` | the moment of the reading |
| Outcome | Read Model | `ApiCalendarViewModel` (new) | `Team: TeamSpaceId?` (the owner team the caller manages the API for, who may change the date), `MissingRightIn: TeamSpaceId?` (the owner team they belong to without the right), `NewVersion: NewVersionViewModel?` (`Version`, `AvailableSince: date?`), `OldVersion: OldVersionViewModel?` (`Version`, `ServedUntil: day?`, `ChangedBy: TeamSpaceId?`, `ChangedAt: date?`), `VerifiedAt: date?`, `Stale: bool`; no version while the API has no comparison |

Rules:

- **The versions.** The new version is the one the most recent comparison of the API proposes, the old one the version in
  force it compares; with no comparison, the panel shows nothing.
- **Nothing invented (AC-02).** A version Microcks does not hold is « pas encore disponible sur le mock », without a date.
- **Dated (NFR-03).** The availability carries the date of the last pass, « vérifié le 2027-01-12 à 10:50 »; the end of
  service the day and the team of its last change, « modifiée le 2027-03-02 par payments-team »; strictly beyond the
  threshold, the panel is « ancienne », as the catalogue is.
- Reading never reads Microcks.

Observed: `team`, `missingRightIn`, `newVersion` (`version`, `availableSince`), `oldVersion` (`version`, `servedUntil`, `changedBy`,
`changedAt`), `verifiedAt`, `stale`. The page shows, between the comparisons and the migration guides, « Calendrier »:
« v3.0.0 disponible sur le mock depuis le 2027-01-12 » or « v3.0.0 pas encore disponible sur le mock », « vérifié le
2027-01-12 à 10:50 », « v2.4.1 servie jusqu'au 2027-07-31 » « modifiée le 2027-03-02 par payments-team », « ancienne »
beyond the threshold, and for the owner team alone a field of the date and « Enregistrer la date », disabled with the right
missing for a member who does not manage its APIs (`missingRightIn`).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Note the availability of a new version on the mock | #562 AC-01 (available, dated by the portal), AC-02 (not yet available, no date), AC-05 (Microcks stopped, the last pass kept) |
| Announce the end of service of the old version | #562 AC-03 (fixed then moved, dated and attributed), AC-04 (another team refused, « réservé à l'équipe propriétaire »); Q2, Q3, Q4; #876 AC-02 (a contributor refused, « API : Gérer ») |
| Read the « Calendrier » panel | #562 AC-01, AC-02, AC-03, AC-05 (« vérifié le », « ancienne » beyond the threshold); Q1; #876 AC-02 (the right missing) |
