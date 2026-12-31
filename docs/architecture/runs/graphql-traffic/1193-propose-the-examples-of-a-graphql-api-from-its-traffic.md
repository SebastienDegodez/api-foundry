<!-- skraft-architecture-brief:v1
{
  "version": 1,
  "issue": 1193,
  "forge": "github",
  "repository": "SebastienDegodez/api-foundry",
  "bodySha256": "159e75c79c455f5ef75f6df602a9d7194514190b33e2c9fa8c25ada9380ef394",
  "components": [
    "foundry",
    "webui"
  ],
  "criteria": [
    {
      "id": "AC-01",
      "components": [
        "foundry"
      ],
      "adrs": []
    },
    {
      "id": "AC-02",
      "components": [
        "foundry",
        "webui"
      ],
      "adrs": []
    },
    {
      "id": "AC-03",
      "components": [
        "foundry"
      ],
      "adrs": []
    },
    {
      "id": "AC-04",
      "components": [
        "foundry"
      ],
      "adrs": []
    },
    {
      "id": "AC-05",
      "components": [
        "foundry"
      ],
      "adrs": []
    },
    {
      "id": "AC-06",
      "components": [
        "foundry"
      ],
      "adrs": []
    }
  ],
  "adrs": [],
  "documents": [
    "docs/architecture/design.md",
    "docs/domain/event-model/graphql-traffic/README.md",
    "docs/domain/event-model/flow-binding/README.md",
    "docs/domain/event-model/graphql-examples/README.md"
  ]
}
-->

# Propose the examples of a GraphQL API from its traffic

The rules are in the [event model](../../../domain/event-model/graphql-traffic/README.md), the names in the [tactical design](../../design.md#graphql-calls-of-the-traffic). This page gives what is specific to the story.

The walking skeleton of the epic: from an OTLP export to the answer of a real Microcks, for the simplest call only.

## What it builds

- `IGraphQlTrafficSources` and its adapter; the second correspondence table; the GraphQL APIs in the flows, the candidates and the proposal.
- `GraphQlDocument` and its adapter, `GraphQlCallReading`, `GraphQlObservedCall`, for **one operation, one root field, arguments given as variables, plain fields**. Any other writing gives no candidate, and nothing else: its reasons come with their own story.
- The kept call of a case is the first one, as for REST.

## Paths to test

| Path | Expected |
| --- | --- |
| Name, label, mapping line | bound, by that rule |
| REST and GraphQL API of the same name | each keeps its calls; the REST binding does not change |
| Schema of another team, schema unreadable, Microcks silent | not bound; left out; the source listed as not reached |
| Schema in Microcks and in the repository | one API, the repository first |
| Body that is no JSON, no `query`, unreadable query | no candidate, the others are read |
| Mutation | `MUTATION declareClaim` in the review, `declareClaim` in the file |
| Any other writing | no candidate, no failure |

## Where the tests are

- Gherkin on the three use cases, through fakes of the ports; the flow, the candidate, the refusals.
- The adapter of the documents on real texts.
- The real Microcks: an OTLP export, the proposal, the file imported, the same call answered.
- The audit: the list of its contracts is the same with a GraphQL API in the team.

## Watch

`ProposeTrafficExamplesUseCase` reaches six dependencies. The file is written by the writer of the generation, never by a second one.
