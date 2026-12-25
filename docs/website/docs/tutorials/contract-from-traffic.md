---
title: "A contract from the traffic"
description: "Let API Foundry observe a service that has no contract, and get the OpenAPI document its traffic implies."
sidebar_position: 2
---

# A contract from the traffic

In this tutorial, you run a small plant-care service that nobody ever documented. API Foundry watches its traffic, and
you leave with its OpenAPI contract.

> **Before you start**
>
> - [Examples from a feature](examples-from-a-feature.md), steps 1 to 3: the sample is cloned and you know the sign-in.

## 1. Start the service and its traffic

From the root of the repository:

```console
$ bash samples/docker-compose/walkthroughs/2-contract-from-traffic/play.sh
```

The script does three things, and waits for **Enter** between steps:

1. it starts the stack, and restarts the API of Foundry so that no older traffic remains;
2. it starts the service under the name `greenhouse-lab`;
3. it plays a user: list the plants, read them, plant one, water two, ask for an unknown one.

The service sends its OpenTelemetry traces to a Collector, which passes them to API Foundry. The script tells you that
the flow `greenhouse-lab` is unmatched: no contract bears that name.

Leave the script open on that pause.

## 2. Confirm the paths

1. Open http://localhost:8084. Sign out if you are still `karim`, then sign in as `nadia`, password `nadia-password`.
2. Open **Sources**, then **Path patterns**.

API Foundry read calls to individual plants and proposes the pattern behind them: `/plants/{id}`. You also see
`/plants` and `/plants/{plantId}/waterings`.

Click **Confirm** on each one. Only a confirmed pattern becomes an operation of the contract.

## 3. Build the contract

1. Open **Generate** and choose **Contract from traffic**.
2. Under **Flow without contract**, choose `greenhouse-lab`.
3. Click **Preview changes**.

You see four operations, with their parameters and their schemas, and every check passed.

Click **Download OpenAPI**. Open the file: it describes the structure of the calls, and holds none of the values that
travelled.

## 4. Find it in the overview

Open **Overview**, then **Proposed contracts**. The contract of `greenhouse-lab` waits for the team: **Read** it, then
**Accept** it.

The service nobody documented has a contract its team agreed on.

## Next steps

- [Complete an existing contract](complete-a-contract.md): the same service, this time with a contract that lags behind.
- [Send traffic from an OpenTelemetry Collector](../how-to/send-traffic.md), to do this with your own services.
