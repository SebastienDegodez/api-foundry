# Contract audit

A contract owner audits the contracts of her team space with deterministic, versioned rules: each finding names its rule and version, the place it points to, and why it is a problem (E1.9); the findings of one contract export as a SARIF 2.1.0 report a code review tool reads (E1.19). The audit reads contracts only: it never changes a contract nor writes to Microcks or a forge.

Contexts: [Contract governance](../contract.md) (the audit), [Test design](../design.md) (the contracts of a team space), [Team context](../teamcontext.md) (the team's contract files). Tactical design: [contract.md](../../../architecture/contract.md). PRD: E1.9, E1.19, E1.6, §11 Isolation, §19 (Audit des contrats, zones 1 to 3).

```mermaid
timeline
  title Contract audit
  section Command
    AuditContracts : Contract governance, for the caller's team space
    AuditContract : Query, one contract text, the CLI
  section Event
    ContractAudited : one per contract, the last one kept per contract key
  section Read Model
    AuditOverview : zone 2, the audited contracts and their counts
    ContractAudited : zone 3, the findings of one contract
    SARIF report : the findings of one contract, for code review tools
```

## Collect the contracts of a team space

Trigger: Contract governance asks Test design for the contracts it may audit. A read of Microcks and of the team's repository, through Test design's open host service.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `IDesignTeamContracts` (`Foundry.Application.Design.Published`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Query | `ITeamSpaceContracts` (`Foundry.Application.TeamSpace.Published`) | `TeamSpaceId` → optional `DeclaredContractFiles`: `Repository: RepositoryName`, `Files: ContractFilePattern` (the first launch's choice) |
| Outcome | Read Model | `TeamContracts` | `Contracts: list of TeamContract` (`Source: microcks or git`, `Artifact: text`, `Content: text`), `Unreached: list of text` (the sources that did not answer: `microcks`, `git`), `Repository: optional RepositoryName` (the repository its git contracts were read from; none when none was read or git did not answer) |

Rules:

- Microcks: every REST API Microcks imported, its main contract as Microcks holds it (the [Microcks contracts](../microcks-contracts/README.md) gateway); the artifact is the name Microcks gives the contract.
- Git: the files of the team's repository, on its branch `main`, that the team's contract pattern matches (the [first launch](../first-launch/README.md) choice), each read with the [repository contracts](../repository-contracts/README.md) gateway; the artifact is the file's path. A repository an administrator did not bind to the team space is never asked (`foundry.github.team-bindings`, deny by default, §11 Isolation): it reads as no git contract.
- A source that does not answer is listed in `Unreached`; the other source's contracts are still audited.
- Each contract carries the team spaces its API belongs to ([API ownership](../api-ownership/README.md)): the audit takes only the team's own; another team's audit is that team's alone, and an API without owner is audited for nobody.

## Audit the contracts of a team space

Trigger: the person clicks « Run audit » (zone 1).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AuditContracts` | `TeamSpaceId: TeamSpaceId` |
| Reads | Query | `ListTeamContracts` | as above |
| State change | Domain Event | `ContractAudited` (one per contract) | `Audit: ContractAudit` (`Contract: AuditedContract` — `Api: ApiIdentity`, `Origin: ContractOrigin` —, `Report: AuditReport` — `Ruleset: RuleIdentity`, `Findings: list of Finding`), `AuditedAt: time` |
| Outcome | Read Model | `AuditOverview` | `Ruleset: text` (`foundry v1`, or the team's own: [Team audit rules](../team-audit-rules/README.md)), `DisabledRules: list of text`, `Contracts: list of AuditSummary` (`Key`, `ApiName`, `ApiVersion`, `Source`, `Artifact`, `Errors: count`, `Warnings: count`, `Types: list of TypeTally`, `AuditedAt: time`), `Types: list of TypeTally` over every contract (`Type`, `Errors: count`, `Warnings: count`), `Unreached: list of text`, `Unreadable: list of text` |

Rules:

- Each contract is outlined by the `IContractOutlines` gateway, then audited by the ruleset `foundry v1`: `audit.references v1` (validity, error), `audit.error-responses v1` (error responses, error), `audit.expected-errors v1` (error responses, warning), `audit.examples v1` (examples, warning), `audit.naming v1` (naming, warning) ([contract.md](../../../architecture/contract.md) § Rules and ruleset).
- `audit.expected-errors v1` names each client error response an operation is expected to declare and does not, one finding per status at the operation, the status as its argument (« 404 expected, not declared »): `404` when its path names a parameter, `400` when its request body has a schema with constraints (required fields, a format, a pattern, an enumeration, a bound), `401` when a security requirement applies to it (its own, else the document's; an operation that writes its own `security: []` has none), `403` when that requirement names scopes. A status its responses declare, as is or as its range (`4XX`), is not found. No signal of the contract makes `409`, `422`, `429` or a `5xx` expected: none is looked for.
- A finding is a `RuleCitation` (rule, version, family, level) and an `Observation` (arguments, locations). Findings come in ruleset order, then in contract order.
- A finding has a `FindingType`, the one a person follows it by, which its rule's family gives: `security` for the security rules, `design` for the others. Tallies list the types in the order they are shown, security first, and leave out a type without finding.
- The same contract and the same ruleset give the same findings (deterministic, E1.9).
- Each source that answered replaces all its audits: a contract no longer there, or a repository the administrator no longer binds to the team space, leaves no audit to list or download. A source in `Unreached` keeps its last audits. The audits of git keep the repository they were read from, replaced or kept with them, and are shown only while it is still the team's declared repository and its owner admits the team (§11 Isolation). Audits are kept per team space (§11 Isolation), in a file of the directory every replica shares, so that they survive a restart and every replica shows the same ones (§11 Scalability).
- A contract that is not an OpenAPI 3.x document in YAML or JSON, writes a key twice in one mapping, or holds aliases that loop or expand beyond its text, is left out of the audit (`ContractNotReadable`, with its reason); so is a contract whose audit fails for any other reason. Each one is logged as a warning with its key and listed in `Unreadable`, which zone 2 shows. A key written twice under `example` or `examples` is an example's value, not the contract's structure, and is not refused. The other contracts are audited.

## List the audited contracts

Trigger: the person opens the Quality screen (zone 2).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListContractAudits` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `AuditOverview` | as above, `Unreached` empty |

`AuditSummary` carries the part of each contract's source among the sources of its API (E2.4), `Role: primary | secondary | no-microcks-copy | (empty)`, computed by the application from the audits listed, by the API's name and version: when the same version of the API is both in Microcks and in git (a version only one source holds is its own primary source, whatever other version the other source holds), the team's repository is its primary source (the one Foundry changes, through a pull request) and the Microcks copy its secondary (« git · primary », « Microcks · secondary »); a copy alone is its own primary source (« Microcks · primary »), a file of git without a copy in Microcks says so (« git · no Microcks copy »), and a file the CLI was given plays no part (empty). PO default: until `.foundry/config.yaml` names the primary source, it is the team's repository. The fix is offered only for a contract with a finding Foundry can correct.

The person filters by type: the list keeps the contracts that have a finding of it, and the findings of the contract shown are those of that type. The filter is the screen's; it changes neither the audit nor its SARIF report. The list also holds [what the contracts lack for an agent](../contract-score/README.md#list-what-the-contracts-lack-for-an-agent) and the [divergences of the traffic](../field-divergences/README.md), each a type of its own, which the report leaves out: the screen says so beside it.

Observed: `Errors` and `Warnings` per contract, in all and by type; `AuditedAt`.

## Read the findings of a contract

Trigger: the person opens one contract of the list (zone 3).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveContractAudit` | `TeamSpaceId: TeamSpaceId`, `Contract: text` (its key) |
| Outcome | Read Model | `ContractAudited` | as above |

The entry point writes each finding in the person's language: the rule's message filled with its arguments (« Unresolved reference #/components/schemas/Adress »), the place (`POST /orders`, or « 3 operations ») and the level, under its type; the finding opened says why the rule matters, each of its places when there are several, and the rule with its version (« audit.references v1 »).

Refusals (none changes state or raises an event):

- `ReaderMayNotChange`: a person who only reads the team space asks for an audit, which replaces the audits everyone reads. HTTP 403 ([roles](../space-roles/README.md)).
- `ContractAuditNotFound`: no audit of that key in the caller's team space. HTTP 404.

Observed: every finding's rule, version, family, type, level, arguments, locations.

## Export the findings as SARIF

Trigger: the person downloads the report of the contract shown (zone 3), or the CLI audits a contract (`foundry audit --contract order-api.yaml --sarif order-api.sarif`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveContractAudit` (web page), `AuditContract` (CLI: `Origin: ContractOrigin` — the file and its path, or the Microcks contract —, `Content: text`) | |
| Outcome | Read Model | SARIF 2.1.0 report | one run of the tool `API Foundry`; one `result` per finding (`ruleId`, `level`, `message`, one location per `Location`: the artifact and the line, the site as logical location); one rule per rule cited, with its version and explanation |

Rules:

- The report is valid against the SARIF 2.1.0 schema; a contract without defect gives a run with no result.
- The report is in English, whatever the person's language: it is an artefact (§11 Langues).
- `foundry audit` exits `2` when a finding is an error, `0` otherwise, `64` on a usage error, `1` when the contract cannot be read, with a message naming why: not OpenAPI 3.x, too large, aliases, a key written twice, or keys too long for the depth of its nesting.
- `foundry audit --team-space <folder>` audits with [the ruleset of that team](../team-audit-rules/README.md#audit-with-the-team-ruleset-in-a-pipeline); without it, with `foundry v1`.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Collect the contracts of a team space | #25 (zone 2 of the Audit mock-up, « contracts found in Microcks and in git ») |
| Audit the contracts of a team space | #25 AC-01, AC-02; the unreadable contracts listed and logged, #85; the expected errors a contract does not declare, #616 AC-01, AC-02, AC-03, AC-04 |
| List the audited contracts | #25 (zone 2); the findings by type and the filter, #1159 AC-01, AC-02 |
| Read the findings of a contract | #25 AC-01, AC-02 (zone 3); under their type, explained in place, #1159 AC-01, AC-03 |
| Export the findings as SARIF | #25 AC-03 (example 3, audit in CI); whole whatever the filter, #1159 AC-05 |
| List the audited contracts, after a restart or on another replica | #201 AC-01, AC-02 (audits) |
