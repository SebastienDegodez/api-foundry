---
title: "Generate examples in a pipeline"
description: "Run foundry generate in CI, add only the new examples to your repository, and stop on a failed check."
sidebar_position: 1
---

# Generate examples in a pipeline

Keep the Microcks examples of an API up to date from your CI, without the web page.

## Prerequisites

- The `foundry` binary in the `PATH`. To build it: `dotnet publish src/Foundry.Cli -c Release -r linux-x64`.
- An OpenAPI 3.x contract in your repository.
- A folder named with lower-case letters, digits and `-` only, such as `payments-team`: its name is the one of the team
  space.

## 1. Give the generation a seed

Create `.foundry/config.yaml` in that folder:

```yaml
seed: 4211
```

The value is yours to choose. Commit it: the same contract and the same seed give the same examples.

## 2. Generate

```sh
foundry generate --contract order-api-1.3.yaml
```

You get:

```text
Order API 1.3
POST /orders : nominal, constraint-negative
1/1 operations with a nominal, 1/1 with an error
...
Written: /work/payments-team/examples/order-api-1.3.examples.yaml
Written: /work/payments-team/examples/order-api-1.3.metadata.yaml
```

The first file holds the examples. The second tells Microcks which example answers which request. Read the sections
**Values to complete or review** and **Dispatchers deduced, to review**: they list what needs your eye.

## 3. Add only what is new

When the API already has an examples file, merge into it:

```sh
foundry generate --contract order-api-1.3.yaml \
    --merge-into apis/order/order.examples.yaml
```

An example already in the file is never overwritten. Exit code `3` means there is nothing new.

## 4. Act on the exit code

```bash
code=0
foundry generate --contract order-api-1.3.yaml \
  --merge-into apis/order/order.examples.yaml || code=$?

case $code in
  0) echo "New examples: open a pull request" ;;
  3) echo "Nothing new" ;;
  *) exit "$code" ;;
esac
```

## Troubleshooting

### `seed missing in .foundry/config.yaml`

The command looks for `.foundry/` in the current directory. Run it from the folder that holds it, or name that folder
with `--team-space`.

### `the team space folder must be named after its team space`

The folder holding `.foundry/` has another kind of name, such as `My_Repo`. Put `.foundry/` in a folder with a valid
name and give it with `--team-space`.

### An error response has no example

Either the contract does not declare it (the report says « 404 expected, not declared »), or nothing in a request can
trigger it (« response 409 not generated »). Declare the first in the contract; write the second by hand.

## Next steps

- [Use your team's own values](../team/use-team-values.md)
- [Command line](../../references/cli.md): every option and exit code
