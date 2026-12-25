---
title: "Team folder .foundry/"
description: "The files a team keeps in .foundry/ and the keys of config.yaml."
sidebar_position: 2
---

# Team folder `.foundry/`

What a team tells API Foundry lives in one folder, versioned with its contracts. Why the team's values rank where they
do: [Where a value comes from](../explanations/where-a-value-comes-from.md).

## Files

| File | Holds |
| --- | --- |
| `config.yaml` | The settings of the team space (below) |
| `dictionaries/*.csv`, `*.yaml` | Business values, one field per file |
| `dictionaries/links.yaml` | The links between operations, when the contract declares none |
| `dictionaries/transitions.yaml` | The transitions allowed between the states of a resource |
| `memory/` | Values learned in review, added by pull request |
| `mappings.yaml` | Which service belongs to which API, and which scenario to which operation |
| `services.yaml` | The services the team runs |
| `subscriptions.yaml` | The APIs whose changes the team follows |
| `rules/audit.yaml` | The audit rules of the team ([Audit rules](audit-rules.md)) |
| `skills/` | Instructions for the optional AI |

## `config.yaml`

| Key | Values | Default |
| --- | --- | --- |
| `seed` | Any text; a generation needs one | none |
| `prLanguage` | `en`, `fr`: the language of the pull requests | `en` |
| `examples` | `complete`, or `required-only` for the required fields alone | `complete` |
| `disabledAlgorithms` | A list among `equivalence.partitions`, `boundary.values`, `state.transitions` | none |
| `confidenceThreshold` | From `0` to `1`, two decimals at most | `0.80` |
| `autoAccept` | `true` accepts alone the examples that reach the threshold; needs a written `confidenceThreshold` | off |
| `autoMerge` | `true` merges their pull request; needs `autoAccept` | off |
| `ai` | The AI provider, among those the administrator enabled | none |
| `repositories.github`, `repositories.azure-devops` | Lists of the repositories the team reads contracts from and opens pull requests on; the administrator must allow them too | none |
| `sources.primary` | `git`, `microcks`: the copy of a contract API Foundry may propose to change | `git` |
| `traffic.enabled` | `false` switches the reception off | on |
| `traffic.retentionDays` | From `1` to `30` | `7` |
| `traffic.bodyAliases.request`, `.response` | Lists of span attributes holding the bodies | none |
| `divergences` | How each kind of gap is treated (below) | below |

```yaml
seed: 4211
prLanguage: en
confidenceThreshold: 0.90
traffic:
  retentionDays: 7
```

### `divergences`

| Key | Values | Default |
| --- | --- | --- |
| `mode` | `alert-pr-on-demand`, `alert-and-pr`, `pr-only` | `alert-pr-on-demand` |
| `update` | `documented-only`, `add-new` | `documented-only` |
| `rules.<rule>` | `ignore`, `signal`, `require-decision` | `require-decision` for an error, `signal` otherwise |
| `apis` | A list of `api`, `version` and `mode`, for the APIs that differ | none |

The rules: `required-field-absent`, `value-outside-type`, `value-outside-enum` and `value-outside-bounds` are errors;
`status-not-declared`, `header-not-declared` and `field-not-declared` are not.

## `mappings.yaml`

```yaml
traffic:
  - service: orders-svc
    api: Order API
    version: "1.3"
gherkin:
  scenarios:
    - ref: features/pastry.feature#commander-une-patisserie
      operation: POST /orders
  steps:
    - pattern: "Claire commande un {name} taille {size}"
      operation: POST /orders
```

## `dictionaries/links.yaml`

```yaml
links:
  - operation: POST /orders
    target: POST /orders/{orderId}/payments
    parameters:
      orderId: $response.body#/id
```

## `dictionaries/transitions.yaml`

```yaml
transitions:
  - field: status
    from: PENDING
    to: PAID
```

## See also

- [Use your team's own values](../guides/team/use-team-values.md)
- [Send traffic from an OpenTelemetry Collector](../guides/traffic/send-traffic.md)
