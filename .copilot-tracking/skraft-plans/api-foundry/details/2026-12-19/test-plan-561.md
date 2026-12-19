<!-- markdownlint-disable-file -->
# Test plan: declare a subscription to an API to be warned of its changes without observed traffic (#561)

## Scenarios

| # | Scenario | Component | Tags |
|---|---|---|---|
| S1 | S1_Karim voit checkout-team déclarée le 2026-12-10 à côté de loyalty-service vu dans le trafic sur la ligne refunds.create | foundry | @AC-01 @walking-skeleton @happy-path |
| S2 | S2_checkout-team, abonnée à refunds.create, reçoit avant la fusion le même avis que l'équipe fidélité | foundry | @AC-02 @happy-path |
| S3 | S3_checkout-team, abonnée au seul refunds.create, ne reçoit aucun avis d'une 2.5.0 qui ne change que payments.capture | foundry | @AC-03 @edge-case |
| S4 | S4_facturation, abonnée à toute l'API depuis le 2026-12-11, reçoit l'avis de la v3.0.0 et figure sur la ligne de refunds.create | foundry | @AC-04 @happy-path |

## Coverage matrix

| Scenario | Use Case Boundary | Layer | Double Type | Extraction Reason | Priority |
|---|---|---|---|---|---|
| Walking skeleton of S1 | `POST` then `GET /api/portal/apis/{name}/subscriptions` → `DeclareSubscription`, `ReadApiSubscriptions` | Entry point | real host, real team folders and file stores in temporary directories, Microcks where nothing answers | — | P1 |
| S2 at the entry point (`GET /api/consumer-notices` of a subscribed team) | projection at start → `NotifyConsumerTeams`, `ReadConsumerNotices` | Entry point | as the walking skeleton | — | P1 |
| S1 | `DeclareSubscription`, `ReadApiSubscriptions`, `ReadApiChanges` | Application | in-memory catalogue and kept traffic, real `.foundry/` readers and writer, fake clock | — | P1 |
| S2 | `DeclareSubscription`, `NotifyConsumerTeams`, `ReadConsumerNotices`, `ReadApiChanges` | Application | as S1, real file store of notices | — | P1 |
| S3 | `DeclareSubscription`, `NotifyConsumerTeams`, `ReadConsumerNotices` | Application | as S2 | — | P1 |
| S4 | `DeclareSubscription`, `NotifyConsumerTeams`, `ReadConsumerNotices`, `ReadApiSubscriptions` | Application | as S2 | — | P1 |
| A team both seen and subscribed appears once, by its service (Q3); a subscription covers its operation by identifier or verb and path | `ApiSubscriptions`, `ConsumerNoticing` | Domain | none | branch_unreachable_via_AC (Q3 is decided in the issue comment, not in an AC) | P1 |
| Declaring again keeps the first date; withdrawing removes one subject only (Q1) | `TeamSubscriptions`, `DeclareSubscription`, `WithdrawSubscription` | Domain, Application | fake clock, temporary team folder | branch_unreachable_via_AC (Q1 is decided in the issue comment) | P1 |
| `.foundry/subscriptions.yaml` read and written, a link or an unreadable file never written | `FileSystemTeamSubscriptions` | Infrastructure | temporary team folders | branch_unreachable_via_AC | P2 |
| The column, the action and the notice | `ApiChangesView`, `ConsumerNotices` (Overview) | View (Vitest), Playwright `changes.spec.ts` | `fakeFoundryApi`, Microcks | — | P1 |
