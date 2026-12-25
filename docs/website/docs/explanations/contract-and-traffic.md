---
title: "When the contract and the traffic disagree"
description: "Why API Foundry compares contracts with observed traffic, and why it never picks the winner."
sidebar_position: 2
---

# When the contract and the traffic disagree

A contract says what an API promises. The traffic shows what it does. With time the two drift apart, and nobody
notices: the mocks still answer, the tests still pass, and a consumer breaks.

![The coverage of a contract by its traffic: an operation called but not declared, a parameter not documented, an operation nobody called](../../../readme/traffic.png)

## A gap does not say who is wrong

Take a plant whose status is `flowering`, a value the contract does not list. Two stories fit:

- the service gained a status, and the contract is late;
- the service has a bug, and the contract is right.

The bytes are the same in both. Only the team knows which one is true, so API Foundry shows the gap with its evidence
and asks: who is right?

```mermaid
flowchart LR
  G[Gap] --> Q{Who is right?}
  Q -->|the contract is outdated| C[A minimal change of the contract]
  Q -->|the implementation looks wrong| T[A Microcks test to run]
```

If it always sided with the traffic, every bug would end up in the contract. If it always sided with the contract, the
comparison would be useless.

## Not every gap deserves a decision

A value outside its enumeration breaks the promise of the contract: it calls for a decision. An extra field breaks
nothing: it is a signal. Each team can change that, because an expected gap that keeps coming back ends up hiding the
others.

## An unknown service stays unknown

When a service has no name API Foundry recognises, it could guess its contract from its paths. Several contracts can
share the same paths, and a wrong guess would produce wrong gaps. The service is listed as unmatched until a person
binds it.

## Traffic is a sample, not a record

API Foundry keeps the traffic for a few days, to compare and to propose. It is made for test environments, never for
production. A contract built from traffic keeps the structure of the calls, not their values.

## See also

- [Complete an existing contract](../tutorials/complete-a-contract.md), to try it
- [Send traffic from an OpenTelemetry Collector](../guides/traffic/send-traffic.md)
- [Team folder `.foundry/`](../references/team-folder.md): the key `divergences`
