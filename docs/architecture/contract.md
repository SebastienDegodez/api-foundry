# Tactical design — Contract governance

Context: Contract governance (`contract`, Supporting). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/contract.md](../domain/event-model/contract.md), an index of the features (one folder each).

Contract governance judges the contracts a team space already has, without generating anything from them: it audits each contract with deterministic, versioned rules and explains every finding (E1.9), and exports the findings as a SARIF report a code review tool reads (E1.19). It reads contracts through Test design's open host service and never writes them: the corrected version of a contract (E1.9, E1.15) is a text it answers through its open host service `CorrectContract`, which Proposal and decision previews and opens as a pull request a person opens ([contract correction](../domain/event-model/contract-correction/README.md)). The team's rule levels (E1.18) and compatibility (E1.14) extend this context later.

It holds **no aggregate**: an audit is a pure function of a contract and a ruleset, with no invariant across successive audits. The last audit of each contract is kept so that the Audit screen lists it after a reload; that record is a value the store replaces, like a projection.

## Value objects

Immutable records, equal by value, validated in their constructor (CONTRIBUTING.md § Where code belongs). Package `domain.contract`.

| Value object | Holds | Rule it guards | PRD |
| --- | --- | --- | --- |
| `ContractOutline` | the `ApiIdentity` the contract names (`info.title`, `info.version`) and its `OutlineBody` | Built only by the `ContractOutlines` gateway, from the contract's text: the rules never see a parser type. | E1.9 |
| `OutlineBody` | the `OperationOutlines` and the `ContractTerms` | — | E1.9 |
| `OperationOutline` | the `Location` of one operation and its `DeclaredResponses` | — | E1.9 |
| `DeclaredResponse` | a response status as written (`201`, `4XX`, `default`) and its `ResponseBody`: none, without example, with example | A status is not blank. `4XX` and `400`…`499` are client errors; `default` is not. Only an `example` or `examples` of the response's media type counts as an example (what Microcks mocks with); an example inside the schema does not. | E1.9 |
| `ContractTerms` | the `ContractReferences` and the `PropertyNames` | — | E1.9 |
| `ContractReferences` | every `$ref` as written with its `Location`, and the JSON pointers the document declares | A local reference (`#/…`) resolves when the document declares its pointer; a reference to another file is not judged (it needs that file). | E1.9 |
| `PropertyName` | a parameter or property name as written (`orderId`) and the `Location` of its first use | Its words: split on case changes, `_` and `-`, lower-cased (`orderId` and `order_id` both read `order id`). Header parameters are not names of the API's vocabulary and are not collected. | E1.9 |
| `Location` | a `Site` (the operation or component it belongs to) and a `Line` | — | E1.9, E1.19 |
| `Site` | what a finding points to: an operation (`POST /orders`, its `OperationKey` text) or a component (`#/components/schemas/Payment`) | Not blank. | E1.9 |
| `Line` | the line of the contract's text where the thing is written, from 1: the operation's method, the `$ref`, the name | At least 1. | E1.19 |
| `Locations` | the `Location` values of one finding, a first-class collection | At least one. | E1.9, E1.19 |
| `RuleIdentity` | a rule's identifier and version, written `audit.references v1` | Identifier not blank, version from 1. A rule that changes its findings takes a new version (CONTRIBUTING.md § Naming). | E1.9 |
| `RuleDescriptor` | the `RuleIdentity` and the `RuleFamily` | — | E1.9 |
| `RuleFamily` | one of validity, error responses, examples, naming | The four families of E1.9. | E1.9 |
| `RuleLevel` | one of error, warning | The level a finding is reported at; SARIF's `error` and `warning`. | E1.9, E1.19 |
| `RuleCitation` | the `RuleDescriptor` and the `RuleLevel` of a finding | What a finding cites: rule, version, family, level. | E1.9 |
| `Observation` | the `FindingArguments` (the reference, the spellings…) and the `Locations` | What a rule saw; never text: the entry point picks the message of the rule and fills it with the arguments (E1.21). | E1.9 |
| `Finding` | the `RuleCitation` and the `Observation` | — | E1.9 |
| `Findings` | the findings of one audit, in ruleset order then contract order, a first-class collection | Counts its errors and warnings. Empty for a contract without defect. | E1.9, E1.19 |
| `AuditReport` | the `RuleIdentity` of the ruleset (`foundry v1`) and the `Findings` | — | E1.9, E1.19 |
| `AuditedContract` | the `ApiIdentity` audited and its `ContractOrigin` | Its key (`microcks:Order API-1.3.yaml`, `git:openapi.yaml`) names one contract of the team space. | E1.9 |
| `ContractOrigin` | the `SourceKind` (Microcks, git, or a file the CLI reads) and the artifact: the file name Microcks gives the contract, the path of the file in the repository, or the CLI's file relative to the working directory with `/` (a `file:` URI outside it) | The artifact is not blank; it is the `artifactLocation` of the SARIF report. | E1.1, E1.19 |
| `ContractAudit` | the `AuditedContract` and its `AuditReport` | — | E1.9 |
| `ContractAudited` | the `ContractAudit` and the time it ran | The fact the store keeps, the last one per contract key of a source that answered. | E1.9 |

