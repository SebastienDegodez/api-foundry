# Notices to the consumers of a proposed version

Before a new version of an API is merged, the teams whose services call an operation it touches learn it: the
« Changements » page of the API names, beside each operation a proposed version changes, the services seen calling it in
the recette traffic (« Consommateurs vus dans le trafic »), or « aucun consommateur vu dans le trafic »; and each team
whose declared service calls an operation the proposed version breaks finds, in its team space, a dated notice « acme-payments
v2.4.1 → v3.0.0 proposée : refunds.create, appelée par checkout-service, est touchée · 2026-12-09 11:05 », with a link to
the « Changements » page of the API. Neither the column nor the notice carries a number of calls, a value of the traffic,
nor anything of the private context of the owner team (FR-303, NFR-02).

Contexts: [Catalogue](../catalogue.md), which reads the comparisons of the proposed versions it keeps ([API
catalogue](../api-catalogue/README.md)) and the services seen calling each operation it keeps ([Operation
page](../operation-page/README.md)); it reads the services each team space declares through its port
`IConsumerTeamsGateway` (new), whose adapter asks Team context's published `ITeamSpaceServices.DeclaredAsync` (new), and
keeps the notices of each team space through its port `IConsumerNoticesGateway` (new). [Team context](../teamcontext.md)
reads the declared services from the `.foundry/` folder of each team space. PRD: FR-303, NFR-02.

A team whose calls the recette traffic does not show declares itself a consumer: any member of its team space declares,
from the « Changements » page of an API, its team's subscription to the whole API or to one of its operations, kept as a
dated entry of `.foundry/subscriptions.yaml` beside its declared services, and withdrawn at any time. The column of the
page then names « checkout-team · déclarée le 2026-12-10 » beside « loyalty-service · vu dans le trafic », and the team
receives before the merge the same notice as the consumers seen in the traffic: « acme-payments v2.4.1 → v3.0.0 proposée :
refunds.create, à laquelle checkout-team est abonnée, est touchée · 2026-12-10 09:30 ». Team context keeps the subscriptions
(`DeclareSubscription`, `WithdrawSubscription`, new) and publishes them (`ITeamSpaceSubscriptions.DeclaredAsync`, new);
Catalogue reads them through the same port `IConsumerTeamsGateway`.

```mermaid
timeline
  title Notices to the consumers of a proposed version
  section Command
    NotifyConsumerTeams : in each pass of the projection, after ProjectApiOperations, the notices of the teams consuming an operation a proposed version breaks
  section Query
    DeclareSubscription : Team context, a member subscribes their team to an API or one of its operations, dated
    WithdrawSubscription : Team context, a member withdraws a subscription of their team
    ITeamSpaceServices.DeclaredAsync : Team context, the services each team space declares
    ITeamSpaceSubscriptions.DeclaredAsync : Team context, the subscriptions each team space declares
    ReadApiSubscriptions : the « Changements » page, the teams subscribed beside each changed operation, and those of the caller's team
    ReadApiChanges : the « Changements » page, each changed operation with the services seen calling it
    ReadConsumerNotices : the notices kept for the team space of the caller, the most recent first
  section Read Model
    ConsumerNotice : per team space, the proposed version, the operations it touches that the team's services call, dated
    ApiChangesViewModel : each operation with its Consumers
    ConsumerNoticesViewModel : the notices of a team space
    ApiSubscriptionsViewModel : per changed operation the teams declared and the services seen whose team subscribed, and the subscriptions of the caller's team
```

## Declare the services of a team

