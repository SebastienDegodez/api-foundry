# Team audit rules

Each team space settles how its contracts are audited (E1.18, FR-118): the level of every rule (error, warning or disabled), and whether the rules inspired by the OWASP API Security Top 10 run. The same contract can then be an error for one team and a warning for another; a rule turned off gives no finding, and the audit says how many rules it did not run. The team writes its choices in its own folder, so they are reviewed like any other change of `.foundry/`; Foundry only reads them.

Contexts: [Contract governance](../contract.md) (the ruleset and the rules), [Team context](../teamcontext.md) (the choices in the team folder). Tactical design: [contract.md](../../../architecture/contract.md) § Rules and ruleset, [teamcontext.md](../../../architecture/teamcontext.md). Builds on: [Contract audit](../contract-audit/README.md). PRD: E1.18, FR-118, E1.9, E1.21, §11 Isolation, §19 (Audit des contrats, zones 1 and 3; Contexte, zone 2).

```mermaid
timeline
  title Team audit rules
  section File
    .foundry/rules/audit.yaml : version, sets, levels, written by the team
  section Query
    ITeamSpaceAuditRules : Team context, published to Contract governance
    ListAuditRules : the rules of the team ruleset
  section Command
    AuditContracts : audits with the team ruleset
  section Read Model
    AuditOverview : zone 1 of Audit, the ruleset and the rules turned off
    AuditRuleList : zone 2 of Context, each rule with its level
```

## Choose the audit rules of a team space

Trigger: a member of the team commits `.foundry/rules/audit.yaml` in the team's repository. Foundry reads it again at each audit; nothing is cached.

```yaml
version: 3          # the ruleset is « payments-team v3 »
sets:
  - security        # the ten rules inspired by the OWASP API Top 10
levels:
  audit.error-responses: error
  audit.naming: disabled
```

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ITeamSpaceAuditRules` (`Foundry.Application.TeamSpace.Published`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Gateway | `ITeamAuditRulesGateway` | `.foundry/rules/audit.yaml` of the team space |
| Outcome | Read Model | `AuditRuleChoices` (optional) | `Version: whole number from 1` (1 when absent), `Sets: list of text`, `Levels: rule → text` |

Rules:

- No file: no choices, and the team audits with the built-in ruleset `foundry v1`.
- With a file, the ruleset is the team's own, `<team space> v<version>`: the team raises the version when it changes its choices, so a finding always cites the ruleset that produced it.
- The group `foundry` (`audit.references`, `audit.error-responses`, `audit.expected-errors`, `audit.examples`, `audit.naming`) is always on. The group `security` runs only when `sets` names it.
- A rule the file does not name keeps its default level.

Refusals (none changes state or raises an event):

- `AuditRulesNotReadable`: the file is empty, not YAML, not of that shape, or its real path leaves the team folder. HTTP 422.
- `AuditRulesInvalid`: a set, a rule or a level Foundry does not know (`audit.nameing`), or a level for a rule of a set the file does not turn on (it would do nothing); the message names the entry. HTTP 422 for the audit and the list of rules: a typo never silently audits with other rules. The list of audits never reads the file, so a typo never hides the audits already made.

## Audit with the team ruleset

Trigger: the person clicks « Run audit » (zone 1 of the Quality screen), as in [Contract audit](../contract-audit/README.md#audit-the-contracts-of-a-team-space).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AuditContracts` | `TeamSpaceId: TeamSpaceId` |
| Reads | Query | `ITeamSpaceAuditRules` | as above, through `IAuditRuleChoices` |
| State change | Domain Event | `ContractAudited` (one per contract) | `Report: AuditReport` — `Ruleset: AuditedRuleset` (`Identity: RuleIdentity`, `Disabled: DisabledRules`), `Findings` |
| Outcome | Read Model | `AuditOverview` | `Ruleset: text` (`payments-team v3`, the latest audit's), `DisabledRules: list of text` (`audit.naming v1`), `Contracts` (each with its `Ruleset`), `Unreached`, `Unreadable: list of text` (the keys of the contracts left out) |

Rules:

- The overview names the ruleset the latest audit ran and the rules disabled in it, as recorded with the audits, and each audited contract names its own ruleset: after the team changes its file (v2 → v3), the list still says v2 until the next audit, like the findings and the SARIF report it shows. Without any audit, zone 1 shows the ruleset the file chooses now.
- Each rule runs at the level the team set: `audit.error-responses v1` is an error for `payments-team` and a warning for `claims-team` on the same contract (FR-118).
- A disabled rule observes nothing: it gives no finding, and the overview lists it under `DisabledRules`. Zone 1 shows « 1 rule disabled », the rules named in its tooltip.
- A security finding cites its OWASP category as its first argument (« Authentication missing (API2:2023) »), and the SARIF report carries it as the result property `owaspCategory`; the run lists the disabled rules as the driver property `disabledRules`.
- A contract that cannot be read, or whose origin is not one Foundry knows, is left out of the audit, logged as a warning with its key (control characters escaped) and why — the refusal's reason (`DUPLICATE_KEY`) or the failure's class, never what the parser quoted of its content —, and named in `Unreadable`; zone 2 says so in the person's language. The other contracts are audited.

## Audit with the team ruleset in a pipeline

Trigger: a pipeline runs `foundry audit --contract order-api.yaml --team-space payments-team`, so that a security error stops the merge as the Quality screen shows it.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `AuditContract` | `Origin: ContractOrigin`, `Content: text` |
| Reads | Query | `ITeamSpaceAuditRules` | the `.foundry/rules/audit.yaml` of the folder given, through `IAuditRuleChoices` |
| Outcome | Read Model | `ContractAudit` | `Report: AuditReport`, printed and written as SARIF |

Rules:

- The folder is named after its team space, as for `foundry generate`. Without the option, or when the team wrote no rules, the ruleset is `foundry v1`; the output always names the ruleset.
- A blank path, or a folder without `.foundry/`, is a usage error, exit `64`: a mistyped path or an unset variable never leaves the pipeline green under other rules.
- `AuditRulesNotReadable` and `AuditRulesInvalid` exit `1` with the message naming the entry; nothing is audited and no report is written.

## List the rules of the team ruleset

Trigger: the person opens the Context screen (zone 2, Algorithms).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListAuditRules` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `AuditRuleList` | `Ruleset: text`, `Rules: list of AuditRuleRow` (`Rule`, `Version`, `Family`, `Setting`: error, warning or disabled, `Category`: `API2:2023` or empty), in ruleset order |

The entry point writes each rule in the person's language: what it checks, its category, its version and its level.

Observed: the ruleset and each rule's setting, on the Context screen and in each SARIF report.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Choose the audit rules of a team space | #85 AC-01, AC-02, AC-03 |
| Audit with the team ruleset | #85 AC-01 (FR-118), AC-02 (API2:2023), AC-03 (disabled rule counted, the ruleset of the audits shown after a change of the rules); the unreadable contracts listed (follow-up of #25); the level of `audit.expected-errors` set by the team, #616 AC-05 |
| Audit with the team ruleset in a pipeline | #964 |
| List the rules of the team ruleset | #85 AC-02 (the ten categories; zone 2 of the Context mock-up) |
