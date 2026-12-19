<!-- markdownlint-disable-file -->
# Implementation plan: read the reviewed migration guide under each breaking change of the « Changements » page (#557)

| Group | Scenarios | Rule | Enters through | Production code it needs | Test-plan rows |
|---|---|---|---|---|---|
| 1 | S1, S2, S3 | a breaking change shows its published guide as accepted, or « non publié »; a compatible change nothing | `ReadApiChanges` | Domain `MigrationGuideReviews.PublishedOf`; Application `ChangeGuideViewModel`, `VersionComparisonViewModel.Of` with the guides; Api `ApiChangeView.Guide` | Walking skeleton of S1, S1–S3, domain row |
| 2 | S4 | the guide dated by its review, « ancien » beyond the threshold of the instance | `ReadApiChanges` | Domain `GuideReviewer.IsStaleUnder` | S4, domain row |
| 3 | S5 | the Markdown of the page, same changes, classification and guides | `WriteChangesContext` | Application `WriteChangesContextUseCase`, `ChangesContextWords`; Api `GET …/changes.md`; labels `changes.context.*` | S5, S5 at the entry point, coherence rows |

Then the web UI: the guide under each breaking change in `changes` (kernel type, use case, ViewModel, View), the link to the Markdown, the review section for the owner team only, labels `ui.changes.guide.*`, `ui.changes.context`, the contract `foundry-api.yaml` and its examples, `served-operations.txt`, `MessagesApiTest`, the e2e mock and the Playwright journey.
