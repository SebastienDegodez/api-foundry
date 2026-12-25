---
title: "Getting started"
description: "Run API Foundry on your laptop, sign in and audit a first contract in minutes."
sidebar_position: 1
---

# Getting started

In this tutorial, you run API Foundry on your laptop, visit it, and let it read a first contract.

> **Before you start**
>
> - **Docker**, running;
> - **Git**, **curl** and **jq**.

## 1. Start the sample

Clone the repository:

```sh
git clone https://github.com/SebastienDegodez/api-foundry.git
cd api-foundry
```

Start API Foundry, with Keycloak for the sign-in and Microcks for the contracts:

```sh
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml up -d --build --wait
```

The first build takes a few minutes. ☕ The command returns when everything answers.

## 2. Sign in

Open http://localhost:8084. The sign-in page appears. Enter `karim`, password `karim-password`.

You land on the **Overview** of `claims-team`, the team of Karim. The menu on the left follows the work of a team:

| Group | What you do there |
| --- | --- |
| **Portal** | Browse the APIs of the company |
| **Build** | Generate examples, review them, build workflows |
| **Check** | Compare contracts with the traffic, audit them |
| **Configure** | Connect sources, share the team's values and settings |

![The overview of claims-team: nothing waits for a decision yet, seven contracts come from Microcks](images/start-overview.png)

## 3. Audit a first contract

The sample already imported a few contracts into Microcks. One of them, Claims API, describes how to declare, read and
close an insurance claim. Let's see what API Foundry thinks of it.

1. Open **Audit**.
2. Click **Run audit**.
3. On the line of Claims API, click **Open**.

![The Audit screen: seven contracts, with no error and three warnings for Claims API](images/start-audit.png)

You see no error, but three warnings:

- closing a claim can fail with a 400 or a 404, and the contract declares neither;
- no operation has an example.

Under each finding, API Foundry says why it matters and names the rule that found it. It changed nothing: it proposes,
you decide.

> 💡 **Lost in the page?** Click **Tutorial** in the top bar: a guided visit points at each part of the screen.

🎉 API Foundry runs, and you know the first gap to fill: Claims API has no example. That is the next tutorial.

## Next steps

- [Examples from a feature](examples-from-a-feature.md): give Claims API its examples.
- [Main concepts](../overview/main-concepts.md), to put words on what you saw.

## Stop the sample

Keep it running for the next tutorials. To stop it and forget its data:

```sh
docker compose -p foundry-sample -f samples/docker-compose/compose.yaml --profile demo --profile insurance down -v
```
