<!-- skraft-architecture-brief:v1
{
  "version": 1,
  "issue": 1196,
  "forge": "github",
  "repository": "SebastienDegodez/api-foundry",
  "bodySha256": "ff73a972d4b64209ca2d59488783236eb302fa97bab9796d7c40cffd54063d3c",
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

# Keep the observed GraphQL errors as examples

The rules are in the [event model](../../../domain/event-model/graphql-traffic/README.md), the names in the [tactical design](../../design.md#graphql-calls-of-the-traffic). This page gives what is specific to the story.

The answer of a `GraphQlObservedCall` gains its errors; the case is told by their codes.

## What a real Microcks does

It serves an answer with `errors`, with or without `data`, at the status 200. It serves no other status for GraphQL: a call answered 4xx or 5xx with `errors` gives the same example, at 200, noted `StatusNotServed`.

## Paths to test

| Path | Expected |
| --- | --- |
| Error with a code, without a code, two codes | one case per set of codes |
| `data` null, absent, partial | kept as observed |
| `extensions` with a stack trace, `locations` | dropped |
| Path of a root field, of its alias, deeper, absent | to that call, under the name of the schema; absent, to all |
| `errors` empty or no array | a normal answer |
| Message masked by the sender | kept and noted to complete |

## Where the tests are

Gherkin for the cases and the content of the example; the check `bodies-conform` on an answer with `errors`; the real Microcks for the answer.

## Watch

The message is observed text and may hold `{{`: the check still blocks it.
