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

```mermaid
timeline
  title Notices to the consumers of a proposed version
  section Command
    NotifyConsumerTeams : in each pass of the projection, after ProjectApiOperations, the notices of the teams consuming an operation a proposed version breaks
  section Query
    ITeamSpaceServices.DeclaredAsync : Team context, the services each team space declares
    ReadApiChanges : the « Changements » page, each changed operation with the services seen calling it
    ReadConsumerNotices : the notices kept for the team space of the caller, the most recent first
  section Read Model
    ConsumerNotice : per team space, the proposed version, the operations it touches that the team's services call, dated
    ApiChangesViewModel : each operation with its Consumers
    ConsumerNoticesViewModel : the notices of a team space
```

## Declare the services of a team

Context: Team context. Trigger: the pass of the catalogue asks the published query `ITeamSpaceServices.DeclaredAsync`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ITeamSpaceServices.DeclaredAsync` (new, published) | — |
| Reads | Gateway | `ITeamServiceFilesGateway.DeclaredAsync` (new) | every team space of `foundry.team-spaces.directory`, its `.foundry/services.yaml`: `services`, a list of service names |
| Outcome | Read Model | `DeclaredService` (new, published) | `Service: text`, `TeamSpace: TeamSpaceId` |

Rules:

- **Declared by the team (Q1, reversible).** A team space declares the services it runs in `.foundry/services.yaml`
  (`services: [checkout-service]`), the name its calls carry in the traffic (client span, else `Foundry-Caller`). Two
  team spaces declaring one name are both its teams.
- **Names only.** The query answers the name of each service and its team space, nothing else of the folder; a file
  that is missing, unreadable, a link, or that leaves its team space's folder (§11 Isolation) declares nothing; a name
  that is not a text is skipped alone.

Observed: `.foundry/services.yaml` of checkout-team, `services: [checkout-service]`.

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
- **No duplicate (Q4, reversible).** A notice is keyed by the API and the proposing pull request. When the last notice of
  that key in the team space names the same touched operations, nothing is written; a new proposal of the version that
  touches other consumed operations gives a new notice.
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
| Outcome | Read Model | `ConsumerNoticesViewModel` (new) | `Notices: list of ConsumerNoticeViewModel` (`Api: text`, `CurrentVersion: text`, `ProposedVersion: text`, `NoticedAt: date`, `Operations: list of NoticedOperationViewModel` (`Operation: text`, `Services: list of text`)), the most recent first |

Observed: `notices` (`api`, `currentVersion`, `proposedVersion`, `noticedAt`, `operations` with `operation` and
`services`) (`GET /api/consumer-notices`); the Overview of checkout-team shows « Avis aux consommateurs » with « acme-payments
v2.4.1 → v3.0.0 proposée : refunds.create, appelée par checkout-service, est touchée · 2026-12-09 11:05 », linked to the
« Changements » page of acme-payments (standalone).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Declare the services of a team | #560 AC-02 (checkout-service rattaché à checkout-team); Q1 |
| Notify the teams consuming a proposed version | #560 AC-02 (a notice dated before the merge), AC-03 (names only), AC-04 (no notice for an operation no service calls); Q2, Q3, Q4 |
| Read the consumers on the « Changements » page | #560 AC-01 (the column names checkout-service and billing-service), AC-03 (no number of calls), AC-04 (« aucun consommateur vu dans le trafic ») |
| Read the notices of a team space | #560 AC-02 (the notice and its link), AC-03 (nothing of the owner team) |
