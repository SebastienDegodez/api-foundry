---
title: "Algorithms and value origins"
description: "The versioned algorithms that produce a proposal, and the weight of each value origin in the confidence score."
sidebar_position: 4
---

# Algorithms and value origins

Each proposal cites the algorithm that made it, and each value its origin. Why they are ranked:
[Where a value comes from](../explanations/where-a-value-comes-from.md).

## Algorithms

An algorithm is cited with its version, such as `boundary.values v1`.

| Algorithm | What it does | Can be switched off |
| --- | --- | --- |
| `equivalence.partitions` | One example per group of values that behave alike | yes |
| `boundary.values` | Each limit, and the value just outside it | yes |
| `state.transitions` | One example per state of a resource, one workflow per path | yes |
| `generators.format` | A realistic value from the format or the name of a field | no |
| `generators.required` | A required boolean, error code or identifier nothing else gives | no |
| `path.naming` | `/orders/C-1042` becomes `/orders/{orderId}` | no |
| `schema.inference` | A schema from the bodies observed; a conflict of types is reported | no |
| `diff.classifier` | Tells a breaking change from a compatible one | no |
| `traffic.dedup` | One candidate example per case observed | no |

## Origins and weights

The confidence score of an example is the mean weight of its values, rounded down to two decimals.

| Origin | Weight |
| --- | --- |
| A person, in review | 1.00 |
| The test technique, for the field it varies | 1.00 |
| A Microcks expression | 1.00 |
| The contract | 1.00 |
| An existing Arazzo workflow | 1.00 |
| A Gherkin scenario | 0.90 |
| A team dictionary | 0.80 |
| The team memory | 0.70 |
| The traffic | 0.70 |
| A generator, or a numbered key | 0.60 |
| The AI, guided by a versioned skill | 0.50 |
| The AI | 0.40 |
| A masked value, or an unknown origin | 0.00 |

## Notes for the reviewer

| Note | Meaning |
| --- | --- |
| Required value to complete | Nothing gives this required value: it is left out |
| Deduced value to review | A boolean or an error code deduced from the contract alone |
| Generic value to replace | A numbered identifier, such as `claimId-1` |

## See also

- [Team folder `.foundry/`](team-folder.md), to switch an algorithm off or set the threshold
- [Use your team's own values](../guides/team/use-team-values.md)
