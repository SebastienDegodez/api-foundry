<!-- markdownlint-disable-file -->
# Test plan: read the reviewed migration guide under each breaking change of the « Changements » page (#557)

## Scenarios

| # | Scenario | Component | Tags |
|---|---|---|---|
| S1 | S1_Karim lit sous « status perd la valeur PENDING » le guide publié, son avant / après et sa relecture datée | foundry | @AC-01 @walking-skeleton @happy-path |
| S2 | S2_Karim voit « guide de migration non publié » sous « customerId devient obligatoire », sans avant / après ni relecture | foundry | @AC-02 @error-case |
| S3 | S3_Karim ne voit ni guide ni signalement sous la « nouvelle opération » compatible de suivi de livraison | foundry | @AC-03 @edge-case |
| S4 | S4_Karim voit le guide de « status perd la valeur PENDING » relu le 2026-10-01 signalé ancien au-delà d'un seuil de 30 jours | foundry | @AC-04 @edge-case |
| S5 | S5_L'agent de Karim lit dans le Markdown de la page « Changements » les mêmes changements, classements et guides que la page | foundry | @AC-05 @happy-path |

## Coverage matrix

| Scenario | Use Case Boundary | Layer | Double Type | Extraction Reason | Priority |
|---|---|---|---|---|---|
| Walking skeleton of S1 | `GET /api/portal/apis/{name}/changes` → `ReadApiChanges` | Entry point | real host, file catalogue and file journal of the reviews in a temporary directory, Microcks at an address where nothing answers | — | P1 |
| S1–S4 | `ReadApiChanges` | Application | in-memory catalogue (`KeptCatalogue`), in-memory journal of the reviews (`KeptReviews`), fixed clock, threshold of the step | — | P1 |
| S5 | `ReadApiChanges`, then `WriteChangesContext` | Application | as S1, the French message file (`MessagesOperationContextWording`) | — | P1 |
| S5 at the entry point | `GET /api/portal/apis/{name}/changes.md` | Entry point | as the walking skeleton | — | P1 |
| AC-05 test of coherence, .NET half | `ApiChangesView`, `WriteChangesContext` against `tests/Resources/reference/changes-context/` | Entry point (JSON) / Application | none | — | P1 |
| AC-05 test of coherence, web UI half | the « Changements » page rendered from the JSON of reference, compared with the Markdown of reference | View (Vitest) | `fakeFoundryApi` | — | P1 |
| Published review of a guide, staleness of a review at the threshold exactly | `MigrationGuideReviews.PublishedOf`, `GuideReviewer.IsStaleUnder` | Domain | none | branch_unreachable_via_AC | P2 |
| The guide under the change, « non publié », « ancien » | `changes` use cases, `useApiChangesViewModel`, `ApiChangesView` | View (Vitest) | `fakeFoundryApi` | — | P1 |
| The guide on the standalone page | `e2e/changes-guides.spec.ts` | Playwright | Microcks mocking `e2e/foundry-api.yaml` | — | P2 |
