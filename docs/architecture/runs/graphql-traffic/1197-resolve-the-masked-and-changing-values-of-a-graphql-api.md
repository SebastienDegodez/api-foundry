<!-- skraft-architecture-brief:v1
{
  "version": 1,
  "issue": 1197,
  "forge": "github",
  "repository": "SebastienDegodez/api-foundry",
  "bodySha256": "af7cb979e37854810309dd7270af494d259147044ac3520df958483f2320c4e2",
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
    "docs/domain/event-model/unstable-and-masked-fields/README.md"
  ]
}
-->

# Resolve the masked and changing values of a GraphQL API

The rules are in the [event model](../../../domain/event-model/graphql-traffic/README.md), the names in the [tactical design](../../design.md#graphql-calls-of-the-traffic). This page gives what is specific to the story.

`FieldVariations` and the value resolution are reused as they are: the calls of a case already carry their values. What is new is where the values sit, and the check.

## Paths to test

| Path | Expected |
| --- | --- |
| Masked field of the answer, of an argument, of an input object | replaced by the dictionary or the generators, or noted `MaskedValueToComplete` |
| Two masked arguments replaced by the same value | the rule of the same arguments applies after the replacement |
| Team without seed | kept, `MaskedValuesWithoutSeed` |
| Date, date and time, UUID, token that change | the expression of REST |
| A changing value equal to an argument | stays as observed |
| A changing argument | stays as observed |
| Field only some calls of the case asked | compared on those only |
| `{{` written by Foundry; observed; typed by a reviewer | passes; blocks; blocks |

## The check

`bodies-conform` knows an expression Foundry wrote by its exact form (those of `DynamicForm`) in a field of the answer, not by the origin of the value: the file is checked again without the proposal. A reviewer who types the same form passes too, which is right, since Microcks evaluates it the same way; any other `{{` blocks.

## Where the tests are

Gherkin for the values, the check on files, and the real Microcks, whose answer carries the date of the day.
