<!-- markdownlint-disable-file -->
# Implementation plan: announce the calendar of a new version (#562)

| Group | Scenarios | Rule | Enters through | Production code it needs | Test-plan rows |
|---|---|---|---|---|---|
| 1 | S1, S2 | the owner team alone fixes and moves the date until which the old version is served, dated and attributed | `AnnounceServiceEnd`, `ReadApiCalendar` | Domain `ServiceEnd`, `ServiceEndChange`, `AnnouncementTrace`, `ServiceEndAnnouncement`, `ServiceEndAnnouncements`; Application ports `IServiceEndJournalGateway`, `IKeptServiceEndsGateway`, the four refusals; Infrastructure `ServiceEndLines`, `FileServiceEndJournal`, `DatabaseServiceEndJournal`, schema `service_end_announcements` (version 7); Api `CalendarEndpoints`, `Refusals` | Walking skeleton of S1, S1, S2, Q2 domain rows, Q4 journal rows |
| 2 | S3, S4 | each pass dates the availability of the new version on the mock from the first pass that sees it in Microcks | `ProjectCatalogue`, `ReadApiCalendar` | Domain `MockAvailability`, `MockAvailabilities`, `ProposedFollowUps`; Infrastructure `StoredCatalogue` availabilities | S3, S4, availability domain row, stored catalogue row |
| 3 | S5 | the panel keeps the last pass and is « ancienne » beyond the threshold | `ReadApiCalendar` | none beyond groups 1–2 | S5 |

Then the web UI: the feature `calendar` (gateway, use cases, ViewModel, View, Screen) under the « Changements » page, its labels `ui.calendar.*`, the contract `foundry-api.yaml` and its examples, `served-operations.txt`, `MessagesApiTest`, and the Playwright journey.
