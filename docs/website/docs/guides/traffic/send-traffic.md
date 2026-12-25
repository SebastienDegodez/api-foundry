---
title: "Send traffic from an OpenTelemetry Collector"
description: "Export the traces of a non-production environment to API Foundry and bind each service to its contract."
sidebar_position: 1
---

# Send traffic from an OpenTelemetry Collector

Let API Foundry observe a non-production environment, to compare its services with their contracts.

## Prerequisites

- An API Foundry server you can reach on port 4318 (HTTP) or 4317 (gRPC).
- The traffic token of your team space, issued by the administrator of the server.
- Services instrumented with OpenTelemetry, whose server spans carry `http.request.method`, `url.path` and
  `http.response.status_code`.
- A non-production environment: API Foundry is not made for production traffic.

## 1. Export the traces

Add an exporter to your Collector. The token names the team space that keeps the traffic:

```yaml
receivers:
  otlp:
    protocols:
      http:
        endpoint: 0.0.0.0:4318

processors:
  batch:
    send_batch_size: 2048
    send_batch_max_size: 2048

exporters:
  otlp_http/foundry:
    endpoint: https://foundry.example.com:4318
    headers:
      x-foundry-token: ${env:FOUNDRY_TEAM_TOKEN}

service:
  pipelines:
    traces:
      receivers: [otlp]
      processors: [batch]
      exporters: [otlp_http/foundry]
```

Mask sensitive data here, before it leaves. The **Sources** screen gives you this configuration with the address of
your server and the removal of the authorization header.

## 2. Send the bodies

API Foundry reads bodies from the span attributes `http.request.body.content` and `http.response.body.content`. If your
services write them elsewhere, name those attributes in `.foundry/config.yaml`:

```yaml
traffic:
  bodyAliases:
    response:
      - response_body
```

Without a body, a call is kept and counted, but it is incomplete.

## 3. Check the reception

Open **Sources**. The status goes from **Waiting for traffic** to **Receiving**.

## 4. Bind each service to its contract

A service named like its API is bound alone: `api-pastry` finds API Pastry. For any other, add a line to
`.foundry/mappings.yaml`:

```yaml
traffic:
  - service: orders-svc
    api: Order API
    version: "1.3"
```

## Troubleshooting

### The Collector gets a 401

The header `x-foundry-token` is missing, or its value is not a token the administrator issued.

### The Collector gets a 503

Your team space switched its reception off: `traffic.enabled: false` in `.foundry/config.yaml`.

### Calls arrive but reach no contract

Their service is listed as unmatched. Bind it (step 4). If it has no contract at all,
[build one from its traffic](../../tutorials/contract-from-traffic.md).

## Next steps

- [When the contract and the traffic disagree](../../explanations/contract-and-traffic.md)
