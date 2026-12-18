<!-- markdownlint-disable-file -->
# Light design: read the reviewed migration guide under each breaking change of the « Changements » page (#557)

## Context

- Catalogue: the « Changements » page of an API (`ReadApiChanges`, FR-301, NFR-03) and the migration guides its owner team reviews (FR-304): the reviews are already kept by `IKeptMigrationGuideReviewsGateway` (`.catalogue/migration-guides.jsonl` or the table `migration_guide_reviews`), the identifier of the guide of a change is `MigrationGuideId.Of(comparison, change)`.
- Catalogue, agent context: the Markdown of a page for an agent (FR-201, NFR-05), written by the core with the words of the page through `IOperationContextWording`, composed after the read by the entry point.

## Use cases

- `ReadApiChanges` (Query, changed): each breaking change of a comparison carries its guide: published (the explanation, the calls before and after and the example they are drawn from, as the owner team accepted them, the team and the day of the review, « ancien » beyond the staleness threshold of the instance) or not published (proposed or rejected: nothing else shown); a compatible or risky change carries none. Reads `IKeptMigrationGuideReviewsGateway` (unchanged) beside `IKeptCatalogueGateway` and `IKeptApiOperationsGateway`. Domain: `MigrationGuideReviews.PublishedOf` (the accepted review of a guide), `GuideReviewer.IsStaleUnder` (NFR-03 on the review date). Read model: `ChangeGuideViewModel` (new) on `ApiChangeViewModel`.
- `WriteChangesContext` (Query, new): the « Changements » page as `ReadApiChanges` answered it, written in Markdown in a language with the words of the page (`IOperationContextWording`): the API, the verification date, each comparison, each operation and each change with its classification, and under each breaking change its guide or « guide de migration non publié ». `GET /api/portal/apis/{name}/changes.md` (`text/markdown`).
- The web UI: the guide under each breaking change of the table of the « Changements » page; the review section of the guides stays for the owner team only.

## Scenario groups

1. AC-01, AC-02, AC-03: `ReadApiChanges` (walking skeleton through `GET /api/portal/apis/{name}/changes`).
2. AC-04: `ReadApiChanges` with a fixed clock and a threshold of 30 days.
3. AC-05: `ReadApiChanges` then `WriteChangesContext`, and the test of coherence page / Markdown.

## Assumptions

- Q1 (reversible): the threshold of a guide is the staleness threshold of the instance, `foundry.catalogue.stale-after` (7 days by default); no threshold of its own. The guide is dated by its review.
- Q2: the Markdown of the « Changements » page exists, with the same changes, classification and guides (decided in the issue).
- Q3 (reversible): the page shows the calls as the owner team accepted them; it writes no call.
- A rejected guide is « guide de migration non publié », as a guide still in review: nothing of it is shown.
- The section « Guides de migration » that showed the published guides apart, under the page, is no longer shown to a person of no owner team: the guides are under their change; the owner team keeps its review section.
- The Markdown writes every text of a contract or of a team (names, change sentences, explanations, calls) in fenced blocks, the calls in a `csharp` block; hours in UTC, said so.