## Rules and ruleset

`AuditRule` is the domain interface of a rule: its `RuleDescriptor`, its default `RuleLevel` and `observe(ContractOutline)` → `Observation` values. A rule is pure and deterministic: no clock, no I/O.

| Rule | Family | Default level | Finds | Arguments |
| --- | --- | --- | --- | --- |
| `audit.references v1` | validity | error | each local `$ref` whose pointer the document does not declare, at the operation that writes it | the reference |
| `audit.error-responses v1` | error responses | error | each operation that declares no client error response (`4XX`, `400`…`499`) | none |
| `audit.examples v1` | examples | warning | the operations whose responses have a body and none of them an example, one finding for all of them | none |
| `audit.naming v1` | naming | warning | each group of names that read the same words but are spelt differently (`orderId` / `order_id`), at the first use of each spelling | the spellings, joined by ` / ` |

`Ruleset` is the domain service that runs its rules in order over a `ContractOutline` and answers the `AuditReport`. The built-in ruleset is `foundry v1`, holding the four rules above at their default levels. Team rule levels (`.foundry/rules/`, error, warning or disabled, E1.18) will build a team's ruleset from the same rules; the rules stay unchanged.

## Corrections

The corrected version of a contract (E1.9) is a minimal patch (E1.15): the domain decides what to change for each finding, from the contract's outline as it is now; the `ContractEditor` gateway applies those edits to the original text without re-serialising it. Package `domain.contract`.

| Type | Kind | Holds | Rule it guards | PRD |
| --- | --- | --- | --- | --- |
| `ContractCorrector` | Domain service | the outline of the contract as it is now | For each finding of an audit, in order, a `FindingCorrection`. `audit.references v1`: the reference must still be written at that line, else `CONTRACT_CHANGED`; it becomes the one component of the same kind closest to it, at most two letters away (`SpellingDistance`), else `NO_CLOSE_COMPONENT`. `audit.error-responses v1`: the operation must still be at that line without client error response, else `CONTRACT_CHANGED`; it gains the response `400` « Bad request ». Any other rule: `RULE_NOT_CORRECTED` (examples come from a generation; a rename changes the contract for its consumers, E1.14). Pure, deterministic. | E1.9, E1.15 |
| `ContractEdit` | Value object (sealed: `ReferenceReplacement`, `ResponseAddition`) | what one correction changes: the `Reference` written and the pointer it becomes; or the `Location` of an operation and the `AddedResponse` (status, description) | An edit names the place the audit saw (the line), never a text offset: the editor finds it in the text. | E1.15 |
| `ReferenceReplacement` | Value object | the `Reference` and the corrected pointer | The pointer differs from the reference. | E1.9 |
| `ResponseAddition` | Value object | the operation's `Location` and the `AddedResponse` | — | E1.9 |
| `AddedResponse` | Value object | a status and its description (`400`, `Bad request`) | Neither blank. | E1.9 |
| `FindingCorrection` | Value object | the `Finding` and its `CorrectionVerdict` | — | E1.9 |
| `CorrectionVerdict` | Value object | the `CorrectionOutcome` and the `ContractEdit`, present only when `CORRECTED` | — | E1.9 |
| `CorrectionOutcome` | Enumeration | `CORRECTED`, `NO_CLOSE_COMPONENT`, `LAYOUT_NOT_SUPPORTED`, `CONTRACT_CHANGED`, `RULE_NOT_CORRECTED` | Written `corrected`, `no-close-component`… in the published language. | E1.9 |
| `CorrectionPlan` | Value object, first-class collection | the `FindingCorrection` values of one contract, in the order of the findings | Its edits; an edit the editor could not apply turns its correction into `LAYOUT_NOT_SUPPORTED`; counts the corrected findings. | E1.9, E1.15 |
| `SpellingDistance` | Value object | two spellings | The number of letters to insert, remove or replace to go from one to the other (Levenshtein). | E1.9 |

## Use cases

