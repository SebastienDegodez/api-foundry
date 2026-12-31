<!-- skraft-architecture-brief:v1
{
  "version": 1,
  "issue": 1194,
  "forge": "github",
  "repository": "SebastienDegodez/api-foundry",
  "bodySha256": "d781347614a2907f99622dc0faa9f92ac29c9eab969c9ba6bcb58dcd29055133",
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
    "docs/domain/event-model/graphql-examples/README.md"
  ]
}
-->

# Recognise a GraphQL call however it is written

The rules are in the [event model](../../../domain/event-model/graphql-traffic/README.md), the names in the [tactical design](../../design.md#graphql-calls-of-the-traffic). This page gives what is specific to the story.

All in `GraphQlCallReading` and `GraphQlDocument`: pure functions from a text, variables and an answer to observed calls. No screen, no port.

## Paths to test

| Path | Expected |
| --- | --- |
| Literal, variable, default of the query, default of the schema | the same argument value |
| Literal enumeration, list, object, `null` | read as the variable would be |
| Variable declared and not given | absent argument |
| Alias at the root and deeper, same field twice under two aliases | names of the schema; at the root two calls, deeper the first kept |
| Named fragment, inline fragment, fragment in a fragment | unfolded on the type of the object |
| Union or interface with and without `__typename` | read; not read |
| Several operations, with, without or with a wrong `operationName` | the one named; not read; not read |
| `GET` with and without `variables` | read |
| `@skip`, `@include`, from a literal and a variable | not asked |
| Field of the answer with arguments | left out, noted `FieldWithArgumentsLeftOut` |
| Bounds and cycle of fragments | not read, in a bounded time |

## Where the tests are

Gherkin with the text of the query in the example, since a reader checks it by eye. One property: the same call written by a variable and by a literal gives the same observed call.

## Watch

The bounds are here, not in the story of the calls not read: this one opens the door to hostile text. The answer is walked with the selection, never the other way round, so a field nobody asked is ignored.
