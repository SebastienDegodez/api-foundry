<!-- skraft-architecture-brief:v1
{
  "version": 1,
  "issue": 1195,
  "forge": "github",
  "repository": "SebastienDegodez/api-foundry",
  "bodySha256": "e28a5eb9b67ab6d839a8ebf55e313916ad794716046b110bcd6e03e16de7d91c",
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
        "foundry"
      ],
      "adrs": []
    },
    {
      "id": "AC-03",
      "components": [
        "foundry",
        "webui"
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
    "docs/domain/event-model/traffic-deduplication/README.md"
  ]
}
-->

# Keep one example per observed case of a GraphQL API

The rules are in the [event model](../../../domain/event-model/graphql-traffic/README.md), the names in the [tactical design](../../design.md#graphql-calls-of-the-traffic). This page gives what is specific to the story.

`GraphQlCases` over `traffic.dedup v1`, which gains one notion: a field not asked takes no part in the comparison.

## Order of the decisions

1. Sort the calls: most fields asked first, then first received.
2. Each call joins the first case it agrees with on every field both asked, or opens one.
3. A case keeps the first of its calls whose arguments no earlier case holds. None: the case is dropped and its calls are counted in `SameArguments`.
4. Name the candidates, note the fields the kept call did not ask.

## Paths to test

| Path | Expected |
| --- | --- |
| Same case, fewer fields, in both orders of arrival | one case, the fuller call kept |
| As many fields asked | the first received |
| Enumeration value, `null` object, list empty or not | as `traffic.dedup v1` tells them |
| Same arguments, another call available; none available | the other call; dropped and counted |
| Arguments in another order, number `1` and `1.0` | the same arguments |
| Value outside the schema | a case of its own, `OutsideContract` |
| Every field asked; some not | no note; `FieldsNotAsked` with the names |
| Required field of the schema not asked; asked and missing | no finding of `bodies-conform`; flagged |
| No argument, enumeration, list or object argument | `MockAnswersFirstExample`; none with a single example |
| More cases than the limit | the rest counted as left out |

## Where the tests are

Gherkin for the 120 calls of the issue. The REST scenarios of the deduplication stay as they are and stay green. React: the line of the calls with the same arguments, read by its accessible text. The real Microcks: every delivered example answers its own call.
