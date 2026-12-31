<!-- skraft-architecture-brief:v1
{
  "version": 1,
  "issue": 1199,
  "forge": "github",
  "repository": "SebastienDegodez/api-foundry",
  "bodySha256": "aef99500b1e23d0079c9fc0b640028b9c139e750c826a39dceb2296c3f1223a1",
  "components": [
    "foundry"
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
        "foundry"
      ],
      "adrs": []
    },
    {
      "id": "AC-03",
      "components": [
        "foundry"
      ],
      "adrs": []
    }
  ],
  "adrs": [],
  "documents": [
    "docs/architecture/design.md",
    "docs/domain/event-model/graphql-traffic/README.md"
  ]
}
-->

# Show the GraphQL traffic in the demo of the sample

The rules are in the [event model](../../../domain/event-model/graphql-traffic/README.md), the names in the [tactical design](../../design.md#graphql-calls-of-the-traffic). This page gives what is specific to the story.

A recorded OTLP export of `claims-graph`, sent by the profile `demo` as the other recorded traffic: no service to build, no image to pull.

## What it holds

A decided claim, a declared one, an unknown one (`null`), a refused one (`FORBIDDEN`), one `declareClaim`, one date that changes, and one call without a body. Names and numbers are made up.

## Where the tests are

- `smoke.sh` checks the candidates of `Claims graph`.
- A test of the solution reads the same recording, so that it breaks before the sample does.

## Documentation

The journey OpenTelemetry of the sample, in both languages, names the two attributes and shows a minimal request. « Nothing from the traffic » leaves [the examples of a GraphQL API](../../../domain/event-model/graphql-examples/README.md), and the « Designed » mark leaves the pages of the epic.
