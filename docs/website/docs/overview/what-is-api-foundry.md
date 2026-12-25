---
title: "What is API Foundry?"
description: "The problem API Foundry solves, what it does for each role, and its place beside Microcks."
sidebar_position: 1
---

# What is API Foundry?

Microcks turns the examples of an API into mocks and tests. Somebody still has to write those examples. By hand it is
slow, rarely complete, and out of date as soon as the contract or the service changes.

API Foundry **makes them for you** from what you already have, tells you where each value comes from, and waits for
your decision.

![The overview of a team: what waits for a decision, the contracts, and the gaps between contracts and traffic](../../../readme/overview.png)

## How it works

```mermaid
flowchart LR
  C[OpenAPI contracts] --> F
  G[Gherkin scenarios] --> F
  T[Non-production traffic] --> F
  F[API Foundry<br/>proposes] --> R{You decide}
  R -->|pull request or ZIP| M[(Microcks<br/>mocks and tests)]
```

## Who is it for?

**API owners**

- Get the contract of a service nobody documented, from its traffic.
- See where a contract and the real service disagree, and settle who is right.
- Audit contracts with explained rules, and get a minimal correction.

**Developers**

- Start against realistic mocks, without writing an example.
- Keep examples up to date from the pipeline, with `foundry generate`.

**Testers and business analysts**

- Turn the Gherkin scenarios you already write into examples of the API.
- Cover limits, error cases and states with named test techniques.
- Put your own business values in a dictionary.

## What it is not

- **Not a replacement for Microcks.** API Foundry prepares the data, Microcks serves the mocks and tests the services.
- **Not an AI that writes your contracts.** Versioned algorithms make the proposals. AI is optional and off by default.
- **Not a production tool.** It observes test environments only.

## Next steps

- [Main concepts](main-concepts.md)
- [Getting started](../tutorials/getting-started.md): run it on your laptop
