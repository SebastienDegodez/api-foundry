<!-- markdownlint-disable-file -->
# Test plan: notify the consumers of a proposed version before its merge (#560)

## Scenarios

| # | Scenario | Component | Tags |
|---|---|---|---|
| S1 | S1_Karim voit nommés checkout-service et billing-service dans la colonne « Consommateurs vus dans le trafic » de la ligne refunds.create | foundry | @AC-01 @walking-skeleton @happy-path |
| S2 | S2_Karim trouve dans l'espace de checkout-team l'avis daté de la v3.0.0 avant la fusion de la PR qui la propose | foundry | @AC-02 @happy-path |
| S3 | S3_Karim ne voit dans l'avis et la colonne que les services appelants, rien du contexte de payments-team ni du trafic | foundry | @AC-03 @edge-case |
| S4 | S4_Karim ne reçoit aucun avis pour methods.list, qu'aucun service n'appelle dans le trafic de recette | foundry | @AC-04 @edge-case |

## Coverage matrix

| Scenario | Use Case Boundary | Layer | Double Type | Extraction Reason | Priority |
|---|---|---|---|---|---|
| Walking skeleton of S1 | `GET /api/portal/apis/{name}/changes` → `ReadApiChanges` | Entry point | real host, file stores in a temporary directory, Microcks where nothing answers | — | P1 |
| S2–S4 at the entry point (`GET /api/consumer-notices`, the column, the markers of payments-team) | projection at start → `NotifyConsumerTeams`, `ReadConsumerNotices` | Entry point | real host, real team folders and file stores in temporary directories | — | P1 |
| S1 | `ReadApiChanges` | Application | in-memory catalogue and kept traffic | — | P1 |
| S2 | `NotifyConsumerTeams`, `ReadConsumerNotices`, `ReadApiChanges` | Application | in-memory catalogue and kept traffic, real `.foundry/services.yaml` reader, real file store of notices | — | P1 |
| S3 | `NotifyConsumerTeams`, `ReadConsumerNotices`, `ReadApiChanges` | Application | as S2, markers in the files of payments-team | — | P1 |
| S4 | `NotifyConsumerTeams`, `ReadApiChanges` | Application | as S2 | — | P1 |
| Breaking changes only (Q2), no duplicate unless the consumed operations change (Q4), merged comparison gives none | `ConsumerNoticing`, `TeamNotices` | Domain | none | branch_unreachable_via_AC (Q2 and Q4 are decided in the issue comment, not in an AC) | P1 |
| `.foundry/services.yaml` read, a link or a missing file declares nothing | `FileSystemTeamServices` | Infrastructure | temporary team folders | branch_unreachable_via_AC | P2 |
| The notice line, file and database | `FileConsumerNotices`, `DatabaseConsumerNotices` (SQLite) | Infrastructure | temporary directory, SQLite schema of the chart | — | P2 |
| The column and the notice zone | `ApiChangesView`, `ConsumerNotices` (Overview) | View (Vitest) | `fakeFoundryApi` | — | P1 |

S4 passes on the stubs: no consumer and no notice are the empty values; it stays a scenario of its own, its Domain row pins the rule.
