---
title: "Examples from a feature"
description: "Start API Foundry on your laptop and turn a Gherkin feature into five reviewed examples for Microcks."
sidebar_position: 1
---

# Examples from a feature

In this tutorial, you start API Foundry on your laptop and turn the Gherkin scenarios of a claims team into five
examples of its API. At the end, you hold a ZIP that Microcks can import.

> **Before you start**
>
> - **Docker**, running;
> - **Git**, **curl** and **jq**.

## 1. Start the sample

Clone the repository and start the stack: API Foundry, Keycloak for the sign-in, and Microcks. The first build takes a
few minutes.

```console
$ git clone https://github.com/SebastienDegodez/api-foundry.git
$ cd api-foundry
$ docker compose -p foundry-sample -f samples/docker-compose/compose.yaml up -d --build --wait
```

Open http://localhost:8084. You see the sign-in page.

## 2. Look at what you start from

The contract, `samples/docker-compose/contracts/claims-api-1.0.yaml`, declares three operations: declare a claim, read
it, close it. It holds no example. The sample already imported it into Microcks.

The scenarios are in `samples/docker-compose/walkthroughs/1-examples-from-a-feature/claims.feature`. Open the file and
notice two things:

- a tag such as `@operation:POST_/claims` links each scenario to one operation of the contract;
- each row of an `Examples` table will become one example.

## 3. Generate the examples

1. Sign in as `karim`, password `karim-password`. Karim belongs to `claims-team`.
2. Open **Generate** and choose **Examples from a contract**.
3. Under **Contract**, choose Claims API, imported in Microcks.
4. Under **Scenarios**, drop `claims.feature`.
5. Click **Generate examples**.

The **Review** screen opens on your proposal.

## 4. Review them

You see five examples, one per row of the feature:

- `declarer-un-sinistre-1`, `declarer-un-sinistre-2` and `declarer-un-sinistre-3`;
- `consulter-un-sinistre-1`;
- `clore-un-sinistre-1`.

Select one. Each value says where it comes from: a cell of the Gherkin table, the contract, or a generator.

**Accept** each example. To see how a refusal works, **Reject** one instead and say why: it will not be delivered.

## 5. Take them away

Click **Preview**. API Foundry checks what is about to leave: the contract is valid, the examples are valid, the bodies
match the contract, no secret is inside.

Click **Approve**, then **Download ZIP**. The sample simulates no Git forge, so there is no pull request to open here.

You turned a feature the team already had into examples Microcks can serve.

## Next steps

- [A contract from the traffic](contract-from-traffic.md), the next tutorial, on the same sample.
- [Generate examples in a pipeline](../how-to/generate-in-a-pipeline.md), without the web page.
- [Where a value comes from](../explanation/where-a-value-comes-from.md), to understand what you read in the review.
- To replay this tutorial with a script that checks each step:
  `bash samples/docker-compose/walkthroughs/1-examples-from-a-feature/play.sh`.
- To stop the sample and forget its data:
  `docker compose -p foundry-sample -f samples/docker-compose/compose.yaml --profile demo --profile insurance down -v`.
