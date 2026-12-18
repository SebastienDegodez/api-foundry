<!-- markdownlint-disable-file -->
# Implementation plan: notify the consumers of a proposed version before its merge (#560)

| Group | Scenarios | Rule | Enters through | Production code it needs | Test-plan rows |
|---|---|---|---|---|---|
| 1 | S1 | the column names the services seen calling each changed operation, names only | `ReadApiChanges` | Application `OperationsTraffic.Consumers`, `OperationChangesViewModel.Consumers`; Api `OperationChangesView.Consumers` | Walking skeleton of S1, S1 |
| 2 | S2, S4 | one notice per consumer team of an operation a still proposed version breaks, not again for the same operations | `NotifyConsumerTeams`, `ReadConsumerNotices` | Domain `ConsumerNoticing`, `TeamNotices`, `ServiceTeams`; Application ports; Team context `TeamSpaceServices`, `FileSystemTeamServices`; Infrastructure `FileConsumerNotices`, `DatabaseConsumerNotices`, `ConsumerNoticeLines`; schema `consumer_notices`; Api `GET /api/consumer-notices` | S2, S4, Domain rows |
| 3 | S3 | names only, nothing of the owner team | `NotifyConsumerTeams`, `ReadApiChanges`, `ReadConsumerNotices` | none beyond groups 1–2 | S3 |

Then the web UI: the column « Consommateurs vus dans le trafic » of the « Changements » page and the zone « Avis aux consommateurs » of the Overview, with their labels, the contract `foundry-api.yaml` and its examples, `served-operations.txt`.
