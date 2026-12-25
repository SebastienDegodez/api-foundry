---
title: "Audit rules"
description: "The rules of the contract audit, their default level and the file that changes them."
sidebar_position: 3
---

# Audit rules

The audit reads a contract and never changes it. The same contract and the same ruleset give the same findings. Why
the rules only signal: [Why a person always decides](../explanations/why-a-person-decides.md).

## Built-in rules

Always on. Together they are the ruleset `foundry v1`.

| Rule | Level | Finds |
| --- | --- | --- |
| `audit.references` | error | A `$ref` to something the document does not declare |
| `audit.error-responses` | error | An operation without any 4xx response |
| `audit.expected-errors` | warning | A 400, 401, 403 or 404 the operation should declare, given its body, its security or its path |
| `audit.examples` | warning | Operations whose responses have no example |
| `audit.naming` | warning | The same words spelt differently, such as `orderId` and `order_id` |

## Security rules

Inspired by the OWASP API Security Top 10. Off until the team turns on the set `security`.

| Rule | Category | Level | Finds |
| --- | --- | --- | --- |
| `security.object-identifiers` | API1:2023 | warning | A numeric identifier in the path |
| `security.authentication` | API2:2023 | error | An operation no security scheme covers; `security: []` declares it public |
| `security.open-schemas` | API3:2023 | warning | A schema open to any property |
| `security.unbounded-inputs` | API4:2023 | warning | Strings and arrays without limit in a request |
| `security.forbidden-responses` | API5:2023 | warning | A secured operation without 403 |
| `security.rate-limits` | API6:2023 | warning | An operation that changes state without 429 |
| `security.url-inputs` | API7:2023 | warning | A request field that takes a URL |
| `security.transport` | API8:2023 | error | A server over plain HTTP, the local machine aside |
| `security.server-inventory` | API9:2023 | warning | A server without description |
| `security.remote-references` | API10:2023 | warning | A `$ref` fetched over plain HTTP |

## `.foundry/rules/audit.yaml`

```yaml
version: 3
sets:
  - security
levels:
  audit.error-responses: warning
  audit.naming: disabled
```

| Key | Values | Default |
| --- | --- | --- |
| `version` | A whole number from `1`; the ruleset is named `<team space> v<version>` | `1` |
| `sets` | `security` | none |
| `levels.<rule>` | `error`, `warning`, `disabled` | the level above |

An unknown name is refused, never ignored. The **Audit** screen applies this file; `foundry audit` always runs
`foundry v1`.

## See also

- [Audit a contract in a pipeline](../guides/automation/audit-a-contract.md)
- [Command line](cli.md)
