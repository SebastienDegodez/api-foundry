<!-- markdownlint-disable-file -->
# Light design: notify the consumers of a proposed version before its merge (#560)

## Context

- Catalogue: the « Changements » page of an API (EP-003-S02) and the pass of the projection; the services seen calling each operation are already kept per API by `ProjectApiOperations` (EP-003-S01).
- Team context: the `.foundry/` folder of each team space declares the services the team runs (new, Q1).

## Use cases

- `NotifyConsumerTeams` (Command, new, Catalogue): a step of its own in the pass of the projection, after the catalogue and the operations. Reads `IKeptCatalogueGateway` (the comparisons, the entry in force), `IKeptApiOperationsGateway.TrafficOf` (the services seen calling each operation), `IConsumerTeamsGateway` (new, adapter over Team context's published `ITeamSpaceServices.DeclaredAsync`, new) and `IConsumerNoticesGateway` (new: the notices of a team space, file and database adapters). Domain: `ConsumerNotice` (new), `NoticeHeading`, `VersionProposal`, `NoticedOperations`, `NoticedOperation`, `CallingServices`, `ServiceName`, `ServiceTeams`, `OperationConsumers`, `TeamNotices` (new); the decision `ConsumerNoticing` (new domain service) builds the notices of a comparison.
- `ReadApiChanges` (Query, changed): each operation with the services seen calling it (`Consumers`), names only.
- `ReadConsumerNotices` (Query, new, Catalogue): the notices of the caller's team space (`IKeptConsumerNoticesGateway`), `GET /api/consumer-notices`, shown on the Overview of the team space.
- `ITeamSpaceServices.DeclaredAsync` (published query, new, Team context): the services of `.foundry/services.yaml` of every team space (`ITeamServiceFilesGateway`, new).

## Scenario groups

1. AC-01, AC-04 (column): `ReadApiChanges` with the consumers of each operation.
2. AC-02, AC-04 (notice): `NotifyConsumerTeams` then `ReadConsumerNotices`.
3. AC-03: the notice and the column carry names only, nothing of the owner team.

## Assumptions

- Q1 (reversible): a team declares its services in `.foundry/services.yaml` (`services: [checkout-service]`); a service no team declares is named in the column and notifies nobody. Isolated in `FileSystemTeamServices` and `ITeamSpaceServices`.
- Q2 (reversible): only an operation with a breaking change notifies; the column shows the consumers of every changed operation. Isolated in `ConsumerNoticing`.
- Q3 (reversible): the notice is kept in the team space only, read on its Overview; no mail, no message. Isolated in the store and `ReadConsumerNotices`.
- Q4 (reversible): one notice per API and proposing pull request; a new one only when the consumed operations it touches change. Isolated in `TeamNotices.HasNoticed`.
- The notice is dated by the comparison that found the change (the pass that read the pull request): 2026-12-09 11:05 in AC-02.
- A notice is written only for a comparison still proposed, never for a merged one (« avant la fusion »).
- New table `consumer_notices`, schema version 5 (#777 also raises it to 5: the second merged takes 6).