Context: Team context. Trigger: the pass of the catalogue asks the published query `ITeamSpaceServices.DeclaredAsync`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ITeamSpaceServices.DeclaredAsync` (new, published) | — |
| Reads | Gateway | `ITeamServiceFilesGateway.DeclaredAsync` (new) | every team space of `foundry.team-spaces.directory`, its `.foundry/services.yaml`: `services`, a list of service names, or of maps with a `name` |
| Outcome | Read Model | `DeclaredService` (new, published) | `Service: text`, `TeamSpace: TeamSpaceId` |

Rules:

- **Declared by the team (Q1, reversible).** A team space declares the services it runs in `.foundry/services.yaml`
  (`services: [checkout-service]`), the name its calls carry in the traffic (client span, else `Foundry-Caller`). Two
  team spaces declaring one name are both its teams.
- **Names only.** The query answers the name of each service and its team space, nothing else of the folder; a file
  that is missing, unreadable, a link, or that leaves its team space's folder (§11 Isolation) declares nothing; a name
  that is not a text is skipped alone.

Observed: `.foundry/services.yaml` of checkout-team, `services: [checkout-service]`.

## Declare a subscription

Context: Team context. Trigger: a member of a team space presses « Déclarer un abonnement » on the « Changements » page of
an API, for the whole API or for one of its operations (`POST /api/portal/apis/{name}/subscriptions`, the team space of the
caller).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DeclareSubscription` (new) | `TeamSpace: TeamSpaceId`, `Api: ApiName`, `Operation: text?` (none: the whole API) |
| Reads | Gateway | `ITeamSubscriptionFilesGateway.SubscriptionsOf` (new) | the `TeamSubscriptions` (new) of `.foundry/subscriptions.yaml` of that team space |
| Writes | Gateway | `ITeamSubscriptionFilesGateway.Write` (new) | the `TeamSubscriptions` with the `TeamSubscription` (new: its `SubscriptionSubject` (new: API, operation or none) and `DeclaredAt`, the clock of the instance) |

Rules:

- **Any member.** The caller subscribes their own team space, never another: the team space is the caller's.
- **Dated (NFR-03).** The entry carries the moment it was declared; a subscription has no end. Declaring the same
  subject again keeps the first entry and its date.
- **Where.** `<team spaces directory>/<team space>/.foundry/subscriptions.yaml`, a list `subscriptions` of `api`,
  `operation` (absent for the whole API) and `declaredAt`, beside `services.yaml`; written to a temporary file then
  replaced, one write at a time per team space, never through a link nor out of the team space's folder. A file present
  but unreadable is never overwritten: `TeamFolderUnreadable` (HTTP 422) and nothing is written. A `.foundry` folder that cannot be written answers `TeamFolderNotWritable` (HTTP 503).
- **Team space of the caller.** A `Foundry-Team-Space` header naming a team space the caller does not belong to is
  `NotATeamSpaceMember` (HTTP 403); no header while the caller belongs to several is `TeamSpaceNotChosen` (HTTP 400).
  Neither writes, and a declaration never touches the file of another team space.
- **Written directly, not by pull request.** Unlike the other files of `.foundry`, which change through a pull request to
  the team's repository, Foundry writes `subscriptions.yaml` itself on the shared team spaces directory: a subscription is a
  light, reversible statement of interest that must reach the next notice at once, with no review. Accepted risks: a
  synchronisation of the team folder from the forge replaces the folder and may overwrite or drop the file, losing the
  subscriptions written since; the one-write-at-a-time lock holds within one process only, so two replicas of Foundry
  writing the same team space at the same moment may lose one change (the last replace wins).
- **An API the team sees.** An API the catalogue does not hold, or private to another team, is refused with
  `ApiNotInCatalogue` (HTTP 404) before the use case runs. The team context itself does not read the catalogue: an entry
  written in the file by hand for such an API notices nothing and shows nowhere until an API of that name is imported.
- **Shape.** The API and the operation are names of at most 200 characters, without control character; else
  `SubscriptionInvalid` (HTTP 400) and nothing is written.

Observed: `.foundry/subscriptions.yaml` of checkout-team, `api: acme-payments`, `operation: refunds.create`,
`declaredAt: 2026-12-10…`.

## Withdraw a subscription

