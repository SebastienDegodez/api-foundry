<!-- markdownlint-disable-file -->
# Test plan: announce the calendar of a new version (#562)

## Scenarios

| # | Scenario | Component | Tags |
|---|---|---|---|
| S1 | S1_Inès de payments-team repousse la date de fin de service de la v2.4.1 et le panneau montre la nouvelle date, datée et attribuée | foundry | @AC-03 @walking-skeleton @happy-path |
| S2 | S2_Karim de checkout-team lit la date de fin de service sans pouvoir la changer | foundry | @AC-04 @error-case |
| S3 | S3_Karim voit la v3.0.0 disponible sur le mock depuis le jour où le portail l'a constatée dans Microcks | foundry | @AC-01 @happy-path |
| S4 | S4_Karim voit la v3.0.0 proposée mais absente de Microcks annoncée comme pas encore disponible, sans date inventée | foundry | @AC-02 @edge-case |
| S5 | S5_Karim voit le calendrier signalé ancien quand Microcks est arrêté depuis plus que le seuil d'ancienneté | foundry | @AC-05 @edge-case |

## Coverage matrix

| Scenario | Use Case Boundary | Layer | Double Type | Extraction Reason | Priority |
|---|---|---|---|---|---|
| Walking skeleton of S1 | `POST /api/portal/apis/{name}/calendar/service-end`, `GET …/calendar` → `AnnounceServiceEnd`, `ReadApiCalendar` | Entry point | real host, Microcks of the run (Testcontainers) holding acme-payments v2.4.1, GitHub simulation in Microcks (PR n°42 proposing v3.0.0), file stores in a temporary directory, fixed clock | — | P1 |
| S1 | `AnnounceServiceEnd`, `ReadApiCalendar` | Application | in-memory Microcks, bindings, forge and catalogue (`ProposedVersionSources`), real file journal of the announcements, fixed clock | — | P1 |
| S2 | `AnnounceServiceEnd`, `ReadApiCalendar` | Application | as S1; the refusal written by the French message bundle | — | P1 |
| S3 | `ProjectCatalogue`, `ReadApiCalendar` | Application | as S1 | — | P1 |
| S4 | `ProjectCatalogue`, `ReadApiCalendar` | Application | as S1 | — | P1 |
| S5 | `ProjectCatalogue`, `ReadApiCalendar` | Application | as S1, Microcks stopped (the pass fails and writes nothing), threshold 7 days | — | P1 |
| Q2: a date before the day it is fixed, a date already passed, the same date again | `ServiceEndAnnouncements` | Domain | none | branch_unreachable_via_AC (Q2 is decided in the issue comment, not in an AC) | P1 |
| Availability kept from the first pass that saw it, dropped once Microcks no longer holds the version | `MockAvailabilities` | Domain | none | branch_unreachable_via_AC | P2 |
| Q4: the journal line (who, when, old and new date), file and database, an unreadable line skipped | `FileServiceEndJournal`, `DatabaseServiceEndJournal` (SQLite schema of the chart) | Infrastructure | temporary directory, SQLite | — | P2 |
| The availabilities kept by the catalogue document | `StoredCatalogue` | Infrastructure | temporary directory | — | P2 |
| The « Calendrier » panel: availability, end date, verification, « ancienne », the date field for the owner team only | `calendar` use cases, `useApiCalendarViewModel`, `ApiCalendarView` | View (Vitest) | `fakeFoundryApi` | — | P1 |
| The panel in the standalone page, « ancienne » shown | `e2e/calendar.spec.ts` | Playwright | Microcks mocking `e2e/foundry-api.yaml` | — | P2 |