| Use case | Kind | Package | Calls | PRD |
| --- | --- | --- | --- | --- |
| `AuditContracts` | Command | `application.contract.command` | `ListTeamContracts` (Test design, open host service), `ContractOutlines`, `Ruleset`, `AuditClock`, `ContractAudits`; answers the `AuditOverview` | E1.9 |
| `ListContractAudits` | Query | `application.contract.query` | `ContractAudits`; answers the `AuditOverview` (zone 2 of the Audit screen) | E1.9 |
| `RetrieveContractAudit` | Query | `application.contract.query` | `ContractAudits`; answers the `ContractAudited` of one contract key (zone 3, and the SARIF export), or `ContractAuditNotFound` | E1.9, E1.19 |
| `CorrectContract` | Query of the open host service `application.contract.api` (published to Proposal and decision) | `application.contract.api` | `RetrieveContractAudit`, `RetrieveTeamContract` (Test design, open host service), `ContractOutlines`, `ContractCorrector`, `ContractEditor`; answers the published record `ContractCorrection`, or `ContractAuditNotFound`, `ContractNoLongerFound`, `ContractNotReadable` | E1.9, E1.15, E2.4 |
| `AuditContract` | Query | `application.contract.query` | `ContractOutlines`, `Ruleset`; answers the `ContractAudit` of one contract text, recording nothing (the CLI, `foundry audit`) | E1.9, E1.19, E1.6 |

Every use case but `AuditContract` takes the caller's `TeamSpaceId` and reads or records only that team space's audits (§11 Isolation): an audit of another team space is indistinguishable from an absent one.

## Gateways

| Port | Package | Meaning | Adapter |
| --- | --- | --- | --- |
| `ContractOutlines` | `application.contract.port` | « Give me the outline of this contract text. » Refuses with `ContractNotReadable` a text that is not an OpenAPI 3.x document in YAML or JSON, a key written twice in one mapping, and aliases that loop (a recursive anchor) or expand beyond the text (more than 10 collection aliases, or more nodes than characters): such a document is refused, never walked. | `infrastructure.openapi.YamlContractOutlines` (SnakeYAML's node tree, which keeps the line of each node) |
| `ContractAudits` | `application.contract.port` | « The audits of this source in this team space are now these; give me them back. » A source that answered replaces all its audits, so a deleted contract or a repository no longer bound leaves none; a source that did not answer keeps its last ones. | `infrastructure.persistence.contract.InMemoryContractAudits`, until a persistence story; each replica keeps its own, like proposals |
| `ContractEditor` | `application.contract.port` | « Apply these edits to this contract text, changing nothing else. » Answers the `EditedContract`: the revised text and the edits it could not apply (a place not written in block YAML, or written through an alias; every edit when the patched text could no longer be read). Never re-serialises: a reference is replaced inside its value, a response is inserted as lines with the indentation and key quotes of its siblings; every other line, its comments, `$ref`, `x-*` extensions and line endings, stays byte for byte (E1.15). | `infrastructure.openapi.YamlContractEditor` (the positions of SnakeYAML's node tree) |
| `AuditClock` | `application.contract.port` | « What time is it? » | `infrastructure.clock.SystemAuditClock` |

The SARIF 2.1.0 report is written by `infrastructure.sarif.SarifReport` from an `AuditReport` and the wording of the entry point (each rule's message and explanation, in English: a SARIF file is an artefact, never translated, §11 Langues). Each finding is one `result` with its `ruleId`, its `level`, its message, one physical location per `Location` (the artifact, the line) and the logical location of its site; each rule cited is one `reportingDescriptor` with its version and explanation. A contract without defect gives a run without result.

## Published language consumed

Contract governance is downstream of Test design for the contracts of a team space: `ListTeamContracts` of `application.design.api` answers `TeamContracts`, plain records (source, artifact, text) with no type of `domain.design`; `RetrieveTeamContract` answers one of them as its source holds it now, with the repository branch of a git contract (`LocatedTeamContract`). It never reaches Microcks or a forge itself.

## Published contract `application.contract.api`

| Operation | Consumer | Inputs | Outputs |
| --- | --- | --- | --- |
| `CorrectContract` (Query) | Proposal and decision (`PreviewContractCorrection`, `OpenContractCorrectionPullRequest`) | `TeamSpaceId`, the contract key | `ContractCorrection`: key, `ApiIdentity`, source, path, optional `RepositoryBranch`, current and revised text, one `FindingCorrectionView` per finding (rule, citation, arguments, site, line, outcome, correction). Raises nothing |

**Evolution rule:** additions only; a reader ignores what it does not know.
