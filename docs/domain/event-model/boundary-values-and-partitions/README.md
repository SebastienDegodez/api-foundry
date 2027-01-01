# Boundary values and equivalence partitions

A person selects the techniques « valeurs limites » or « partitions d'équivalence »; each example cites the versioned algorithm that produced it, and what could not be covered is reported.

Contexts: [Test design](../design.md), [Proposal and decision](../proposal.md). Tactical design: [design.md](../../../architecture/design.md) § Algorithm catalogue. PRD: E1.2, E1.12, §8.

```mermaid
timeline
  title Boundary values and equivalence partitions
  section Command
    LoadAlgorithmCatalog : Query at start-up, raises no event
    GenerateExamples : with the selected techniques
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    AlgorithmCatalog : the versioned algorithms Foundry runs
    ProposalReview : items with technique and algorithm, coverage report
```

## Load the algorithm catalogue at start-up

Trigger: the application start (the composition root of `Foundry.Api`). A pure read of the declared algorithms: nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `LoadAlgorithmCatalog` | none |
| Outcome | Read Model | `AlgorithmCatalog` | `Algorithms: list of AlgorithmRef` |

Refusal: two declared algorithms with the same `AlgorithmRef` return the error result `DuplicateAlgorithm` with `Algorithm: AlgorithmRef`, `FirstSource: text`, `SecondSource: text`; Foundry does not start and its message names both sources (§8).

Observed: the `DuplicateAlgorithm` error result, its `Algorithm`, `FirstSource` and `SecondSource`; Foundry not started.

## Generate boundary values

Trigger: a person asks for the examples of the loaded contract with the technique « valeurs limites » (`boundary-values`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Techniques: list of Technique?` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | see [Read a proposal for review](../proposal-review/README.md#read-a-proposal-for-review) |

Rules:

- `Techniques` absent or empty means the standard techniques, `nominal` then `declared-error` ([nominal examples](../nominal-examples/README.md), [declared errors](../declared-errors/README.md)). `declared-error` and `constraint-negative` select the same technique. Each selected technique runs once, in selection order, for each operation in contract order.
- With `boundary-values`, each bounded field of a request gives its bounds and the values just outside them, each an example labelled `boundary.values v1`: a valid value takes the nominal response, an invalid value the declared validation error response.
- The fields of a request are its path and query parameters and its body. A header gets no example of its own here, whatever its constraints, and no gap: the other examples send it with its nominal value.
- The number `generators.format v1` draws for a bounded field is none of its valid boundary values while the range holds another number, so the nominal example and the boundary ones send different requests. When nothing else tells them apart (a range of one or two numbers, a declared `example` equal to a bound), a boundary example that repeats the request of an earlier example is not written, since the mock would never serve it, and the field is not reported as not covered for it.
- Two fields of one request with the same name (`amount` in the query and in the body) keep examples of their own: when one of their example names would be the same, the field of the body keeps its name and the parameter is written `query-amount` or `path-amount`, prefixed again until its names are free. Of two fields of the body written the same (`a.b` and `b` inside `a`), the second is written `body-a.b`. Names that do not meet are unchanged.
- A field without bound gives no example and a `CoverageGap` `no-constraint`.
- A `minLength` or a `maxLength` beyond 100,000 characters gives no value and a `CoverageGap` `text-too-long`, beside the examples of the other bound if it has any; a length below zero bounds nothing.
- A field is reported not covered only when none of its values can give an example: an invalid value without declared validation error response gives no example, and the field gets a `CoverageGap` `no-error-response` only when the operation declares a response for none of its values.
- Each `CoverageGap` is reported once: a path parameter and a body field of the same name (`name` of `PATCH /pastry/{name}`) make one line.
- The value the technique sets is traced with `Origin` = `technique boundary.values v1` ([value resolution](../value-resolution/README.md#generate-examples-whose-values-are-traced)).

Refusals: an unknown technique code returns `TechniqueNotSupported`; a technique without meaning for a message returns `TechniqueNotForEvents` ([Examples of messages](../event-examples/README.md)), one without meaning for a GraphQL operation `TechniqueNotForGraphQl` ([Examples of a GraphQL API](../graphql-examples/README.md)), one without meaning for a gRPC method `TechniqueNotForGrpc` ([Examples of a gRPC service](../grpc-examples/README.md)); a contract of another kind returns `ContractNotSupported`, as in [Inspect a contract](../contract-inspection/README.md#inspect-a-contract).

Observed: `ProposalReview.Items` (`Technique` = `boundary-values`, `Algorithm` = `boundary.values v1`), the APIExamples file (each example's field value and response status), `ProposalReview.Uncovered`.

## Generate equivalence partitions

Trigger and steps as [Generate boundary values](#generate-boundary-values), with the technique « partitions d'équivalence » (`equivalence-partitions`).

Each constrained field (an enumeration, a supported format, a pattern) gives one valid representative and one invalid value, each an example labelled `equivalence.partitions v1`; the invalid value takes the declared validation error response. As for the boundary values, a representative an earlier example already sends in the same request is not written again.

Observed: `ProposalReview.Items` (`Algorithm` = `equivalence.partitions v1`), the APIExamples file (field value and response status of each example).

## Show the algorithm and the coverage report in the review

Proposal and decision only gains fields, no command, event or refusal (additions, evolution rule of [proposal.md](../../../architecture/proposal.md) § Published contract):

- in [Submit a proposal](../proposal-review/README.md#submit-a-proposal), each `ReviewItemDraft` may cite its `AlgorithmRef`, and a submission may carry `CoverageGapDraft`s;
- in [Read a proposal for review](../proposal-review/README.md#read-a-proposal-for-review), `ProposalReview.Items[].Algorithm` and `ProposalReview.Uncovered` show them.

Observed: `ProposalReview.Items[].Technique` and `.Algorithm` (`boundary.values v1`, `equivalence.partitions v1`), `ProposalReview.Uncovered` (`quantity` not covered by `boundary.values v1`).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Load the algorithm catalogue at start-up | #12 AC-04 |
| Generate boundary values | #12 AC-01, AC-03; #1040: every example reached by its own request |
| Generate equivalence partitions | #12 AC-02 |
| Show the algorithm and the coverage report in the review | #12 AC-01, AC-02, AC-03; #9 review fixes: no gap beside an example, each gap once (E1.2) |
