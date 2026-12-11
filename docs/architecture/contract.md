# Tactical design — Contract governance

Context: Contract governance (`Contract`, Application `ContractAudits`; Supporting). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/contract.md](../domain/event-model/contract.md), an index of the features (one folder each).

Contract governance judges the contracts a team space already has, without generating anything from them: it audits each contract with deterministic, versioned rules and explains every finding (E1.9), and exports the findings as a SARIF report a code review tool reads (E1.19). It reads contracts through Test design's open host service and never writes them: each team space settles the level of every rule, turns a rule off, or turns on the rules inspired by the OWASP API Top 10 (E1.18, FR-118); the corrected version of a contract (E1.9, E1.15) is a text it answers through its open host service `CorrectContract`, which Proposal and decision previews and opens as a pull request a person opens ([contract correction](../domain/event-model/contract-correction/README.md)). The compatibility of a contract Foundry proposes with the contract it replaces (E1.14) is classified by the versioned algorithm `diff.classifier v1` and answered through its open host service `ClassifyCompatibility` ([contract compatibility](../domain/event-model/contract-compatibility/README.md)).

It holds **no aggregate**: an audit is a pure function of a contract and a ruleset, with no invariant across successive audits. The last audit of each contract is kept so that the Audit screen lists it after a reload; that record is a value the store replaces, like a projection.

## Value objects

Immutable records, equal by value, validated in their constructor (CONTRIBUTING.md § Where code belongs). Package `Foundry.Domain.Contract`.

| Value object | Holds | Rule it guards | PRD |
| --- | --- | --- | --- |
| `ContractOutline` | the `ApiIdentity` the contract names (`info.title`, `info.version`) and its `OutlineBody` | Built only by the `IContractOutlines` gateway, from the contract's text: the rules never see a parser type. | E1.9 |
| `OutlineBody` | the `OperationOutlines` and the `OutlineFacts` | — | E1.9 |
| `OutlineFacts` | the `ContractTerms` and the `ContractMarks` | — | E1.9, E1.18 |
| `OperationOutline` | the `Location` of one operation and its `OperationDeclaration` | — | E1.9 |
| `OperationDeclaration` | the `DeclaredResponses` and the `OperationTraits` of one operation | — | E1.9, E1.18 |
| `OperationTraits` | the `OperationTrait` values of one operation: unsecured, public, numeric identifier, changes state, identified resource, constrained body, authenticated, scoped authorization | Unsecured: no security requirement applies (the operation's own, else the document's), or one of them is empty (`{}`). Public: the operation writes its own `security: []`. Numeric identifier: a path parameter of type `integer`. Changes state: `POST`, `PUT`, `PATCH`, `DELETE`. Identified resource: its path names a parameter (`{siren}`). Constrained body: its request body has a schema with constraints, followed through local `$ref`, properties, items, compositions and additional properties. Authenticated: a security requirement applies (never with unsecured). Scoped authorization: that requirement names scopes. Each of the last four makes an `ExpectedError` expected: `404`, `400`, `401`, `403`. | E1.9, E1.18 |
| `ContractMarks` | the `ContractMark` values of a contract, each a `MarkKind` and a `Location`, a first-class collection | Open schema: `additionalProperties: true`. Unbounded schema: a string a request takes without `maxLength`, `enum`, `const`, `format` or `pattern`, an array without `maxItems`. Server over plain HTTP: a `servers` URL starting with `http://` in any case, not on the loopback host. Undescribed server: a server without `description`. Input name: the place of a name a request takes. | E1.18 |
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
| `RuleFamily` | one of validity, error responses, examples, naming, security | The four families of E1.9, and security for the rules inspired by the OWASP API Top 10 (E1.18). | E1.9, E1.18 |
| `OwaspCategory` | one of the ten categories of the OWASP API Security Top 10 2023, written `API2:2023` | A security rule cites exactly one. | E1.18 |
| `RuleSetting` | one of error, warning, disabled | What a team writes for a rule; disabled gives no `RuleLevel` and no finding. | E1.18, FR-118 |
| `RuleGroup` | `foundry` (the five rules of E1.9, always on) or `security` (the ten security rules, off unless the team turns them on) | A group name Foundry does not know is refused. | E1.18 |
| `RuleChoices` | the `RuleGroups` a team turns on and its `RuleSettings` (rule identifier → setting) | Refuses with `AuditRulesInvalid` a set, a rule or a setting Foundry does not know, and a setting for a rule of a group the team does not turn on, naming the entry; a rule without setting keeps its default level. | E1.18, FR-118 |
| `SettledRule` / `SettledRules` | a rule with the setting the team gave it; the settled rules of a ruleset, in order | A disabled rule observes nothing. | E1.18, FR-118 |
| `DisabledRules` | the `RuleIdentity` of each rule turned off, a first-class collection | Counts them: the audit shows how many rules it did not run. | E1.18 |
| `AuditedRuleset` | the `RuleIdentity` of the ruleset and its `DisabledRules` | — | E1.18 |
| `RuleLevel` | one of error, warning | The level a finding is reported at; SARIF's `error` and `warning`. | E1.9, E1.19 |
| `RuleCitation` | the `RuleDescriptor` and the `RuleLevel` of a finding | What a finding cites: rule, version, family, level. | E1.9 |
| `Observation` | the `FindingArguments` (the reference, the spellings…) and the `Locations` | What a rule saw; never text: the entry point picks the message of the rule and fills it with the arguments (E1.21). | E1.9 |
| `Finding` | the `RuleCitation` and the `Observation` | — | E1.9 |
| `Findings` | the findings of one audit, in ruleset order then contract order, a first-class collection | Counts its errors and warnings. Empty for a contract without defect. | E1.9, E1.19 |
| `AuditReport` | the `AuditedRuleset` (`foundry v1`, `payments-team v3` and the rules it turned off) and the `Findings` | The overview of the audits is named after the `AuditedRuleset` they recorded, never after the current rules file. | E1.9, E1.18, E1.19 |
| `AuditedContract` | the `ApiIdentity` audited and its `ContractOrigin` | Its key (`microcks:Order API-1.3.yaml`, `git:openapi.yaml`) names one contract of the team space. | E1.9 |
| `ContractOrigin` | the `SourceKind` (Microcks, git, or a file the CLI reads) and the artifact: the file name Microcks gives the contract, the path of the file in the repository, or the CLI's file relative to the working directory with `/` (a `file:` URI outside it) | The artifact is not blank; it is the `artifactLocation` of the SARIF report. | E1.1, E1.19 |
| `ContractAudit` | the `AuditedContract` and its `AuditReport` | — | E1.9 |
| `ContractAudited` | the `ContractAudit` and the time it ran | The fact the store keeps, the last one per contract key of a source that answered. | E1.9 |

