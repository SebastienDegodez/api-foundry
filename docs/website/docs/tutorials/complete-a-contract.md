---
title: "Complete an existing contract"
description: "Compare a contract with the traffic of its service, decide who is right for each gap, and get the updated contract."
sidebar_position: 4
---

# Complete an existing contract

In this tutorial, the plant-care service has a contract, but the service moved on without it. You compare the two,
decide who is right, and download the updated contract.

> **Before you start**
>
> - [A contract from the traffic](contract-from-traffic.md): you have seen how the traffic reaches API Foundry.

## 1. Start the service and its traffic

From the root of the repository:

```sh
bash samples/docker-compose/walkthroughs/3-complete-a-contract/play.sh
```

Press **Enter** at each pause until the script has replayed the traffic. This time the service is called
`greenhouse-api`, like the contract in Microcks, so API Foundry binds the two by name.

The contract knows three statuses (`seedling`, `growing`, `ready`) and says that every plant has a species.

## 2. See the gaps

Sign in to http://localhost:8084 as `nadia`, password `nadia-password`, and open **Contract vs traffic**.

You see two kinds of gaps:

| Gap | Kind |
| --- | --- |
| The field `moisture` is not declared | Signal |
| The 404 response is not declared | Signal |
| `status` holds `flowering`, outside the enumeration | To decide |
| `species` is null for the fern | To decide |

In **Contract coverage**, you also see that `POST /plants/{plantId}/waterings` is called but not in the contract.

## 3. Decide who is right

Open the gap on `species`. Every plant should have one: the service is wrong. Under **Who is right?**, choose **The
implementation looks wrong**, then click **Propose the Microcks test**. Your decision appears with your name, and a link
to run the Microcks test of `GET /plants/{id}`.

## 4. Get the updated contract

Open the gap on `status`. Plants do flower: the contract is late. Choose **The contract is outdated**, then click
**Create PR on git**. Your decision is kept, and you see the change, and nothing else:

```yaml
enum: [seedling, growing, ready, flowering]
```

Every check passed. The sample simulates no Git forge, so click **Download fixed contract**.

🎉 The contract is up to date. Only the gap you settled in favour of the service changed the contract.

## Next steps

- [Discover Arazzo workflows](arazzo-workflows.md), the last tutorial.
- [When the contract and the traffic disagree](../explanations/contract-and-traffic.md), to understand why API Foundry
  asks you instead of choosing.
