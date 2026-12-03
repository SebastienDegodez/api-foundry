# Event model — Contract governance

Context: Contract governance (`contract`, Supporting). Tactical design: [docs/architecture/contract.md](../../architecture/contract.md).
Contract governance holds no aggregate: it audits the contracts Test design hands it and keeps the last audit of each, per team space (§11 Isolation).

The detailed behaviour lives in one folder per feature:

| Feature | Commands and queries of this context | Read Models | PRD |
| --- | --- | --- | --- |
| [Contract audit](contract-audit/README.md) | `AuditContracts` (Command, event `ContractAudited`), `ListContractAudits`, `RetrieveContractAudit`, `AuditContract` (Queries) | `AuditOverview`, `ContractAudited`, SARIF report | E1.9, E1.19 |
| [Team audit rules](team-audit-rules/README.md) | `AuditContracts` and `ListContractAudits` with the team ruleset, `ListAuditRules` (Query) | `AuditOverview` (ruleset, disabled rules, unreadable contracts), `AuditRuleList` | E1.18, FR-118 |

Refusals: `ContractAuditNotFound`, `ContractNotReadable`, `AuditRulesInvalid`, `AuditRulesNotReadable`; none changes state or raises an event.
