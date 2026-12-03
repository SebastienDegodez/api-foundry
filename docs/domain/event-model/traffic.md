# Event model — Traffic observation

Context: Traffic observation (`traffic`, Supporting). Tactical design: [docs/architecture/traffic.md](../../architecture/traffic.md).
Traffic observation holds no aggregate: it translates OTLP exports into exchanges and keeps them, per team space, for their retention, in an append-only log (`ExchangeLog`).

The detailed behaviour lives in one folder per feature:

| Feature | Commands and queries of this context | Read Models | PRD |
| --- | --- | --- | --- |
| [Traffic reception](traffic-reception/README.md) | `IngestTraces` (Command, event `TracesQueued`), `KeepQueuedTraces` (Command, event `TrafficReceived`), `ForgetExpiredTraffic` (Command), `SummarizeTrafficReception` (Query), `ListObservedExchanges` (Query of the open host service `application.traffic.api`) | `QueuedTraces`, `KeptTraces`, `ReceptionReport`, `TrafficReceptionSummary`, `ObservedExchange` | E2.1, E2.2, E2.5, E2.7, H3 |

Refusals: `TrafficTokenRefused`, `TrafficReceptionSwitchedOff`, `TrafficQueueFull`, `TracesNotReadable`; none changes state or raises an event.
