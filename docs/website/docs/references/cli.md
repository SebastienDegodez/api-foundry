---
title: "Command line"
description: "The commands of foundry, the settings they share and their exit codes."
sidebar_position: 1
---

# Command line

`foundry <command> --help` prints every option. This page gives the commands, what they share and their exit codes.

## Commands that run alone

They read files, or an API imported in Microcks, and need no API Foundry server.

| Command | What it does |
| --- | --- |
| `foundry generate` | Generates the examples of a contract and checks them |
| `foundry audit` | Audits a contract with the built-in ruleset, and writes a SARIF 2.1.0 report with `--sarif` |

`--contract` takes a file path, or `microcks:<API name>:<version>`.

## Commands that call a server

| Command | What it does |
| --- | --- |
| `foundry review` | Lists, accepts, corrects, rejects, approves, previews or downloads a proposal |
| `foundry pr` | Opens the pull request of a proposal |
| `foundry traffic` | Imports a HAR file into the traffic of the team space |
| `foundry divergences` | Lists the gaps between the contracts and their traffic |
| `foundry workflows` | Builds Arazzo workflows from the traffic, or completes the examples of an Arazzo document |
| `foundry correction` | Previews the corrected version of an audited contract; `--open` opens its pull request |
| `foundry apis` | Lists the APIs of the catalogue |
| `foundry call` | Calls an operation on its mock, or on its test environment with `--target recette` |
| `foundry client generate` | Generates the typed .NET client of an API |
| `foundry migrate` | Lists the lines of your code a breaking change touches; `--apply` writes the fixes |

| Setting | Option | Variable |
| --- | --- | --- |
| Address of the server | `--foundry-url` | `FOUNDRY_URL` |
| Your bearer token, sent over HTTPS only (except to the local machine) | none | `FOUNDRY_TOKEN` |
| Team space | `--team-space-id` | `FOUNDRY_TEAM_SPACE` |

## Options of `foundry generate`

| Option | Meaning | Default |
| --- | --- | --- |
| `--team-space` | The folder holding `.foundry/`, named with lower-case letters, digits and `-` | current directory |
| `--technique` | A technique to run: `nominal`, `declared-error`, `boundary-values`, `equivalence-partitions` | the standard ones |
| `--output-directory` | Where the files are written | current directory |
| `--out` | `files`, or `zip` for one archive | `files` |
| `--merge-into` | The examples file the new examples are added to; not with `--out zip` | none |
| `--report-json` | Where to write the report for a machine; `--report-schema` prints its schema | none |

## Exit codes

| Code | Meaning |
| --- | --- |
| `0` | Success: no check failed |
| `1` | The command could not run: file, contract, Microcks or server |
| `2` | `generate`, `workflows`, `correction`, `pr`: a check failed. `audit`: a finding is an error. `divergences`: there is a gap |
| `3` | `generate --merge-into`: nothing new to add |
| `64` | The command line is not valid |
| `130` | Interrupted |

`foundry call` has its own codes:

| Code | Meaning |
| --- | --- |
| `0` | Success |
| `1` | The call was not sent |
| `2` | A 4xx error the contract declares |
| `3` | An answer the contract does not declare, any 5xx, or no answer |

No code ever says whether an implementation conforms to its contract: testing it is the work of Microcks.

## See also

- [Generate examples in a pipeline](../guides/automation/generate-in-a-pipeline.md)
- [Audit a contract in a pipeline](../guides/automation/audit-a-contract.md)
- [Why a person always decides](../explanations/why-a-person-decides.md)
