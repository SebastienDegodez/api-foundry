# Event model — Traffic observation

Context: Traffic observation (`traffic`, Supporting). Tactical design: [docs/architecture/traffic.md](../../architecture/traffic.md).
Traffic observation holds no aggregate: it translates OTLP exports and HAR files into exchanges and keeps them, per team space, for their retention, in an append-only log (`IExchangeLog`).

The detailed behaviour lives in one folder per feature:

| Feature | Commands and queries of this context | Read Models | PRD |
| --- | --- | --- | --- |
| [Traffic reception](traffic-reception/README.md) | `IngestTraces` (Command, event `TracesQueued`), `KeepQueuedTraces` (Command, event `TrafficReceived`), `ForgetExpiredTraffic` (Command), `SummarizeTrafficReception` (Query), `ListObservedExchanges` (Query of the open host service `Foundry.Application.Traffic`) | `QueuedTraces`, `KeptTraces`, `ReceptionReport`, `TrafficReceptionSummary`, `ObservedExchange` (with the service that called it, its client span's or its `Foundry-Caller` header's) | E2.1, E2.2, E2.5, E2.7, FR-303, H3 |
| [Flow binding](flow-binding/README.md) | `KeepQueuedTraces`, `ImportHarFile`: each exchange keeps its `Flow` (the `service.name` and `service.version` of its span's resource, its host); `ListObservedExchanges` publishes them | `ObservedExchange` (`Service`, `Host`) | E2.4, §11 Données |
| [Contract from traffic](contract-from-traffic/README.md) | `ListObservedExchanges` (unchanged), read by Test design to consolidate the contract of a flow | `ObservedExchange` | E2.4 |
| [Contract coverage by traffic](contract-traffic-coverage/README.md) | `IObservedTraffic.Window` (Query of the published API `Foundry.Application.Traffic.Published`): the days the traffic of a team space is kept, the window of its coverage; `IObservedTraffic.List` (unchanged) | `ObservationWindow` | E2.18, H3 |
| [Field divergences](field-divergences/README.md) | `KeepQueuedTraces`: each exchange keeps the trace id of its span; `ListObservedExchanges` publishes it | `ObservedExchange` (`TraceId`) | E2.9, §11 Données |
| [Traffic counts](traffic-counts/README.md) | `ListObservedExchanges`: the exchanges received after a time, each with when it was received, so that each replica counts each exchange once; the team's retention, so that counts expire with the traffic | `ReceivedExchange` | FR-102, FR-103, NFR-02, H3 |
| [Dictionary values from traffic](traffic-dictionary-values/README.md) | `ListObservedExchanges` (unchanged): Test design reads the bodies of the exchanges | `ObservedExchange` | E4.7, §11 Isolation |
| [Workflows from Gherkin scenarios](scenario-workflows/README.md) | `ListObservedExchanges` (unchanged), read by Test design for the `Location` header of the calls of the contract's operations | `ObservedExchange` (`ResponseHeaders`) | E3.4 |
| [Workflows from correlated traffic](traffic-workflows/README.md) | `ListObservedExchanges` (unchanged), read by Test design for the correlation header of each call's request or response and its trace id | `ObservedExchange` (`RequestHeaders`, `ResponseHeaders`, `TraceId`) | E3.1, §14 H9 |
| [HAR import](har-import/README.md) | `ImportHarFile` (Command, event `TrafficReceived`), through the port `IHarImportSources` | `HarImportReport` | E2.17, E2.2, H3 |
| [Screen commands](screen-commands/README.md) | `ImportHarFile` from `foundry traffic --har` | as in [HAR import](har-import/README.md) | E5.4, E2.17 |

Refusals: `TrafficTokenRefused`, `TrafficReceptionSwitchedOff`, `TrafficQueueFull`, `TracesNotReadable`, `HarCarriesCredentials`, `RecordingNotReadable`, `RecordingTooLarge`; none changes state or raises an event.
