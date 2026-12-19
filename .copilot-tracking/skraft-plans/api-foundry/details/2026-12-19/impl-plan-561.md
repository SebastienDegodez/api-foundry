<!-- markdownlint-disable-file -->
# Implementation plan: declare a subscription to an API to be warned of its changes without observed traffic (#561)

| Group | Scenarios | Rule | Enters through | Production code it needs | Test-plan rows |
|---|---|---|---|---|---|
| 1 | S1, S4 (column) | a team declares its subscription, dated; the column names it beside the services seen, once, the traffic first | `DeclareSubscription`, `ReadApiSubscriptions` | Domain Team context `TeamSubscriptions`, `TeamSubscription`, `SubscriptionSubject`; Domain Catalogue `ApiSubscriptions`, `ApiSubscription`, `SubscriptionTarget`; Application ports `ITeamSubscriptionFilesGateway`, `IConsumerTeamsGateway.SubscribedAsync`, published `ITeamSpaceSubscriptions`; Infrastructure `FileSystemTeamSubscriptions`, `TeamContextConsumerTeams`; Api `GET`/`POST`/`DELETE /api/portal/apis/{name}/subscriptions` | Walking skeleton of S1, S1, Domain rows |
| 2 | S2, S3, S4 (notice) | a team subscribed to the API or to a touched operation receives the same notice, before the merge, never for an operation it does not cover | `NotifyConsumerTeams`, `ReadConsumerNotices` | Domain `ConsumerNoticing`, `NoticedOperation(s)`; Infrastructure `ConsumerNoticeLines` (flag `subscribed`); Api `ConsumerNoticesView` | S2, S3, S4 |

Then the web UI: the action « Déclarer un abonnement » and « Retirer l'abonnement », the mention « déclarée le … » and « vu dans le trafic » in the column of the « Changements » page, and « à laquelle … est abonnée » in the notice of the Overview, with their labels, the contract `foundry-api.yaml` and its examples, `served-operations.txt`.
