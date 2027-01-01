# Contract inspection

A person loads a contract and sees what it holds before generating anything.

Context: [Test design](../design.md). Tactical design: [design.md](../../../architecture/design.md) § Gateways (`IContractReaderGateway`). PRD: E1.1, E1.11.

```mermaid
timeline
  title Contract inspection
  section Command
    InspectContract : Query, raises no event
  section Event
    none : a contract is read, not recorded
  section Read Model
    ContractOverview : what the loaded contract holds
```

## Inspect a contract

Trigger: a person loads a contract file. A pure read: nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `InspectContract` | `Contract: ContractDocument` |
| Outcome | Read Model | `ContractOverview` | `ApiName: text`, `ApiVersion: text`, `Operations: list of OperationKey` |

Refusals (none changes state or raises an event):

- `ContractNotSupported`: the contract is neither OpenAPI 3.x, nor AsyncAPI 2.x or 3.x, nor a GraphQL schema, nor the `.proto` file of a single gRPC service in a package (Swagger 2.0, AsyncAPI 1.x, anything else). The message names the supported contracts (E1.11). An AsyncAPI contract, a GraphQL schema and a `.proto` file are read by the generation of examples alone ([Examples of messages](../event-examples/README.md), [Examples of a GraphQL API](../graphql-examples/README.md), [Examples of a gRPC service](../grpc-examples/README.md)); the scenarios, the workflows and the traffic read OpenAPI only, and refuse it.
- `ContractWithoutOperation`: a contract that declares no operation. HTTP 422 and a message.
- `DuplicateOperation`: an OpenAPI 3.x contract that declares the same `OperationKey` twice. HTTP 422 and a message naming that operation.

Every generation that reads a contract ([nominal examples](../nominal-examples/README.md) and the features built on it) refuses the same way, and submits no proposal.

Observed: `ContractOverview.Operations`; the `ContractNotSupported`, `ContractWithoutOperation` and `DuplicateOperation` error results and their messages.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Inspect a contract | #23 AC-04, load step of AC-05 |
