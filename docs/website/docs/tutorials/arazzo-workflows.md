---
title: "Discover Arazzo workflows"
description: "Turn the sessions of insurance advisors into an Arazzo workflow of five steps."
sidebar_position: 5
---

# Discover Arazzo workflows

In this tutorial, insurance advisors underwrite companies: they open a case, wait, validate the data, wait again, then
decide. Nobody wrote that journey down. You find it in the traffic, as an Arazzo workflow.

> **Before you start**
>
> - The sample runs: [Getting started](getting-started.md).

## 1. Start the service and its advisors

From the root of the repository:

```sh
bash samples/docker-compose/walkthroughs/4-insurance-arazzo/play.sh
```

Press **Enter** at each pause until the script has replayed the advisors: two rounds of five companies. All the calls
of one session carry the same `x-correlation-id` header.

## 2. Build the workflows

1. Open http://localhost:8084. Sign out if another tutorial left you signed in, then sign in as `karim`, password `karim-password`.
2. Open **Workflows**, then **Build from traffic**.
3. As the contract, give `samples/docker-compose/contracts/underwriting-cases-1.0.0.yaml`.
4. As the correlation header, type `x-correlation-id`. Untick **Fall back to trace_id when the header is missing**.
5. Click **Build the workflows from traffic**.

![Build from traffic: the contract is chosen, the correlation header typed, the fallback unticked](images/arazzo-build.png)

You see one workflow of five steps, followed by eight sessions, and a shorter variant followed by two: create, read,
decide. That variant is the company nobody knew, which needs no data review.

![The workflow found: five steps, the case identifier passed from one to the next, and the shorter variant](images/arazzo-workflow.png)

## 3. Read the result

Click **Preview**, then **Download .arazzo.yaml**, and open the file. Notice that:

- an advisor who asked « is it ready? » several times gives one step, not several;
- `caseId`, returned by the first step, feeds every later one.

🎉 You now have a description of a journey that existed only in the advisors' habits.

## Next steps

- Complete the file by hand: retries while a case is not ready and error paths do not come from the traffic, since only
  successful calls are read.
- [Command line](../references/cli.md), to build workflows with `foundry workflows`.
