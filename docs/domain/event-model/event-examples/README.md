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
- **A message the mock does not send gets no example**, and a `CoverageGap` says why: `channel-parameters` (the address has parameters), `expects-reply`, `content-elsewhere` (described in another document), `content-not-json` (Avro, Protobuf), `content-not-described`, `read-by-microcks` (a content or a header value, from the contract or from a dictionary, that Microcks would read as an expression: `{{`, `request.` or `response.`), `header-split` (a header value with a comma, which Microcks cuts into several values at import). `foundry generate` prints the same reasons.
- **The rule holds after a correction.** A value corrected in review that Microcks would not send as written (an expression, a comma in a header) is the finding `NotSentAsWritten` of `bodies-conform`, which blocks the delivery, unlike a content outside its schema.
- **Every header the contract declares**, `Content-Type`, `Accept` and `Authorization` included: OpenAPI leaves those out of the parameters of a call, AsyncAPI does not for a message.
- **Bounds.** The examples of one generation, for messages as for calls, stop at 5,000 per technique and 2 million characters in all, shared equally between the techniques (`ExampleBudget`), so that the bounds of a wide message never take the place of a nominal example, and the file stays within what the delivery checks read. Each operation left out, in whole or in part, is a `CoverageGap` `too-many-examples`, on the screen and in `foundry generate`; the same contract always stops at the same example. The document goes through `ContractGuard` (size, depth, aliases, no reference that leaves it), as every contract.
- **The kind is given, not guessed.** `ProposalReview.Events` (`protocol` of the API, `EVENT` or `REST`) comes from the contract: an operation `SEND /orders` of OpenAPI 3.2 is not a message.
- **The pull request of the portal replaces the file**, as for a REST API: it carries the whole examples file as reviewed at its path, and an example a person added there is lost if the difference is merged as it is. `foundry generate --merge-into` adds the new messages without changing the text already written ([Merge](../pipeline-generation/README.md#merge-into-the-apis-examples-file-and-report-for-a-machine)).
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

What a real Microcks 1.16.0 shows (`EventExamplesInMicrocksTest`, AsyncAPI 2 and 3, WebSocket and NATS):

- the file is imported, its examples are attached to their operation, and the accepted ones, only them, are heard on the channel;
- the headers are sent with the values delivered over NATS, `Content-Type` included (Microcks writes each value there in Base64); over WebSocket Microcks sends none;
- the operation is the only link: nothing in the file names the message, so its name starts the name of the example;
- an example of the same name as one of the contract does not replace it;
- a decimal loses its last zeros when it is sent (`1.10` is heard `1.1`).

Refusals: those of [Inspect a contract](../contract-inspection/README.md#inspect-a-contract); `TechniqueNotForEvents` (HTTP 422, exit code 64 of the command line). No proposal is submitted.

Observed: `ProposalReview.Items` and `.Files`, `ProposalReview.Uncovered`; on the mock, the messages of the accepted examples.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Generate the examples of messages | #1136 AC-01, AC-02, AC-03, AC-04, AC-05 |
