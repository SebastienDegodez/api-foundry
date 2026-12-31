<!-- skraft-architecture-brief:v1
{
  "version": 1,
  "issue": 1198,
  "forge": "github",
  "repository": "SebastienDegodez/api-foundry",
  "bodySha256": "6798353ab58422626e0b03a1865a491b8bf92016d7670c0d58bfb84e6f0854bb",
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
        "webui"
      ],
      "adrs": []
    }
  ],
  "adrs": [],
  "documents": [
    "docs/architecture/design.md",
    "docs/domain/event-model/graphql-traffic/README.md",
    "docs/domain/event-model/traffic-reception/README.md"
  ]
}
-->

# Tell which GraphQL calls were not read, and why

The rules are in the [event model](../../../domain/event-model/graphql-traffic/README.md), the names in the [tactical design](../../design.md#graphql-calls-of-the-traffic). This page gives what is specific to the story.

`GraphQlCallReading` already stops for each reason; this story names it, counts it and shows it.

## Paths to test

One example per line of the table of reasons in the event model, plus:

| Path | Expected |
| --- | --- |
| Two reasons on one call | the first of the table |
| Two root fields, one outside the schema | the call is not read, counted once |
| Introspection, `__typename` alone, `GET /health` | not counted |
| API with reasons and no candidate | listed, no button |
| API of another team, or not bound | no reason shown |

## The screen

Under the API, one line per reason, the most frequent first, as a list with a heading that names the API: « 200 appels sans corps de requête ». Under the first reason, a short text names the two attributes to send and links to the OpenTelemetry journey. Texts in both languages, in the message files.

## Where the tests are

Gherkin with one example per reason; the HTTP view; React by role and name, by keyboard; one end-to-end screenshot for the pull request.

## Watch

A reason is a fixed identifier, never the message of the parser nor an extract of the query.