Context: Team context. Trigger: a member presses « Retirer l'abonnement » beside a subscription of their team
(`DELETE /api/portal/apis/{name}/subscriptions?operation=…`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `WithdrawSubscription` (new) | `TeamSpace: TeamSpaceId`, `Api: ApiName`, `Operation: text?` |
| Reads | Gateway | `ITeamSubscriptionFilesGateway.SubscriptionsOf` | the subscriptions of that team space |
| Writes | Gateway | `ITeamSubscriptionFilesGateway.Write` | the subscriptions without that subject |

Rules:

- **At any time.** An API deleted or made private since included: the entry of that subject leaves the file; a subject not
  subscribed changes nothing. An API no team owns any more waits for an owner (`ApiWithoutOwner`, HTTP 403), as all that is
  decided about it. One the team neither sees nor follows is refused with `ApiNotInCatalogue` (HTTP 404), asked by `CheckApiFollowed`. A
  subscription to the whole API and one to an operation are two subjects: withdrawing one keeps the other.

Observed: `.foundry/subscriptions.yaml` without the entry; the column and the next notices without the team.

## Read the subscriptions of the team spaces

Context: Team context. Trigger: Catalogue asks the published query `ITeamSpaceSubscriptions.DeclaredAsync`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ITeamSpaceSubscriptions.DeclaredAsync` (new, published) | — |
| Reads | Gateway | `ITeamSubscriptionFilesGateway.DeclaredAsync` (new) | every team space of `foundry.team-spaces.directory`, its `.foundry/subscriptions.yaml` |
| Outcome | Read Model | `DeclaredSubscription` (new, published) | `TeamSpace: TeamSpaceId`, `Api: text`, `Operation: text?`, `DeclaredAt: date` |

Rules:

- **Names and a date only.** Nothing else of the folder; a file missing, unreadable, a link or out of its team space
  declares nothing; an entry without an API or a date is skipped alone.

## Read the subscribers on the « Changements » page

Context: Catalogue. Trigger: `GET /api/portal/apis/{name}/subscriptions` (`ReadApiSubscriptions`, new), read with the
« Changements » page.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadApiSubscriptions` (new) | `Api: ApiName`, `TeamSpace: TeamSpaceId` (the caller's) |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the comparisons of the API and its entry in force |
| Reads | Gateway | `IKeptApiOperationsGateway.TrafficOf` | the services seen calling each operation of the version in force |
| Reads | Gateway | `IConsumerTeamsGateway.Declared`, `.Subscribed` (new) | `ServiceTeams`, `ApiSubscriptions` (new): each `ApiSubscription` (new: team space, `SubscriptionTarget` (new), date) |
| Outcome | Read Model | `ApiSubscriptionsViewModel` (new) | `Operations: list of OperationSubscribersViewModel` (`Key: text`, `Declared: list of (Team: text, DeclaredAt: date)`, `Subscribed: list of text`), `Mine: list of (Operation: text?, DeclaredAt: date)` |

Rules:

- **Covered operations.** A subscription to the whole API covers each operation of each comparison; one to an operation
  covers that operation, named by its identifier (`refunds.create`) or its verb and path.
- **Once, the traffic first.** A subscribed team one of whose declared services is seen calling the operation is not
  listed among `Declared`: that service is listed in `Subscribed`, shown « vu dans le trafic · abonnée ». Teams by name.
- `Mine` holds the subscriptions of the caller's team to that API only (§11 Isolation leaves the other teams' to the
  column).

Observed: `operations` (`key`, `declared` with `team` and `declaredAt`, `subscribed`) and `mine`; the column of the page:
« checkout-team · déclarée le 2026-12-10 » beside « loyalty-service · vu dans le trafic ».

## Notify the teams consuming a proposed version

Context: Catalogue. Trigger: each pass of the projection of the catalogue, under its lock, after `ProjectCatalogue` and
`ProjectApiOperations`, as a step of its own, so that it reads the comparisons and the services seen calling each
operation the last pass kept.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `NotifyConsumerTeams` (new) | `Pass: PassId` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the `InternalCatalogue` of the last pass: its comparisons, the entry in force of each API |
| Reads | Gateway | `IKeptApiOperationsGateway.TrafficOf` | the `OperationsTraffic` kept for the version in force of the API: per operation, the services seen calling it (`ConsumerTraffic.Service`); the calls are not read |
| Reads | Gateway | `IConsumerTeamsGateway.Declared` (new; its adapter asks Team context's `ITeamSpaceServices.DeclaredAsync`) | `ServiceTeams` (new): each declared service and its team spaces |
| Reads | Gateway | `IConsumerTeamsGateway.Subscribed` (new; its adapter asks Team context's `ITeamSpaceSubscriptions.DeclaredAsync`) | `ApiSubscriptions`: the teams subscribed to the API or to an operation, dated |
| Reads | Gateway | `IConsumerNoticesGateway.NoticesOf` (new) | `TeamNotices` (new): the notices kept for a team space |
| Writes | Gateway | `IConsumerNoticesGateway.Add` (new) | for a team space, a `ConsumerNotice` (new): its `NoticeHeading` (the `VersionProposal`, API and proposing pull request, the `ComparedVersions` and the date of the comparison) and its `NoticedOperations` (each `NoticedOperation`: the `OperationName` and the `CallingServices` of that team) |

Rules:

- **Before the merge.** Only a comparison still proposed, its pull request open, gives a notice; a merge never does.
- **Breaking changes only (Q2, reversible).** An operation is touched when the comparison holds at least one breaking
  change of it, as `diff.classifier v1` judged it; a compatible or risky change gives no notice. The column of the page
  still shows the consumers of every changed operation.
- **Teams of the services seen.** For each touched operation, the services seen calling it in the traffic the last pass
  kept for the version in force; each service declared by a team space notifies that team space; a service no team
  declares is named in the column and notifies nobody (Q1). One notice per team space and proposed version, naming each
  touched operation its services call and only those services.
- **Teams subscribed (FR-303).** For each touched operation, each team space subscribed to the whole API or to that
  operation is notified as well; an operation it does not cover notifies it of nothing. A team both seen and subscribed is
  named once, by its services (the traffic first); a `NoticedOperation` marks `Subscribed` the operations its
  team is told of by subscription only: « refunds.create, à laquelle checkout-team est abonnée, est touchée ».
- **No duplicate (Q4, reversible).** A notice is keyed by the API and the proposing pull request. When the last notice of
  that key in the team space names the same touched operations, nothing is written; a new proposal of the version that
  touches other consumed operations gives a new notice.
- **Events API.** Foundry sees no call of a channel: only a team subscribed to the API or to the channel, by any name
  Microcks gave it in either version, is told.
- **GraphQL API.** Foundry does not tell who calls it: a team subscribed to the API, to an operation that changes, or to one
  that leads to a type that changes, is told; the notice names the type.
- **gRPC service.** Alike, by its methods; a team subscribed to the former version is told of the next one, never subscribed to it, unless one of the two is hidden from that team, as on the page.
- **Dated by the comparison.** The notice carries the date of the comparison that found the change: the pass that read
  the pull request.
- **Names only (NFR-02).** A notice holds the API, both versions, the pull request, the names of operations and of
  services and a date: never a number of calls, a value of the traffic, nor anything of the owner team (dictionaries,
  memory, rules, skills, audit detail).
- **Failures.** Team context unreadable declares no service; a store that refuses the notice fails the step alone, the
  next pass tries again; it never stops the catalogue nor the counts.
- **Where (Q3, reversible).** The notice is kept in the team space of the consumer team only, read on its Overview; no
  mail nor message is sent. Files: `<foundry.decisions.directory>/<team space>/consumer-notices.jsonl`, one line per
  notice, appended; SQLite or PostgreSQL: one row of `consumer_notices` per notice, the same line.

Observed: after the pass that compared acme-payments v3.0.0, the team space of checkout-team holds one notice naming
refunds.create and checkout-service, dated 2026-12-09 11:05; no team space holds one naming methods.list, which no
service calls; a pass that finds the same comparison writes nothing.

## Read the consumers on the « Changements » page

Context: Catalogue. Trigger: `GET /api/portal/apis/{name}/changes` (`ReadApiChanges`, unchanged entry point).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadApiChanges` | `Api: ApiName` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the internal view of the last pass |
| Reads | Gateway | `IKeptApiOperationsGateway.TrafficOf` | the traffic kept for the version in force of the API |
| Outcome | Read Model | `ApiChangesViewModel` | as before; each `OperationChangesViewModel` with `Consumers: list of text` (new), the services seen calling the operation, by name, so that their order tells nothing of their calls (NFR-02); empty when none |

Rules:

- **Names only.** The column names the services, never their calls; an operation no service called reads « aucun
  consommateur vu dans le trafic ». An operation the version in force does not hold (added by the version proposed)
  has none.
- Reading never reads Microcks, the forge nor the traffic: it shows what the last pass kept.

Observed: `consumers` on each operation of each comparison (`GET /api/portal/apis/{name}/changes`); the table of the page
gains the column « Consommateurs vus dans le trafic »: « billing-service, checkout-service » on the row of refunds.create,
« aucun consommateur vu dans le trafic » on the row of methods.list.

## Read the notices of a team space

Context: Catalogue. Trigger: a member of a team space opens its Overview (`GET /api/consumer-notices`, the team space of
the caller).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadConsumerNotices` (new) | `TeamSpace: TeamSpaceId` |
| Reads | Gateway | `IKeptConsumerNoticesGateway.NoticesOf` (new) | the notices kept for that team space only (§11 Isolation) |
| Outcome | Read Model | `ConsumerNoticesViewModel` (new) | `Notices: list of ConsumerNoticeViewModel` (`Api: text`, `CurrentVersion: text`, `ProposedVersion: text`, `NoticedAt: date`, `Operations: list of NoticedOperationViewModel` (`Operation: text`, `Services: list of text`, `SubscribedTeam: text?`, the team space when it is told by subscription only)), the most recent first |

Observed: `notices` (`api`, `currentVersion`, `proposedVersion`, `noticedAt`, `operations` with `operation` and
`services`) (`GET /api/consumer-notices`); the Overview of checkout-team shows « Avis aux consommateurs » with « acme-payments
v2.4.1 → v3.0.0 proposée : refunds.create, appelée par checkout-service, est touchée · 2026-12-09 11:05 », linked to the
« Changements » page of acme-payments (standalone).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Declare the services of a team | #560 AC-02 (checkout-service rattaché à checkout-team); Q1 |
| Notify the teams consuming a proposed version | #560 AC-02 (a notice dated before the merge), AC-03 (names only), AC-04 (no notice for an operation no service calls); Q2, Q3, Q4; #561 AC-02, AC-03, AC-04, Q3 of #561 |
| Notify the teams subscribed to an Events API | #1135 AC-03 (the subscribed teams told, as for a REST API) |
| Notify the teams subscribed to a GraphQL API | #1149 AC-02 (the teams subscribed to an operation that leads to the type told, no other) |
| Notify the teams subscribed to a gRPC service | #1154 AC-03 (the teams subscribed to a method that leads to the message told, no other) |
| Read the consumers on the « Changements » page | #560 AC-01 (the column names checkout-service and billing-service), AC-03 (no number of calls), AC-04 (« aucun consommateur vu dans le trafic ») |
| Read the notices of a team space | #560 AC-02 (the notice and its link), AC-03 (nothing of the owner team); #561 AC-02 |
| Declare a subscription | #561 AC-01, AC-04; Q2, Q4 of #561 |
| Withdraw a subscription | #561 Q1 |
| Read the subscriptions of the team spaces | #561 AC-01 to AC-04 |
| Read the subscribers on the « Changements » page | #561 AC-01, AC-04; Q3 of #561 |
