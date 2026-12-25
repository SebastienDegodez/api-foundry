---
title: "Why a person always decides"
description: "Why API Foundry proposes and never imposes, what automation a team can allow, and where Microcks takes over."
sidebar_position: 3
---

# Why a person always decides

API Foundry could write straight into your repositories. It proposes instead, and waits.

## An example becomes a reference

Once in Microcks, an example is served to every consumer of the API, and tests are written against it. A wrong example
spreads. Reading it before it leaves costs a minute. Finding it later, in the code of another team, costs much more.

So everything leaves the same way: a proposal, a review, a difference to read, then a pull request or a ZIP. Each
decision keeps its author.

## Deterministic first

Named algorithms make the proposals: limits of a field, groups of equivalent values, transitions between states. They
are versioned, and they give the same result twice. When you ask « why this example? », there is an answer.

An AI cannot offer that. It is therefore optional, limited to the holes the algorithms leave, and its examples go to a
separate file marked for review.

## Trust can be given, explicitly

A team that reads the same good examples every week can let API Foundry accept those above a threshold, and even merge
their pull request. Both are off by default, written in the team's own configuration, and recorded. An example the AI
touched always waits for a person.

## Beside Microcks, never in its place

API Foundry prepares the data. Microcks serves the mocks and tests the implementations. This is why no exit code of
`foundry` tells you that a service conforms to its contract: that verdict belongs to Microcks.

## See also

- [Where a value comes from](where-a-value-comes-from.md)
- [Team folder `.foundry/`](../references/team-folder.md): `autoAccept`, `autoMerge`, `confidenceThreshold`
- [Command line](../references/cli.md)
