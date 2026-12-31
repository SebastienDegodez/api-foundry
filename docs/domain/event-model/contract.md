# Event model — Contract governance

Context: Contract governance (`contract`, Supporting). Tactical design: [docs/architecture/contract.md](../../architecture/contract.md).
Contract governance holds no aggregate: it audits the contracts Test design hands it and keeps the last audit of each, per team space (§11 Isolation).

The detailed behaviour lives in one folder per feature:

| Feature | Commands and queries of this context | Read Models | PRD |
| --- | --- | --- | --- |
| [Contract audit](contract-audit/README.md) | `AuditContracts` (Command, event `ContractAudited`), `ListContractAudits`, `RetrieveContractAudit`, `AuditContract` (Queries) | `AuditOverview`, `ContractAudited`, SARIF report | E1.9, E1.19 |
| [Contract correction](contract-correction/README.md) | `CorrectContract` (Query of the open host service `Foundry.Application.ContractAudits.Published`) | `ContractCorrection` | E1.9, E1.15 |
| [Divergence follow-up](divergence-follow-up/README.md) | `UpdateContractToTraffic` (Query of the open host service `Foundry.Application.ContractAudits.Published`): the minimal patch that brings a contract judged outdated in line with its traffic, documented operations only or the new ones added | `ContractCorrection` | E2.10, E2.13, E1.15 |
| [API ownership](api-ownership/README.md) | `AuditContracts` audits only the team's own APIs; `CorrectContract` refuses another team's as an absent audit (`ContractAuditNotFound`) | `AuditOverview` | §11 Isolation, E1.9 |
| [Contract compatibility](contract-compatibility/README.md) | `IContractCompatibilities.Classify` and `IContractIdentities.Identify` (Published queries of `Foundry.Application.ContractAudits.Published`, for Catalogue) | `ContractCompatibility`, `IdentifiedContract` | E1.14, E1.12, FR-301 |
| [Flow binding](flow-binding/README.md) | `ListContractSources` (Query): the primary and secondary source of each API, the secondary compared by `diff.classifier v1`; `CorrectContract` refuses a secondary source (`ContractIsSecondarySource`); the part of each source follows `ITeamSpacePrimarySources` (Team context) | `ContractSourceList`, `AuditOverview` (`Role`) | E2.4, E1.14 |
| [Workflows from Gherkin scenarios](scenario-workflows/README.md) | `ProposeContractLinks` (Query of the open host service `Foundry.Application.ContractAudits`): the minimal patch that adds to the contract the links deduced from traffic | `ContractLinksProposal` | E3.7, E1.15 |
| [Pipeline generation](pipeline-generation/README.md) | `ListUndeclaredErrors` (Query of the open host service `Foundry.Application.ContractAudits`): the error responses a contract is expected to declare and does not, as `audit.expected-errors v1` finds them, reminded by `foundry generate` | `UndeclaredErrors` | E1.9, E1.2 |
| [API catalogue](api-catalogue/README.md) | `IImportedContractAudits.Audit` (Published query of `Foundry.Application.ContractAudits.Published`, for Catalogue's pass): the audit of the contract Microcks holds for an API with the ruleset of its owner, answered unchanged, audited (print, errors, warnings) or failed (reason code); writes nothing | `ImportedContractAudit` | FR-102, NFR-02 |
| [Operation page](operation-page/README.md) | `IContractGraphQl.Schema` (Published query, for the same pass): the types of a GraphQL schema text, their fields, arguments and meanings; none for a text Foundry cannot read. `IContractChannels.Channels` (Published query, for the same pass): the channels of an AsyncAPI contract text, their direction, messages, fields, headers and servers, whatever its version. `IContractOperations.Operations` (Published query of `Foundry.Application.ContractAudits.Published`, for Catalogue's pass): the operations of a contract text, the fields of their request, their type, format, unit (`x-unit`) and the rules of the contract; none for a text that is not an OpenAPI 3.x document; writes nothing | `ContractDescription` | FR-103 |
| [Team audit rules](team-audit-rules/README.md) | `AuditContracts` and `ListContractAudits` with the team ruleset, `ListAuditRules` (Query) | `AuditOverview` (ruleset, disabled rules, unreadable contracts), `AuditRuleList` | E1.18, FR-118 |

Refusals: `ContractAuditNotFound`, `ContractNotReadable`, `ContractNoLongerFound`, `MicrocksUnavailable`, `AuditRulesInvalid`, `AuditRulesNotReadable`, `ContractIsSecondarySource`; none changes state or raises an event.
