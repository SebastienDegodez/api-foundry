# Examples of a GraphQL API

A person asks for the examples of a GraphQL schema and gets, for each query and each mutation the mock serves, its query, its variables and a complete answer, reviewed and delivered as the examples of a REST API.

Contexts: [Test design](../design.md), [Proposal and decision](../proposal.md). Tactical design: [design.md](../../../architecture/design.md) § Gateways (`IContractReaderGateway`). PRD: E1.11, E1.2, E1.6, E1.8.

```mermaid
timeline
  title Examples of a GraphQL API
  section Command
    GenerateExamples : the same command as for a REST contract
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ContractOverview : with the kind of the contract
    ImportedApis : with the GraphQL APIs when the screen asks for them
    ProposalReview : read in Proposal and decision
```

## Generate the examples of a GraphQL schema

Trigger: a person asks for the examples of a GraphQL schema, loaded from a file, from the team's repository or from Microcks, on the Generate screen or with `foundry generate`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `InspectContract` | `Contract: ContractDocument` |
| Outcome | Read Model | `ContractOverview` | as in [Inspect a contract](../contract-inspection/README.md#inspect-a-contract), with `Kind: GraphQl` |
| Then | Command | `GenerateExamples` | as in [Nominal examples](../nominal-examples/README.md#generate-nominal-examples), with `Techniques: list of Technique` |
| State change | Domain Event | `ProposalSubmitted` | unchanged |
| Outcome | Read Model | `ProposalReview` | one `APIExamples` file, one item per example, the operations without example in `Uncovered` |

Rules:

- **One engine.** `IContractReaderGateway` answers a `GraphQlContract`: each query and each mutation is told as an operation whose request body holds the arguments and whose response body holds the answer (`TranslatedGraphQl`). The techniques, the [value resolution](../value-resolution/README.md), the seed and the origins are those of a REST contract. The same seed gives the same files, and the command line writes those of the screen byte for byte.
- **The name and the version** come from the line Microcks itself asks for, `# microcksId: <name> : <version>`. A schema without it is refused with `GraphQlSchemaUnnamed`, which gives the line to write.
- **The techniques.** `nominal`, one example per value of an enumeration (`equivalence-partitions`), then the bounds when they are asked (`boundary-values`). Any other is refused with `TechniqueNotForGraphQl`: the mock answers neither error nor status, and the examples of the traffic are opened from the Sources screen ([Examples of a GraphQL API from its traffic](../graphql-traffic/README.md)). The screen shows them closed, with the reason.
- **An enumeration the call sends gets one example per value**, an argument or a field of an input type. An enumeration that is only answered takes its first value, since no call could ask for another; a list of an enumeration takes one value.
- **A schema carries few rules.** Its types say no bound, so `boundary-values` finds one only where the schema writes it (`@constraint(min: 1, max: 5)`), and answers `no-constraint` elsewhere. The screen says so instead of making bounds up.
- **The query is written from the schema**: it declares its variables, then asks for every field it gives an answer to, the types of a union or of an interface by a named fragment with `__typename`, since Microcks ignores the fields of an inline one. A cycle stops at the type that comes back: an empty list, null, or the field left out.
- **What the mock really answers is said.** Microcks compares the text of the variables with the arguments; when an operation has no argument, or one that is an enumeration, a list, an input type or a scalar of the schema's own, it always gives its first example: the `DesignNotice` `MockAnswersFirstExample`, on the screen and in the report of the command line. The examples stay useful to read and to test.
- **An operation the mock does not serve gets no example**, and a `CoverageGap` says why: `subscription-not-served`, `root-renamed` (a root type of another name than `Query` or `Mutation`), `answer-not-described`, `answer-read-by-microcks` (an answer with `{{`, which Microcks would evaluate). Two examples of the same arguments are never both delivered: the second is `same-arguments`. A value outside the schema is `invalid-not-answered`.
- **The rule holds after a correction.** A value corrected in review that Microcks would not answer as written (an expression, a null variable beside others, the arguments of another example) is a finding of `bodies-conform` that blocks the delivery and names the real cause: `NotAnsweredAsWritten` (an expression in double braces), `VariableWithoutValue` (each variable the query names and that has none) or `SameArgumentsAsBefore` (the earlier example the mock always gives). Variables or an answer outside the schema are flagged as for REST. A required argument no source gives a value to is left to complete, flagged and not blocking: until then the mock refuses the call. So is a required field of an input type nested beyond 5 levels, or in an input of more than 200 parts: it is not unrolled, and noted `RequiredValueToComplete`.
- **Two names for one operation.** Microcks and the review call it `QUERY film`; the file writes `film`, the only key Microcks accepts there (`OperationKey.InExamplesFile`). The examples delivered are kept under `QUERY film`: [the page of the operation](../operation-page/README.md) shows them reviewed, and an agent reads them under the rule of a REST API (`ExampleMaking.IsReadableByAgents`).
- **Bounds.** Those of every generation (`ExampleBudget`: 5,000 examples per technique, 2 million characters), and those of the reading of a schema. The 40,000 parts of a schema are shared between its operations as they come, so a schema of many operations has shallower answers rather than operations without example; one that needs more than 1,000 parts for its first level alone gets no example and is `too-many-examples`. The nominal examples come first: they may take the whole generation, and what goes past the bound is left out of the other techniques.
- **The same limit when reading and when checking.** A schema whose document of the checks would go past the limit of a contract (3,145,728 characters) is refused as soon as it is loaded with `GraphQlSchemaTooLarge`, which gives the limit; one of too many operations is refused before anything is unrolled.
- **A length no example holds** (`@constraint(minLength: 2000000000)`) is `text-too-long`, as [for REST](../boundary-values-and-partitions/README.md).
- **Nothing from the AI, a scenario or a workflow** for a GraphQL API: the screen says it.

The file, as Microcks accepts it:

```yaml
apiVersion: mocks.microcks.io/v1alpha1
kind: APIExamples
metadata: {name: films-graph, version: 1.0.0}
operations:
  film:                            # never QUERY film
    nominal:
      request:
        body:
          query: "query film($id: ID!) { film(id: $id) { id title } }"
          variables: {id: f-1}
      response:
        mediaType: application/json
        status: "200"
        body: {data: {film: {id: f-1, title: Metropolis}}}
```

What a real Microcks 1.16.0 shows (`GraphQlExamplesInMicrocksTest`):

- the file is imported, its examples are attached to their operation, and the mock answers each accepted one to its own call, from its variables and whatever the text of its query;
- an operation whose argument is an enumeration always gives its first example;
- a call that gives some variables and not another the example declares is refused (400).

Refusals: those of [Inspect a contract](../contract-inspection/README.md#inspect-a-contract); `GraphQlSchemaUnnamed`, `GraphQlSchemaTooLarge` and `TechniqueNotForGraphQl` (HTTP 422; the last is exit code 64 of the command line). No proposal is submitted.

Limits: a query and a mutation of the same name share one key in the file, so Microcks attaches their examples to both, and `--merge-into` never writes a name the file already has under that key, whichever of the two it was written for; an example a person wrote in the file with the arguments of a new one is not compared with it by `--merge-into`.

Observed: `ProposalReview.Items` and `.Files`, `ProposalReview.Uncovered`, `ProposalReview.Notes`; on the mock, the answer to the call of each accepted example.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Generate the examples of a GraphQL schema | #1150 AC-01, AC-02, AC-03, AC-04 |
