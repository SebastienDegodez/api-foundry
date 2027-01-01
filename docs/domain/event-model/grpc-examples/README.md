# Examples of a gRPC service

A person asks for the examples of a `.proto` file and gets, for each method without stream, the message sent and the message received, reviewed and delivered as the examples of a REST API.

Contexts: [Test design](../design.md), [Proposal and decision](../proposal.md). Tactical design: [design.md](../../../architecture/design.md) § Gateways (`IContractReaderGateway`). PRD: E1.11, E1.2, E1.6, E1.8.

```mermaid
timeline
  title Examples of a gRPC service
  section Command
    GenerateExamples : the same command as for a REST contract
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ContractOverview : with the kind of the contract
    ImportedApis : with the gRPC services when the screen asks for them
    ProposalReview : read in Proposal and decision
```

## Generate the examples of a proto file

Trigger: a person asks for the examples of a gRPC service, from its `.proto` file or from Microcks, on the Generate screen or with `foundry generate`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `InspectContract` | `Contract: ContractDocument` |
| Outcome | Read Model | `ContractOverview` | as in [Inspect a contract](../contract-inspection/README.md#inspect-a-contract), with `Kind: Grpc` |
| Then | Command | `GenerateExamples` | as in [Nominal examples](../nominal-examples/README.md#generate-nominal-examples), with `Techniques: list of Technique` |
| State change | Domain Event | `ProposalSubmitted` | unchanged |
| Outcome | Read Model | `ProposalReview` | the `APIExamples` file and the `APIMetadata` file of its dispatchers, one item per example, the methods without example in `Uncovered` |

Rules:

- **One engine.** `IContractReaderGateway` answers a `GrpcContract`: each method is told as an operation whose request body is the message sent and whose response body is the message received (`TranslatedGrpc`). The techniques, the [value resolution](../value-resolution/README.md), the seed and the origins are those of a REST contract. The same seed gives the same files, and the command line writes those of the screen byte for byte.
- **From the contract, never from the traffic**: messages are not in the traces. The screen says it. Nothing comes from the AI, a scenario or a workflow either.
- **The service and its version** are those Microcks names: `<package>.<service>`, the version being the last part of a package of three parts or more, else the whole package. A file loaded by a person holds exactly one service with a method, in a package; any other, or one with two fields of the same JSON name, is `ContractNotSupported`. Microcks 1.16.0 imports a file only when one of its lines starts with `syntax = "proto3";`, compared as text: a proto2 file, single quotes or other spaces, even before the semicolon, are `ProtoSyntaxNotImported`, which gives the line to write. From Microcks, the files the service imports are read too.
- **The techniques.** `nominal` and one example per value of an enumeration of the message sent (`equivalence-partitions`), one per number when `allow_alias` gives a number two names, since the mock answers the first only. The nominal example takes the first value, or, when the zero one ends in `_UNSPECIFIED` or `_UNKNOWN`, the first whose number is not zero; the zero one then has its own example. Any other is refused with `TechniqueNotForGrpc`, because a `.proto` file writes no bound, no error answer and no state.
- **An enumeration received** takes the value of the field of the same name in the request, else its first value.
- **A message as protobuf writes it in JSON**: a whole number of 64 bits is a text, a date and a duration a text, a field bears its JSON name, a map is an object. One member of a `oneof` is given, an `optional` field is left out when no source gives its value, instead of being left to complete; a `required` one of an imported proto2 file is given. A message that contains itself stops where it comes back.
- **A value no source gives is left to complete, not invented**, as for REST: a text whose name says nothing, `bytes`, `google.protobuf.Any`, `Value`, `ListValue` and `FieldMask`.
- **A method without example is reported** by a `CoverageGap`: `stream-not-generated` (it sends or gives a stream: an example holds one message each way), `type-not-read` (a type is declared in a file Foundry did not read, which it does not guess), `answer-read-by-microcks` (an answer with `{{`, which Microcks would evaluate), `message-without-fields` (one of its messages is a value of Google without field, `StringValue`, `Any` or `Timestamp`, which an examples file does not hold alone). The other methods have theirs.
- **How the mock chooses.** Each method of several examples has its dispatcher in the `APIMetadata` file, `JSON_BODY` for one field that varies, `JS` otherwise: Microcks alone compares neither a field in several words, nor a nested message, nor a value by default, which protobuf does not send. The dispatcher reads a value by default at its absence (`GrpcMethod.Sent`).
- **The dispatchers follow the review.** The ZIP, the preview and the pull request write them again from the examples kept, as they were corrected (`DispatchedRejectionFilter`). An example whose request always gets an earlier one is `SameArgumentsAsBefore` and blocks.
- **The file of the repository.** `foundry generate --merge-into` merges the dispatchers and keeps those already there. The pull request of the screen replaces the file of the same name with everything it holds (labels, dispatchers, other operations): a proposal is delivered as it was approved (P-I7), without reading the repository, which the person picks after the preview is read. The preview says so before the button that opens the pull request and marks the file « added or replaced »; the text of the pull request says it too. The file of the ZIP is to merge by hand, as the Generate screen says. When no method needs a dispatcher any more, the delivery holds no `APIMetadata` file: the one of the repository stays as it is, and its dispatchers, which may name examples that are gone, are to remove by hand.
- **A script is a whole function.** For a gRPC method Microcks runs the script of the `JS` dispatcher as it is written, where it writes `function process()` around the one of a REST operation; without it, the mock always gives the first example (`WrittenRule`).
- **The checks** of the delivery name each field the contract refuses (`BodyOffContract`): an unknown field, a value outside its enumeration, a number out of the range of its type, a second member of a `oneof`. As for REST they flag without blocking. An answer Microcks would evaluate is `NotAnsweredAsWritten` and blocks.
- **Bounds.** Those of every generation: `ExampleBudget`, 5,000 examples per technique, 2 million characters.

The file, as Microcks accepts it:

```yaml
apiVersion: mocks.microcks.io/v1alpha1
kind: APIExamples
metadata: {name: acme.payments.v1.RefundService, version: v1}
operations:
  CreateRefund:
    nominal:
      request:
        body: {paymentId: paymentId-1, reason: REFUND_REASON_DUPLICATE}
      response:
        mediaType: application/json
        status: "200"
        body: {refundId: refundId-1, reason: REFUND_REASON_DUPLICATE}
```

What a real Microcks 1.16.0 shows (`GrpcExamplesInMicrocksTest`, calls sent with `grpcurl`):

- the two files a person delivers are imported, and the mock gives back every example, whatever the fields: names in several words, nested messages, several enumerations, booleans, 64 bits, dates, wrappers, maps, lists, `oneof`;
- `foundry generate` writes the same two files.

Refusals: those of [Inspect a contract](../contract-inspection/README.md#inspect-a-contract); `ProtoSyntaxNotImported` (HTTP 422, exit code 1); `TechniqueNotForGrpc` (HTTP 422, exit code 64 of the command line). No proposal is submitted.

Limits: two examples that differ only inside a list are one request for the dispatcher.

Observed: `ProposalReview.Items` and `.Files`, `ProposalReview.Uncovered`, `ProposalReview.Notices`; on the mock, the answer to the message of each accepted example.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Generate the examples of a proto file | #1155 AC-01, AC-02, AC-03, AC-04 |
