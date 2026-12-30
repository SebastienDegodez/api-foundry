# Examples of the messages of an Events API

A person asks for the examples of an AsyncAPI contract and gets, for each message the mock sends, a nominal one and those at the bounds, reviewed and delivered as the examples of a REST API.

Contexts: [Test design](../design.md), [Proposal and decision](../proposal.md). Tactical design: [design.md](../../../architecture/design.md) § Gateways (`IContractReaderGateway`). PRD: E1.11, E1.2, E1.6, E1.8.

```mermaid
timeline
  title Examples of the messages of an Events API
  section Command
    GenerateExamples : the same command as for a REST contract
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ContractOverview : with the kind of the contract
    ImportedApis : with the Events APIs when the screen asks for them
    ProposalReview : read in Proposal and decision
```

## Generate the examples of messages

Trigger: a person asks for the examples of an AsyncAPI 2.x or 3.x contract, loaded from a file, from the team's repository or from Microcks, on the Generate screen or with `foundry generate`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `InspectContract` | `Contract: ContractDocument` |
| Outcome | Read Model | `ContractOverview` | as in [Inspect a contract](../contract-inspection/README.md#inspect-a-contract), with `Kind: Rest or Events` |
| Then | Command | `GenerateExamples` | as in [Nominal examples](../nominal-examples/README.md#generate-nominal-examples), with `Techniques: list of Technique` |
| State change | Domain Event | `ProposalSubmitted` | unchanged |
| Outcome | Read Model | `ProposalReview` | one `APIExamples` file, one item per example, the messages without example in `Uncovered` |

Rules:

- **One engine.** `IContractReaderGateway` answers an `IExampleContract`: a `RestContract` or an `EventContract`. The content and the headers of a message are JSON schemas, so the techniques, the [value resolution](../value-resolution/README.md), the seed and the origins are those of a REST contract. The same seed gives the same files, and the command line writes those of the screen byte for byte.
- **The techniques of a message.** `nominal`, `boundary-values` and `equivalence-partitions`; the first two when none is asked. Any other is refused with `TechniqueNotForEvents`: nothing answers a message, so it has neither error response nor state to read. The screen shows them closed, with the reason, and the values come from the contract and not from the traffic, since messages are not in the traces.
- **Never an invalid message.** Microcks does not choose a message: it sends each example it holds, in turn, to everyone who listens. An invalid one would break the consumers of the mock, so a value outside the contract is a `CoverageGap` `invalid-not-sent`, and a correction outside the contract is flagged by `bodies-conform` as for REST.
- **A message the mock does not send gets no example**, and a `CoverageGap` says why: `channel-parameters` (the address has parameters), `expects-reply`, `content-elsewhere` (described in another document), `content-not-json` (Avro, Protobuf), `content-not-described`, `read-by-microcks` (a content Microcks would read as an expression: `{{`, `request.` or `response.`). `foundry generate` prints the same reasons.
- **Bounds.** The document goes through `ContractGuard` (size, depth, aliases, no reference that leaves it), as every contract.
- **No AI, scenario, workflow or dispatcher** for an Events API.

The file, as Microcks accepts it:

```yaml
apiVersion: mocks.microcks.io/v1alpha1
kind: APIExamples
metadata: {name: orders-events, version: 1.0.0}
operations:
  SUBSCRIBE orders/created:        # AsyncAPI 3: SEND <name of the operation>
    OrderCreated nominal:          # <name of the message> <example>
      eventMessage:
        headers: {correlationId: c-1}
        payload: {orderId: ORD-1, amount: 582, currency: EUR}
```

What a real Microcks 1.16.0 shows (`EventExamplesInMicrocksTest`, AsyncAPI 2 and 3, WebSocket):

- the file is imported, its examples are attached to their operation, and the accepted ones, only them, are heard on the channel;
- the operation is the only link: nothing in the file names the message, so its name starts the name of the example;
- an example of the same name as one of the contract does not replace it;
- a decimal loses its last zeros when it is sent (`1.10` is heard `1.1`).

Refusals: those of [Inspect a contract](../contract-inspection/README.md#inspect-a-contract); `TechniqueNotForEvents` (HTTP 422, exit code 64 of the command line). No proposal is submitted.

Observed: `ProposalReview.Items` and `.Files`, `ProposalReview.Uncovered`; on the mock, the messages of the accepted examples.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Generate the examples of messages | #1136 AC-01, AC-02, AC-03, AC-04, AC-05 |
