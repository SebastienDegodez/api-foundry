---
title: "Audit a contract in a pipeline"
description: "Fail a build on a contract error and send the findings to your code review tool as SARIF."
sidebar_position: 2
---

# Audit a contract in a pipeline

Stop a contract with errors before it is merged, and show the findings in the code review.

## Prerequisites

- The `foundry` binary in the `PATH`. To build it: `dotnet publish src/Foundry.Cli -c Release -r linux-x64`.
- An OpenAPI 3.x contract in your repository.

## 1. Run the audit

```console
$ foundry audit --contract orders.yaml --sarif orders.sarif
Orders API 1.0, ruleset foundry v1
error audit.references v1 GET /orders:10: Unresolved reference #/components/schemas/Order
error audit.error-responses v1 GET /orders:5: No 4xx response declared
warning audit.examples v1 GET /orders:5: Missing examples
3 findings: 2 errors, 1 warnings
Written: orders.sarif
```

Each line gives the level, the rule and its version, the operation and its line in the file.

The command exits with `2` when a finding is an error, which fails the step. Warnings alone exit with `0`.

## 2. Publish the findings

Upload `orders.sarif` to your code review tool, even when the audit fails. On GitHub Actions:

```yaml
permissions:
  contents: read
  security-events: write

steps:
  # checkout and installation of foundry
  - run: foundry audit --contract orders.yaml --sarif orders.sarif
  - uses: github/codeql-action/upload-sarif@<commit> # pin the release you trust
    if: always()
    with:
      sarif_file: orders.sarif
```

## 3. Choose the rules of your team

The command line always runs the built-in ruleset, `foundry v1`. The **Audit** screen follows the rules of your team
space, written in `.foundry/rules/audit.yaml`:

```yaml
version: 1
sets:
  - security
levels:
  audit.naming: disabled
```

Raise `version` each time you change the file: every finding cites the ruleset that produced it.

## Troubleshooting

### The screen and the pipeline do not find the same things

Your team has its own `.foundry/rules/audit.yaml`. The screen reads it, the command line does not.

### The Audit screen refuses the rules

A rule, a set or a level is misspelt, or you set the level of a `security.*` rule without turning on the set
`security`. The message names the entry.

## Next steps

- [Audit rules](../reference/audit-rules.md): the full list