## Rules and ruleset

`IAuditRule` is the domain interface of a rule: its `RuleDescriptor`, its default `RuleLevel`, its `OwaspCategory` when it has one, and `observe(ContractOutline)` → `Observation` values. A rule is pure and deterministic: no clock, no I/O.

| Rule | Family | Default level | Finds | Arguments |
| --- | --- | --- | --- | --- |
| `audit.references v1` | validity | error | each local `$ref` whose pointer the document does not declare, at the operation that writes it | the reference |
| `audit.error-responses v1` | error responses | error | each operation that declares no client error response (`4XX`, `400`…`499`) | none |
| `audit.expected-errors v1` | error responses | warning | each client error response an operation is expected to declare and does not, one finding per status at the operation: `404` when its path names a parameter, `400` when its request body has a schema with constraints (`required`, a `format` other than the encodings `binary` and `byte`, `pattern`, `enum`, `const`, a bound), `401` when a security requirement applies to it (its own, else the document's, never under its own `security: []`), `403` when that requirement names scopes; a status declared as is or as its range (`4XX`) is not found; a `default` response declares no expected error | the status |
| `audit.examples v1` | examples | warning | the operations whose responses have a body and none of them an example, one finding for all of them | none |
| `audit.naming v1` | naming | warning | each group of names that read the same words but are spelt differently (`orderId` / `order_id`), at the first use of each spelling | the spellings, joined by ` / ` |

The security rules (`SecurityRule`, group `security`, family security) are inspired by the OWASP API Security Top 10 2023: one rule per category, judged on the contract alone. Their first argument is the category (`API2:2023`), so the message and the SARIF report cite it.

| Rule | Category | Default level | Finds | Further argument |
| --- | --- | --- | --- | --- |
| `security.object-identifiers v1` | API1:2023 | warning | each operation reached by a numeric path identifier, easy to guess | none |
| `security.authentication v1` | API2:2023 | error | each operation no security scheme applies to; an operation that writes its own `security: []` declares itself public on purpose and is not found | none |
| `security.open-schemas v1` | API3:2023 | warning | each schema open to any property (`additionalProperties: true`) | none |
| `security.unbounded-inputs v1` | API4:2023 | warning | the strings (no `maxLength`, `enum`, `const`, `format` nor `pattern`) and arrays (no `maxItems`) a request takes — parameters and request bodies, inline or among the components —, one finding for all of them | none |
| `security.forbidden-responses v1` | API5:2023 | warning | each secured operation that declares no `403` (a public one forbids nothing) | none |
| `security.rate-limits v1` | API6:2023 | warning | each operation that changes state and declares no `429` | none |
| `security.url-inputs v1` | API7:2023 | warning | each name a request takes (a parameter, a property of a request body) whose last word is `url`, `uri`, `callback`, `webhook` or `redirect`, at its first use as an input | the name |
| `security.transport v1` | API8:2023 | error | each server over plain HTTP (`http://`, whatever its case), the loopback host aside (`localhost`, `127.0.0.1`, `[::1]`) | none |
| `security.server-inventory v1` | API9:2023 | warning | each server without description | none |
| `security.remote-references v1` | API10:2023 | warning | each `$ref` fetched over plain HTTP, whatever its case | the reference |

`Ruleset` is the domain service that runs its settled rules in order over a `ContractOutline` and answers the `AuditReport`. The built-in ruleset is `foundry v1`, holding the five rules of the group `foundry` at their default levels. A team that writes `.foundry/rules/audit.yaml` audits with its own ruleset, `<team space> v<version>` (`Ruleset.Of(RuleIdentity, RuleChoices)`): the group `foundry`, the groups it turns on, each rule at the level it sets or else at its default one (E1.18, FR-118). The rules stay unchanged: a team changes a level, never what a rule finds.

## Corrections

The corrected version of a contract (E1.9) is a minimal patch (E1.15): the domain decides what to change for each finding, from the contract's outline as it is now; the `IContractEditor` gateway applies those edits to the original text without re-serialising it. Package `Foundry.Domain.Contract`.

| Type | Kind | Holds | Rule it guards | PRD |
| --- | --- | --- | --- | --- |
| `ContractCorrector` | Domain service | the outline of the contract as it is now | For each finding of an audit, in order, a `FindingCorrection`. `audit.references v1`: the reference must still be written at that line, else `CONTRACT_CHANGED`; it becomes the one component of the same kind closest to it, at most two letters away (`SpellingDistance`), else `NO_CLOSE_COMPONENT`. `audit.error-responses v1`: the operation must still be at that line without client error response, else `CONTRACT_CHANGED`; it gains the response `400` « Bad request ». Any other rule: `RULE_NOT_CORRECTED` (examples come from a generation; a rename changes the contract for its consumers, E1.14). Pure, deterministic. | E1.9, E1.15 |
| `IContractEdit` | Value object (sealed: `ReferenceReplacement`, `ResponseAddition`, `EnumExtension`, `RequiredRelease`, `StatusDeclaration`, `OperationAddition`, `LinkAddition`) | what one correction changes: the `Reference` written and the pointer it becomes; or the `Location` of an operation and the `AddedResponse` (status, description); or, for an update to the traffic, the operation and the field it departs at; or, for a link deduced from traffic (E3.7), the response it joins (`LinkSite`: operation and status) and the `AddedLink` (`LinkHeading`: name and description; `LinkCall`: the target's `operationId` and its parameters) | An audit edit names the place the audit saw (the line); an update edit names the operation and the field as the traffic shows them; never a text offset: the editor finds it in the text. | E1.15, E2.13 |
| `ReferenceReplacement` | Value object | the `Reference` and the corrected pointer | The pointer differs from the reference. | E1.9 |
| `ResponseAddition` | Value object | the operation's `Location` and the `AddedResponse` | — | E1.9 |
| `AddedResponse` | Value object | a status and its description (`400`, `Bad request`) | Neither blank. | E1.9 |
| `FindingCorrection` | Value object | the `Finding` and its `CorrectionVerdict` | — | E1.9 |
| `CorrectionVerdict` | Value object | the `CorrectionOutcome` and the `IContractEdit`, present only when `CORRECTED` | — | E1.9 |
| `CorrectionOutcome` | Enumeration | `CORRECTED`, `NO_CLOSE_COMPONENT`, `LAYOUT_NOT_SUPPORTED`, `CONTRACT_CHANGED`, `RULE_NOT_CORRECTED`, `VALUES_WITHHELD` (an enumeration the traffic leaves, none of whose values can be named) | Written `corrected`, `no-close-component`… in the published language. | E1.9 |
| `CorrectionPlan` | Value object, first-class collection | the `FindingCorrection` values of one contract, in the order of the findings | Its edits; an edit the editor could not apply turns its correction into `LAYOUT_NOT_SUPPORTED`; counts the corrected findings. | E1.9, E1.15 |
| `TrafficCorrector` | Domain service | — | For each `ContractDeparture` — its `DepartedField` (the `OperationKey`, the `FieldPlace`: part, location and field names) and its `DepartureCause` (the rule of `diff.classifier v1` as Test design publishes it, and the values the divergence names) — a `TrafficCorrection`: `value-outside-enum` → `EnumExtension` of the values named (none named: `VALUES_WITHHELD`); `required-field-absent` → `RequiredRelease` of the field from its object's `required`; `status-not-declared` → `StatusDeclaration`, the status « Observed response »; any other rule `RULE_NOT_CORRECTED`. Each `AddedOperation` of the `ADD_NEW` mode (E2.13) → `OperationAddition`. Pure, deterministic. Contract governance keeps its own words for the place: it reads Test design's published language, never its domain types. | E2.10, E2.13 |
| `TrafficCorrectionPlan` | Value object, first-class collection | the `TrafficCorrection` values of one update, departures first, additions after | Its edits; an edit the editor could not apply turns into `LAYOUT_NOT_SUPPORTED`; counts the corrected ones. | E2.10, E1.15 |
| `SpellingDistance` | Value object | two spellings | The number of letters to insert, remove or replace to go from one to the other (Levenshtein). | E1.9 |

## Compatibility

A contract Foundry proposes is compared with the contract as it is now (E1.14): the `IContractShapes` gateway reads each text into a `ContractShape`, the facts a consumer relies on; the domain service `CompatibilityClassifier`, the algorithm `diff.classifier v1` of the catalogue (E1.12, PRD §8), classifies every difference. Package `Foundry.Domain.Contract`.

| Type | Kind | Holds | Rule it guards | PRD |
| --- | --- | --- | --- | --- |
| `CompatibilityClassifier` | Domain service | — (cites `diff.classifier v1`, an `AlgorithmRef`) | The facts of the current shape the proposed one no longer holds are removed, its new facts added; each difference classified by its `FacetKind`, its `MessageFlow` and its `ChangeSign`; a change held by a removed or added operation, response, parameter, body, property or alternative of the same sign, or by a reference resolved of either sign, is not listed again; a required flag at the same place (anywhere under a resolved reference) makes that change's verdict the worst of both, and whether a type is the first at its place decides its verdict. Pure, deterministic. | E1.14, E1.12 |
| `ContractShape` | Value object | the `ContractVersion` (`info.version`) and the `ShapeFacts` | Built only by the `IContractShapes` gateway: the classifier never sees a parser type. | E1.14 |
| `ShapePrint` | Value object | the SHA-256 (lower-case hexadecimal) of the `ContractVersion` and the `ShapeFacts` of a `ContractShape`, in an ordinal order | Two texts that differ only by a description, an example or a comment have the same print: a proposed version is compared again only when its print, or the print in force, changes. | FR-301, NFR-03 |
| `ShapeFacts` | Value object, first-class collection | the `ShapeFact` values of a contract, each once, in the order of the contract | What another shape no longer holds. | E1.14 |
| `ShapeFact` | Value object | a `FactPlace` and a `Facet` | — | E1.14 |
| `FactPlace` | Value object, first-class collection | the segments of a place: the operation (`POST /orders`), then `request` or the response status, then the parameter's place and name or `body` and the property names (`[]` for the items of an array) | One place encloses another when it starts it; the flow is `REQUEST` before a response status. | E1.14 |
| `Facet` | Value object | a `FacetKind` and its value (the enum value, the type; empty otherwise) | — | E1.14 |
| `FacetKind` | Enumeration | `OPERATION`, `RESPONSE`, `PARAMETER`, `BODY`, `PROPERTY`, `ALTERNATIVE` (each holds the facts under it), `REQUIRED`, `TYPE` (decided by `TYPED`, which it holds), `TYPED`, `NULLABLE`, `ENUMERATION` (holds its values), `ENUM_VALUE`, `UNRESOLVED` (holds the shape it gives, of either sign, but no holder at its own place and no request field the shape requires), `NAMED` (the schema a place references, never compared); each with its `SignVerdicts` in a request and in a response | The table of `diff.classifier v1` ([contract compatibility](../domain/event-model/contract-compatibility/README.md#classify-a-proposed-contract)). | E1.14 |
| `SignVerdicts` | Value object | the `ChangeVerdict` of a removed and of an added fact | — | E1.14 |
| `MessageFlow`, `ChangeSign` | Enumerations | `REQUEST`, `RESPONSE`; `REMOVED`, `ADDED` | — | E1.14 |
| `ChangeVerdict` | Enumeration | `COMPATIBLE`, `RISKY`, `BREAKING`, from the least to the most severe | The worst of two. | E1.14 |
| `ContractChange` | Value object | a `ShapeFact` and its `ChangeSign` | Holds another change of the same sign whose place its own encloses, when it is an operation, response, parameter or property. | E1.14 |
| `ChangeIndex` | Value object | the changes by sign and place | The changes that may hold one are those at the places enclosing it: a classification takes time proportional to its changes, never their square. A change is held only by a change that is listed itself (a change being decided counts as not held, so a cycle ends); no two changes hold each other. A required flag under a resolved reference is listed when it breaks a request and every property between them is required. | E1.14 |
| `ImplicitAlternatives` | Domain service (package-private) | the other shape | A schema referenced alone, compared with a `oneOf`/`anyOf` at the same place, is the alternative of its name: its facts move to that alternative's place before the comparison. | E1.14 |
| `ClassifiedChange` | Value object | a `ContractChange` and its `ChangeVerdict` | — | E1.14 |
| `ClassifiedChanges` | Value object, first-class collection | the classified changes, the most severe first, then removed before added, in the order of the contract | Their `Compatibility`: the worst verdict, `UNCHANGED` when there is none. | E1.14 |
| `Compatibility` | Enumeration | `UNCHANGED`, `COMPATIBLE`, `RISKY`, `BREAKING`, each with its `VersionBump` | Breaking calls for a major version, compatible and risky for a minor one, unchanged for a patch. | E1.14 |
| `ContractVersion` | Value object | the version as the contract writes it | Numbered when it is one to three numbers separated by dots; its next major, minor or patch version keeps its numbering (`1.3` → `2.0`, `1.3.0` → `1.4.0`, `1.3` → `1.3.1`); none when it is not numbered. | E1.14 |
| `CompatibilityReport` | Value object | the `ClassifiedChanges` and the current `ContractVersion` | Its `Compatibility` and its suggested version. | E1.14 |

## Contract sources

Event model: [Flow binding](../domain/event-model/flow-binding/README.md).

When an API, by its name, is both in Microcks and in the team's repository, the team's configuration designates its primary source (`sources.primary` of `.foundry/config.yaml`, `PrimarySource` of the shared kernel, the repository by default); the copy in the other source is secondary. `SourceRoles` gives each audited contract its part with that designation (`primary`, `secondary`, `no-microcks-copy` for a repository contract without a Microcks copy), `AuditOverview` shows it, and `CorrectContract` refuses a contract whose part is `secondary` with `ContractIsSecondarySource`, naming the primary's key: Foundry proposes to change only the primary source (E2.4). `ListContractSources` pairs the live contracts the same way, by name, and compares each secondary with its primary through `ClassifyCompatibility` (in sync, or the operations its changes name); nothing is written.

## Use cases

| Use case | Kind | Namespace | Calls | PRD |
| --- | --- | --- | --- | --- |
| `AuditContracts` | Command | `Foundry.Application.ContractAudits` | `ListTeamContracts` (Test design, open host service), `RetrieveAuditRuleChoices` (Team context, open host service, through `TeamRulesets`), `IContractOutlines`, `Ruleset`, `TimeProvider`, `IContractAuditsGateway`; audits only the contracts whose `ApiOwner` admits the team (its own and the common ones, API ownership rule); answers the `AuditOverview`: the ruleset, the rules it turned off, the audited contracts (each marked `common` when no team owns its API; listed through `OwnedAudits`, which checks every saved audit of a Microcks API against its current owner each time it is read, and refuses the findings of one the team no longer owns with `ContractAuditNotFound`), the sources not reached and the contracts left out because they could not be read (each logged as a warning with its key) | E1.9, E1.18 |
| `ListContractAudits` | Query | `Foundry.Application.ContractAudits` | `IContractAuditsGateway`; answers the `AuditOverview` (zones 1 and 2 of the Audit screen), named after the ruleset the latest audit recorded: it never reads the team's rules file, so a changed or mistyped file never renames nor hides the audits already made | E1.9, E1.18 |
| `ListAuditRules` | Query | `Foundry.Application.ContractAudits` | `TeamRulesets`; answers the `AuditRuleList`: the team's ruleset and each rule with its version, family, setting and OWASP category (zone 2 of the Context screen) | E1.18 |
| `RetrieveContractAudit` | Query | `Foundry.Application.Shared.ContractAudits` | `IContractAuditsGateway`; answers the `ContractAudited` of one contract key (zone 3, and the SARIF export), or `ContractAuditNotFound` | E1.9, E1.19 |
| `CorrectContract` | Query of the open host service `Foundry.Application.Shared.Contract` (published to Proposal and decision) | `Foundry.Application.Shared.Contract` | `RetrieveContractAudit`, `RetrieveTeamContract` (Test design, open host service), `IContractOutlines`, `ContractCorrector`, `IContractEditor`; answers the published record `ContractCorrection`, or `ContractAuditNotFound`, `ContractNoLongerFound`, `ContractNotReadable`, `ApiOwnedByAnotherTeam` (the contract, read again, is another team's) | E1.9, E1.15, E2.4 |
| `ProposeContractLinks` | Query of the open host service `Foundry.Application.Shared.Contract` (published to Proposal and decision) | `Foundry.Application.Shared.ContractAudits` | `IContractEditor`; one `LinkAddition` per link deduced from traffic, applied to the uploaded contract's text; answers the published record `ContractLinksProposal` (the revised text, the links refused); a text the editor cannot read refuses every link, never fails the preview | E3.7, E1.15 |
| `ClassifyCompatibility` | Query of the open host service `Foundry.Application.Shared.Contract` (published to Proposal and decision) | `Foundry.Application.Shared.Contract` | `IContractShapes`, `CompatibilityClassifier`; answers the published record `ContractCompatibility`, `unavailable` when a text cannot be read or is too large, or the classification fails | E1.14, E1.12 |
| `IdentifyContractVersion` | Query of the open host service `Foundry.Application.Shared.Contract` (published to Catalogue) | `Foundry.Application.Shared.Contract` | `IContractShapes` (its shape and its names); answers the published record `ContractVersionPrint` (title, version, `ShapePrint`, operations with their `operationId`), none when a text cannot be read or is too large | FR-301, NFR-03 |
| `ListContractSources` | Query, Read Model `ContractSourceList` | `Foundry.Application.ContractAudits` | `ListTeamContracts` (Test design), `IContractOutlines`, `RetrievePrimarySource` (Team context), `ClassifyCompatibility`: each API the team owns or shares with its primary and its secondary source, the secondary compared with the primary | E2.4, E1.14 |
| `AuditContract` | Query | `Foundry.Application.ContractAudits` | `IContractOutlines`, `Ruleset`; answers the `ContractAudit` of one contract text, recording nothing (the CLI, `foundry audit`) | E1.9, E1.19, E1.6 |
| `ListUndeclaredErrors` | Query | `Foundry.Application.Shared.ContractAudits` | `IContractOutlines`; answers, for one contract text, each error response an operation is expected to declare and does not (`UndeclaredError`: operation, status), as `audit.expected-errors v1` finds them, none for a text it cannot read; recording nothing (`foundry generate`, [Pipeline generation](../domain/event-model/pipeline-generation/README.md)) | E1.2, E1.9, E1.6 |

`AuditContract` audits with `foundry v1`: the CLI reads no team folder. Every use case but `AuditContract` takes the caller's `TeamSpaceId` and reads or records only that team space's audits (§11 Isolation): an audit of another team space is indistinguishable from an absent one.

## Gateways

| Port | Namespace | Meaning | Adapter |
| --- | --- | --- | --- |
| `IContractOutlines` | `Foundry.Application.Shared.ContractAudits` | « Give me the outline of this contract text. » Refuses with `ContractNotReadable` a text that is not an OpenAPI 3.x document in YAML or JSON, a key written twice in one mapping, and aliases that loop (a recursive anchor) or expand beyond the text (more than 10 collection aliases, or more nodes than characters): such a document is refused, never walked. The refusal carries its `Reason` (`NOT_OPENAPI`, `TOO_LARGE`, `ALIASES`, `DUPLICATE_KEY`), so the CLI says which; a key written twice under `example` or `examples` is an example's own value and is not refused. It also gathers the `OperationTraits` and `ContractMarks` the security rules and the expected errors judge. | `Foundry.Infrastructure.ContractAudits.YamlContractOutlines` (a YamlDotNet node tree, which keeps the line of each node) |
| `IContractAuditsGateway` | `Foundry.Application.Shared.ContractAudits` | « The audits of this source in this team space are now these; give me them back. » A source that answered replaces all its audits, so a deleted contract or a repository no longer bound leaves none; a source that did not answer keeps its last ones. It also keeps the repository the audits of git were read from (`TeamContracts.Repository`), replaced with them, against which `OwnedAudits` checks them (§11 Isolation). | `Foundry.Infrastructure.ContractAudits.FileContractAudits` (EP-008-S06, §11 Scalability): one JSON document per team space, `<foundry.decisions.directory>/<team space>/audits.json` (the repository read from, then each audit with its contract, ruleset, disabled rules, findings and time), written whole beside it then moved in place atomically under an exclusive lock of `audits.lock`, so replicas sharing the directory see the same audits, a restart keeps them and a crash while writing keeps the former document. A document it cannot read counts as no audit, with a warning, until the next audit writes it again; unknown fields are ignored. **Evolution rule:** additions only. |
| `IContractEditor` | `Foundry.Application.Shared.ContractAudits` | « Apply these edits to this contract text, changing nothing else. » Answers the `EditedContract`: the revised text and the edits it could not apply (a place not written in block YAML, or written through an alias; every edit when the patched text could no longer be read). Never re-serialises: a reference is replaced inside its value, a response is inserted as lines with the indentation and key quotes of its siblings, a link as lines after the last of its response (with a `links:` key when the response has none) or of its `links`; every other line, its comments, `$ref`, `x-*` extensions and line endings, stays byte for byte (E1.15). | `Foundry.Infrastructure.ContractCorrection.YamlContractEditor` (the positions of the YamlDotNet node tree) |
| `IContractShapes` | `Foundry.Application.Shared.Contract` | « Give me the shape of this contract text. » Its `info.version`, and for each operation, parameter, request body and response status the facts of `diff.classifier v1`, local references followed, a reference to another file or one already being followed left as it is. Refuses with `ContractNotReadable` a text that is not an OpenAPI 3.x document, and as `TOO_LARGE` one over 3 MiB of code points or whose shape would exceed four facts per character (plus 10,000), 250,000 facts (`foundry.compatibility.max-facts`), 64 levels or 64 chained references. A local reference that names nothing is an `UNRESOLVED` fact. Never fetches a reference: a contract cannot make Foundry call a URL. `ClassifyCompatibility` answers such a text `unavailable`. « Give me the names of this contract text »: its `info.title` and each operation with its `operationId`, within the same bounds. | `Foundry.Infrastructure.ContractCompatibility.YamlContractShapes` (a YamlDotNet node tree; local references followed by the adapter, none resolved by a library) |
| `TimeProvider` | .NET | « What time is it? » | `TimeProvider.System` |

The SARIF 2.1.0 report is written by `Foundry.Infrastructure.ContractAudits.SarifReport` from an `AuditReport` and the wording of the entry point (each rule's message and explanation, in English: a SARIF file is an artefact, never translated, §11 Langues). Each finding is one `result` with its `ruleId`, its `level`, its message, one physical location per `Location` (the artifact, the line) and the logical location of its site; each rule cited is one `reportingDescriptor` with its version and explanation. A contract without defect gives a run without result.

## Refusals

| Refusal | Raised by | When | HTTP |
| --- | --- | --- | --- |
| `ContractAuditNotFound` | `RetrieveContractAudit` | no audit of that key in the caller's team space | 404 |
| `AuditRulesInvalid` | `RuleChoices` | `.foundry/rules/audit.yaml` names a set, a rule or a level Foundry does not know, or sets a rule of a set it does not turn on; the entry is named (`AuditContracts`, `ListAuditRules`) | 422 |
| `ContractIsSecondarySource` | `CorrectContract` | the contract's audit shows it `secondary`: the configuration designates the other source of its API as primary (E2.4); names the primary's key | 409 |
| `AuditRulesNotReadable` | `ITeamAuditRulesGateway` (Team context) | `.foundry/rules/audit.yaml` is empty, not YAML, writes a key twice, is not of the expected shape, cannot be read, is a link to nothing, or leaves the team folder (`AuditContracts`, `ListAuditRules`) | 422 |

## Published language consumed

Contract governance is downstream of Test design for the contracts of a team space: `ListTeamContracts` of `Foundry.Application.Shared.Design` answers `TeamContracts`, plain records (source, artifact, text) with no type of `Foundry.Domain.Design`; `RetrieveTeamContract` answers one of them as its source holds it now, with the repository branch of a git contract (`LocatedTeamContract`). It never reaches Microcks or a forge itself.

The primary source of the team space comes from Team context too: `RetrievePrimarySource` of `Foundry.Application.Shared.TeamContext` answers the shared-kernel `PrimarySource` (`microcks` or `git`).

The team's audit choices come from Team context: `RetrieveAuditRuleChoices` of `Foundry.Application.Shared.TeamContext` answers an optional `AuditRuleChoices` (version, set names, rule → level as text), with no type of `Foundry.Domain.TeamContext`. `TeamRulesets` translates them into `RuleChoices` and builds the team's `Ruleset`.

## Published contract `Foundry.Application.Shared.Contract`, `Foundry.Application.Shared.ContractAudits`

| Operation | Consumer | Inputs | Outputs |
| --- | --- | --- | --- |
| `CorrectContract` (Query) | Proposal and decision (`PreviewContractCorrection`, `OpenContractCorrectionPullRequest`) | `TeamSpaceId`, the contract key | `ContractCorrection`: key, `ApiIdentity`, source, path, optional `RepositoryBranch`, current and revised text, one `FindingCorrectionView` per finding (rule, citation, arguments, site, line, outcome, correction). Raises nothing |
| `ClassifyCompatibility` (Query) | Proposal and decision (`PreviewContractCorrection`, `OpenContractCorrectionPullRequest`) | the current and the proposed contract text | `ContractCompatibility`: algorithm, compatibility, current and suggested version, one `CompatibilityChangeView` per change (operation, part, location, kind, value, sign, verdict), all text. Raises nothing |
| `IdentifyContractVersion` (Query) | Catalogue (`ProjectCatalogue`) | a contract text | `ContractVersionPrint`: name (`info.title`), version, print, one `IdentifiedOperation` per operation (`VERB /path`, `operationId` or none), all text; none for a text it cannot read. Raises nothing |
| `ProposeContractLinks` (Query) | Proposal and decision (`PreviewScenarioWorkflows`, `DownloadContractLinks`) | the contract text, one `ProposedLinkView` per link (operation, status, name, target `operationId`, parameters, calls) | `ContractLinksProposal`: the revised text, the links refused. Raises nothing |
| `ListUndeclaredErrors` (Query) | Pipeline generation (`RunPipelineGeneration`) | the contract text | one `UndeclaredErrorViewModel` per error response expected and not declared (operation, status), all text; none for a text the audit cannot read. Raises nothing |

**Evolution rule:** additions only; a reader ignores what it does not know.
