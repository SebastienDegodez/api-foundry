<!-- markdownlint-disable-file -->
# Light design: declare a subscription to an API to be warned of its changes without observed traffic (#561)

## Context

- Team context: the `.foundry/` folder of each team space, beside `services.yaml`, now holds the subscriptions the team declares (new, Q4).
- Catalogue: the « Changements » page of an API and the notices to the consumers of a proposed version (`NotifyConsumerTeams`, EP-003-S06).

## Use cases

- `DeclareSubscription` (Command, new, Team context): the caller's team space, an API and an optional operation; the `TeamSubscriptions` (new, domain of Team context) gains a `TeamSubscription` (`SubscriptionSubject`, dated by the clock of the instance); written through `ITeamSubscriptionFilesGateway` (new) to `.foundry/subscriptions.yaml`. Declaring the same subject again keeps the first date.
- `WithdrawSubscription` (Command, new, Team context): the same subject leaves the file (Q1).
- `ITeamSpaceSubscriptions.DeclaredAsync` (published query, new, Team context): every subscription of every team space, `DeclaredSubscription` records (team space, API, operation, date).
- `NotifyConsumerTeams` (Command, changed, Catalogue): `IConsumerTeamsGateway.SubscribedAsync` (new) gives `ApiSubscriptions` (new); `ConsumerNoticing` adds the subscribed team spaces to those of the services seen; `NoticedOperation` carries whether the team is told by subscription only (Q3: the traffic first).
- `ReadConsumerNotices` (Query, changed): each noticed operation names the subscribed team when the team is told by subscription only.
- `ReadApiSubscriptions` (Query, new, Catalogue): beside each changed operation of the API, the teams subscribed whose services are not seen (`Declared`, dated) and the services seen whose team subscribed (`Subscribed`, Q3), and the subscriptions of the caller's team (`Mine`). A query of its own: `ReadApiChanges` already takes five dependencies.
- Entry points: `GET`, `POST` and `DELETE /api/portal/apis/{name}/subscriptions`; the « Changements » page gains the action « Déclarer un abonnement », the mention « déclarée le … » in its column of consumers, and « Retirer l'abonnement ».

## Scenario groups

1. AC-01, AC-04 (column): `DeclareSubscription` then `ReadApiSubscriptions`, beside `ReadApiChanges`.
2. AC-02, AC-04 (notice): `NotifyConsumerTeams` then `ReadConsumerNotices`.
3. AC-03: a subscription to one operation notifies nothing of the others.

## Assumptions

- Q1 (validated): a team withdraws its subscription at any time; no expiry; each subscription shows « déclarée le … ».
- Q2 (validated): any member of the team space declares, for their own team space only.
- Q3 (validated): a team appears once; the traffic prevails, its service shown « vu dans le trafic · abonnée ».
- Q4 (validated): declared from « Déclarer un abonnement » on the « Changements » page, written as a dated entry of `.foundry/subscriptions.yaml` of the team space (direct write, temporary file then replace, as the first launch writes `config.yaml`); no table, no schema version.
- An operation is named as the page names it: its identifier (`refunds.create`), else its verb and path; a subscription to the whole API covers every operation.
- The notice of a subscribed team is dated, keyed and deduplicated like any other (Q2 and Q4 of #560 unchanged: breaking changes only).
