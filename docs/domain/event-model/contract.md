# Event model — Contract governance

Context: Contract governance (`contract`, Supporting). Tactical design: [docs/architecture/contract.md](../../architecture/contract.md).
Contract governance holds no aggregate: it audits the contracts Test design hands it and keeps the last audit of each, per team space (§11 Isolation).

The detailed behaviour lives in one folder per feature:

| Feature | Commands and queries of this context | Read Models | PRD |
| --- | --- | --- | --- |
| [Contract audit](contract-audit/README.md) | `AuditContracts` (Command, event `ContractAudited`), `ListContractAudits`, `RetrieveContractAudit`, `AuditContract` (Queries) | `AuditOverview`, `ContractAudited`, SARIF report | E1.9, E1.19 |
| [Contract correction](contract-correction/README.md) | `CorrectContract` (Query of the open host service `application.contract.api`) | `ContractCorrection` | E1.9, E1.15 |

Refusals: `ContractAuditNotFound`, `ContractNotReadable`, `ContractNoLongerFound`; none changes state or raises an event.
