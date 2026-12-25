---
title: "Use your team's own values"
description: "Put business values in a dictionary so that the examples look like your domain."
sidebar_position: 2
---

# Use your team's own values

Replace generated values with values your team recognises: policy numbers, product names, branch codes.

## Prerequisites

- A `.foundry/config.yaml` with a `seed` ([Generate examples in a pipeline](../automation/generate-in-a-pipeline.md)).
- Fictitious values: a dictionary is committed and its values reach the mocks.

## 1. Write the dictionary

Create a file in `.foundry/dictionaries/`. One file targets one field of the contracts. In CSV, the first line is the
name of the field:

```csv
policyId
POL-7001
POL-7002
```

The same in YAML:

```yaml
policyId:
  - POL-7001
  - POL-7002
```

## 2. Generate again

```sh
foundry generate --contract claims-api-1.0.yaml
```

Every `policyId` the contract leaves open now takes a value of the dictionary. On the **Review** screen, those values
cite the file they come from.

## 3. Share it

Commit the file and open a pull request, as for any other change. The next generation reads the new version.

## Troubleshooting

### A field keeps its old value

The contract gives that field an `example` or an `enum`, or a Gherkin scenario sets it. Both win over a
dictionary: see [Where a value comes from](../../explanations/where-a-value-comes-from.md).

### The review says that a dictionary is not used

No field of the contract bears the name on the first line. Check its spelling.

## Next steps

- [Team folder `.foundry/`](../../references/team-folder.md): everything a team can configure
