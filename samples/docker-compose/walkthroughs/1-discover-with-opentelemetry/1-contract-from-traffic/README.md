# 1.1 · A contract from the traffic

Greenhouse Lab, a plant-care service, runs without any contract. It is plugged into OpenTelemetry: from its traces,
Foundry proposes the OpenAPI contract its traffic implies. Only the structure is kept, never a value.

```bash
bash samples/docker-compose/walkthroughs/1-discover-with-opentelemetry/1-contract-from-traffic/play.sh
```

## 1. Start the stack

The script starts Foundry, Keycloak and Microcks, then restarts Foundry's API: no traffic kept yet.

## 2. Start a service without a contract

Greenhouse starts under the name `greenhouse-lab`. No contract bears that name. Its traces go to an
[OpenTelemetry Collector](../../../otel-collector/config.yaml), which exports them to Foundry.

## 3. Send it some calls

[traffic.sh](../../../greenhouse/traffic.sh) plays the same session each time: list the plants, read some, plant a
chive, water two plants, ask for a plant that does not exist (404).

## 4. Name the paths

Sign in as `nadia` (password `nadia-password`) and open **Settings** › **Sources**. In **Path patterns**, click **Confirm** on each of
the three patterns, or **Correct** one. Only a confirmed pattern becomes an operation of the contract.

## 5. Preview the contract

Open **Examples** and choose **Contract from traffic**. In the list **Flow**, choose `greenhouse-lab`, then click
**Preview changes**. You see four operations with their parameters and schemas, and every check passed.
**Download OpenAPI** gives the file.

## 6. Decide

Open **Overview**. Under **Proposed contracts**, the contract of `greenhouse-lab` waits for you: **Read** it, then
**Accept** or **Reject** it.

## In the page

**Tutorial** › **Build a contract from the traffic** shows the same path.
