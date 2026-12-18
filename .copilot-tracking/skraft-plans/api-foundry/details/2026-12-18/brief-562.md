<!-- markdownlint-disable-file -->
# Light design: announce the calendar of a new version (#562)

## Context

- Catalogue: the « Changements » page of an API (EP-003-S02) and the pass of the projection (`ProjectCatalogue`), which already lists every version Microcks holds of each API with its owner (`IServedApiOwnerships`); the comparisons it keeps name the new version (proposed) and the old one (in force when compared).
- Team context: none. The owner team of an API is the one the catalogue entry keeps (API ownership rule), as for the migration guides (EP-003-S08).

## Use cases

- `ProjectCatalogue` (Command, changed): each pass notes, for each version a kept comparison proposes, whether Microcks holds it; the first pass that sees it dates its availability on the mock, the next ones keep that date. Domain: `MockAvailabilities` (new, first-class collection of `MockAvailability`, beside the replays on the pass: `ProposedFollowUps`, new). No read of Microcks beyond the list of the pass, no write beyond the one write of the pass.
- `AnnounceServiceEnd` (Command, new): the owner team fixes or moves the date until which the old version stays served. Reads `IKeptCatalogueGateway` (the owner, the old version of the most recent comparison) and `IServiceEndJournalGateway` (new, append-only: file and one database adapter over `IStateDatabase`, SQLite and PostgreSQL). Domain: `ServiceEnd`, `ServiceEndChange`, `AnnouncementTrace`, `ServiceEndAnnouncement`, `ServiceEndAnnouncements` (the rule Q2: `ServiceEndVerdict`), `AnnouncementId` (new). Refusals: `ServiceEndReservedToOwnerTeam` (403, « réservé à l'équipe propriétaire »), `ServiceEndVersionUnknown` (404), `ServiceEndInThePast` (422), `ServiceEndPassed` (409).
- `ReadApiCalendar` (Query, new): the « Calendrier » panel of the « Changements » page: the new version and since when it is available on the mock, or « pas encore disponible », the old version and the date until which it is served, with the team and the day it was changed, the date of the last verification (the pass) and « ancienne » beyond `foundry.catalogue.stale-after`; whether the caller's team may change the date. `GET /api/portal/apis/{name}/calendar`, `POST /api/portal/apis/{name}/calendar/service-end`.

## Scenario groups

1. AC-03: `AnnounceServiceEnd` then `ReadApiCalendar` (walking skeleton).
2. AC-04: `AnnounceServiceEnd` refused for another team.
3. AC-01, AC-02: `ProjectCatalogue` then `ReadApiCalendar`.
4. AC-05: `ReadApiCalendar` beyond the threshold, Microcks stopped.

## Assumptions

- Q1 (reversible): the threshold is the common `foundry.catalogue.stale-after` (7 days by default); nothing new to set.
- Q2 (reversible): the date is the day the owner team fixes it or later (UTC); no minimal delay; a date already passed is not changed any more. Isolated in `ServiceEndAnnouncements.Judge`.
- Q3 (reversible): fixing or moving the date notifies nobody; the consuming teams read it on the page.
- Q4 (reversible): each date fixed or moved is a dated entry of a journal of its own, the announcements of the calendar (who: the owner team, when, old and new date), appended, never rewritten, beside the decisions and never mixed with them, as the contract changes journal already is; the same date set again records nothing.
- The availability on the mock is dated by the first pass that sees the version in Microcks (« constaté par le portail »), never by Microcks' import date, which moves with each refresh of its importer.
- The panel follows the most recent comparison of the API: its proposed version is the new one, its version in force the old one; with no comparison the panel shows nothing.
- New table `service_end_announcements`, schema version 7 (main is at 5; the open #778 takes 6).
