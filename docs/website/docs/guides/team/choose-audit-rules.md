---
title: "Choose the audit rules of your team"
description: "Change the level of a rule, switch one off, or turn on the security rules for the Audit screen."
sidebar_position: 1
---

# Choose the audit rules of your team

Make the **Audit** screen follow the rules your team agreed on.

## Prerequisites

- Write access to the repository that holds your team's `.foundry/` folder.

## 1. Write the rules

Create `.foundry/rules/audit.yaml`. This one turns the security rules on and the naming rule off:

```yaml
version: 1
sets:
  - security
levels:
  audit.naming: disabled
```

A rule you do not name keeps its default level.

## 2. Run the audit

Open **Audit** and click **Run audit**. The ruleset shown is now the one of your team, such as `payments-team v1`.

## 3. Raise the version at each change

Raise `version` each time you change the file: every finding cites the ruleset that produced it.

## Troubleshooting

### The Audit screen refuses the rules

A rule, a set or a level is misspelt, or you set the level of a `security.*` rule without turning on the set
`security`. The message names the entry.

### The pipeline still uses the old rules

`foundry audit` always runs the built-in ruleset. Only the screen reads this file.

## Next steps

- [Audit rules](../../references/audit-rules.md): the full list
