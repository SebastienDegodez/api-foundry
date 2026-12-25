---
title: "Where a value comes from"
description: "Why API Foundry ranks the sources of a value, and what the seed and the confidence score bring."
sidebar_position: 1
---

# Where a value comes from

An example is only as good as its values. `"string"` in every field is valid, and teaches nothing. API Foundry looks
for the most meaningful value it can find, and always tells you where it found it.

## An order, from the most to the least certain

For each field, the first source that has an answer wins:

```mermaid
flowchart LR
  A[Contract] --> B[Gherkin scenarios] --> C[Team dictionary] --> D[Team memory] --> E[Generators] --> F[AI, if allowed]
```

The contract comes first because it is what the teams agreed on. When it enumerates the kinds of a claim, a scenario
cannot invent another. The feature of [the claims tutorial](../tutorials/examples-from-a-feature.md) leaves the kind out
for that reason.

Then comes what people wrote: the scenarios of the team, its dictionaries, the values it corrected in past reviews.
Generators come after. They know what an IBAN or an email looks like, but not your business.

The AI is last, and off by default. It only fills a hole that nothing else could.

## Some values are left empty

Sometimes no source knows. API Foundry could write something plausible, but a reader would take it for a fact. It
leaves the value out and tells the reviewer. Only a few cases are deduced, because the contract leaves little doubt: a
boolean, an error code, a numbered identifier. Even those are marked for review.

## The same input gives the same output

Generated values look random, but they are drawn from the seed of the team. The same contract, the same dictionaries
and the same seed give the same files. A pull request therefore shows only what really changed, and a pipeline can run
every day without noise.

## A score, to know where to look

Each origin has a weight: high for the contract, low for the AI. The mean gives the confidence score of the example.
It does not say that an example is right. It says where to spend your attention first.

## See also

- [Algorithms and value origins](../references/algorithms-and-origins.md): the weights
- [Use your team's own values](../guides/team/use-team-values.md)
- [Why a person always decides](why-a-person-decides.md)
