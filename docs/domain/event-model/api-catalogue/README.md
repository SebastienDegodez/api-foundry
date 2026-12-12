# API catalogue

The portal lists every REST API Microcks imported, once per name, with its owner (its team, « API commune » or « propriétaire inconnu ») and its version, dated by their import into Microcks. A person filters it between every API, those of their teams, the common ones and by protocol, and sees when it was last verified, marked « ancienne » beyond the staleness threshold of the instance. Each card shows the dated summary of the last audit of the API's contract (its errors and warnings), « pas encore audité », or the date of a failed audit; never its detail, which stays with the owner team. The catalogue is a projection: a pass reads the APIs of Microcks and the owner of each, and keeps the internal view of the catalogue; the portal reads what the last pass kept and never reads Microcks itself, so a Microcks stopped leaves the last APIs verified on the page.

Contexts: Catalogue (new, read only, downstream of Test design and Contract governance); reads Test design's published service `ApiOwnership` ([API ownership](../api-ownership/README.md)), which asks Team context's `IdentifyRepositoryOwner`, unchanged; asks Contract governance's published `AuditImportedContract` for the audit of each contract that changed, which reads the text of the contract through Test design's published `RetrieveImportedContractText` and the rules of the owner team through Team context's `RetrieveAuditRuleChoices`, unchanged. PRD: FR-101, FR-102, NFR-01, NFR-02, NFR-03.

```mermaid
timeline
  title API catalogue
  section Command
    ProjectCatalogue : one pass of the projection, at start then at a fixed interval
  section Query
    AuditImportedContract : Contract governance, the audit of the contract Microcks holds for an API, unless unchanged
    RetrieveImportedContractText : Test design, the text of the contract Microcks holds for an API
    ReadCatalogue : the catalogue as the last pass kept it, under the filter chosen
  section Read Model
    InternalCatalogue : one entry per API name, its most recent version, its owner, its import date, the state of its audit
    ImportedContractAudit : unchanged, audited (print, errors, warnings) or failed (reason code)
    CatalogueViewModel : the entries the filter keeps with the dated summary of their audit, the last verification and whether it is stale, the protocols offered
```

## Project the catalogue

Context: Catalogue. Trigger: the projector of the instance (a hosted service), at start and then every `foundry.catalogue.projection-interval` (`PT10M` by default, zero switches it off).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectCatalogue` | — |
| Reads | Query | `ApiOwnership.Imported` (Test design, published) | per REST API: `Api: ApiIdentity`, `Owner: ApiOwner` (teams, common or unknown), `ImportedAt: date?` (when Microcks last imported its main artifact) |
| Reads | Clock | `TimeProvider` | the date of the pass |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` of the last pass: the state of the audit of each entry; none before the first pass |
| Reads | Query | `AuditImportedContract` (Contract governance, published; slice below) | for each entry kept whose owner is known: `Api: ApiIdentity`, `Owner: ApiOwner`, `AuditedPrint: text?` (the print of the contract its last successful audit read, none when never audited or its last attempt failed) → `ImportedContractAudit` |
| State change | Read Model | `InternalCatalogue` | entries `CatalogueEntries` (first-class collection, one `CatalogueEntry` per API name): the API served (`ServedApi`: `ApiIdentity`, `ApiProtocol` `REST`) and its facts (`ApiFacts`: its import `ApiImport` (`ApiOwner`, `ImportDate?`) and the state of its audit `CatalogueAudit`: the last successful `AuditSummary`, its `FindingCounts` (errors, warnings) and its date, the print of the contract it summarises, the date of the last failed audit `AuditFailure?`); the date of the pass |
| Writes | Gateway | `ICatalogueStoreGateway.Write` | `<foundry.decisions.directory>/.catalogue/internal.json`, replaced whole |

Rules:

- **REST only.** Microcks offers the catalogue its REST APIs only: an Events (AsyncAPI) service never enters it.
- **One entry per name.** Two services of the same name give one entry, the one `VersionPrecedence` ranks first: dotted numeric versions compared segment by segment (an optional leading `v`, a missing segment read as 0, a pre-release under its release), else the most recent import, else the ordinal text. Its owner and its import date are those of the version kept. Entries are sorted by name, regardless of case.
- **Owner as API ownership tells it.** A repository bound to a team gives that team; a repository no administrator bound, or none, gives « API commune »; a bound repository whose importer failed its last import gives « propriétaire inconnu », never « API commune ».
- **Import date.** The service's Microcks `metadata.lastUpdate`, else `metadata.createdOn`, else none.
- **Public facts only.** Name, version, owner, protocol, import date, the dated summary of the audit; no private data of a team, never the detail of an audit (no rule, finding, location, correction or ruleset name).
- **Audit at the pass.** No one runs « Run audit »: the pass asks `AuditImportedContract` for each entry kept. An API of a team is audited with the ruleset of its team, a common API and an API of two teams with the common ruleset `foundry v1`; an API of an unknown owner is not audited while its owner stays unknown, its card keeps its last dated summary, else « pas encore audité ».
- **Only a changed contract is audited again.** « unchanged » (the same print) keeps the summary and its date as they were. A successful audit replaces the summary and clears the failure. A failed audit keeps the last successful summary and its date and sets the date of the failure; without a successful summary, the card shows the failure only. A failed entry is tried again at the next pass; it never stops the audit of the others.
- **One replica at a time.** A pass runs under the exclusive lock `.catalogue/projection.lock`, taken without waiting; a replica that finds it held skips its pass.
- **Unreadable document.** A document the store cannot read (written by a later version) counts as no catalogue, with a warning; the next pass writes it again.
- **A failed pass changes nothing.** Microcks absent or not answering: the pass writes nothing, the last document stays; the failure is logged, never thrown.

## Read the catalogue

Context: Catalogue. Trigger: a signed-in person opens the catalogue page of the portal, or changes its filters (`GET /api/portal/catalogue?scope=all|mine|common&protocol=`); no team space is asked.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadCatalogue` | `Filter: CatalogueFilter` (`Scope: CatalogueScope`, « Toutes », « Mes API » with the person's teams, a set of `TeamSpaceId`, or « Communes »; `Protocol: ApiProtocol?`) |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` of the last pass; none before the first one |
| Reads | Setting | `StalenessThreshold` | the staleness threshold of the instance, `foundry.catalogue.stale-after` (`P7D` by default), strictly positive |
| Reads | Clock | `TimeProvider` | the moment of the reading |
| Outcome | Read Model | `CatalogueViewModel` | `Apis: list of CatalogueApiViewModel` (`Api: ApiIdentity`, `Owner: ApiOwner`, `Protocol: text`, `ImportedAt: date?`, `Audit: CatalogueAuditViewModel` (`Errors: int?`, `Warnings: int?`, `AuditedAt: date?`, `FailedAt: date?`, all none while never audited)), the entries the filter keeps; `VerifiedAt: date?` (the date of the last pass), `Age: duration?` (since then, to the whole minute below), `Stale: bool`; `Protocols: ApiProtocols` (those the protocol filter offers) |

Rules:

- Before the first pass, the catalogue is empty, has no date and is never stale.
- Reading the catalogue never reads Microcks: Microcks stopped, the page keeps the APIs of the last pass.
- **Scope.** « Toutes » keeps every API. « Mes API » keeps an API whose owner names at least one of the person's teams: never a common API nor one of an unknown owner. « Communes » keeps the common APIs only, never one of an unknown owner. The person's teams are the groups of their identity that are team spaces, all of them, never the administrators' group. The catalogue offers these three scopes and no other.
- **Protocol.** A protocol chosen keeps the APIs served with it; none keeps every protocol. Scope and protocol add up. The protocol filter offers the protocols the catalogue knows (`ApiProtocols`: REST alone), whatever the filter and the list; a protocol it does not know keeps no API.
- **Audit summary.** Any internal team reads the two numbers and their date on each card, the date of the last failed audit, or nothing while the API was never audited; nothing else of the audit is in the internal view, so nothing is filtered at reading.
- **Last verification.** The date of the last pass is shown with its age, two units at most (« vérifié il y a 8 min », « 7 j », « 7 j 1 h »). It is stale when the reading comes strictly more than the threshold after the pass (`StalenessThreshold`): at seven days exactly it is not; the page then reads « ancienne · vérifié il y a 7 j 1 h ». The age and the staleness are those of the clock of the instance.

Observed: per API, its name, its version (prefixed with `v` when it starts with a digit), its owner (`team` with its teams, `common` or `unknown`), its protocol and its import date, its `audit` (`errors`, `warnings`, `auditedAt`, `failedAt`, each `null` when there is none); the date of the last pass (`verifiedAt`), its age in whole minutes (`ageMinutes`), `stale` and the protocols offered (`GET /api/portal/catalogue`); the page shows « payments-team · v2.3.0 », importée le 2026-12-09 à 10:12, its filters « Toutes », « Mes API », « Communes » and the protocol, and « vérifié il y a 8 min », and on each card « audit : 2 erreurs, 5 avertissements · audité le 2026-12-09 à 10:20 », « pas encore audité », « … · dernier audit en échec le 2026-12-09 à 11:10 » or « audit en échec le 2026-12-09 à 10:20 », in the language and theme of the person, in standalone Foundry.

## Audit an imported contract

Context: Contract governance (published in `Foundry.Application.Shared.ContractAudits`), reading Test design (published in `Foundry.Application.Shared.Design`). Trigger: the pass of the catalogue, once per entry kept whose owner is known. Writes nothing: no `<team>/audits.json`, no event.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `AuditImportedContract` | `Api: ApiIdentity`, `Owner: ApiOwner`, `AuditedPrint: text?` |
| Reads | Query | `RetrieveImportedContractText` (Test design, published) | `Api: ApiIdentity` → `ImportedContractText?` (`Artifact: text`, `Content: text`, raw; no type of the Test design domain), none when Microcks holds no contract for it; `MicrocksUnavailable` when Microcks does not answer |
| Reads | Port | `IMicrocksContractsGateway.ContractOf` (by `RetrieveImportedContractText`) | the contract of the API as Microcks holds it |
| Reads | Service | `TeamRulesets` (with `RetrieveAuditRuleChoices`, Team context) | the ruleset of the owner team (`.foundry/rules/audit.yaml`, else `foundry v1`); `foundry v1` for a common API or an API of two teams |
| Reads | Port | `IContractOutlines` | the outline of the contract the rules read |
| Outcome | Read Model | `ImportedContractAudit` | `Outcome: ImportedContractAuditOutcome` (`Unchanged`, `Audited`, `Failed`), `Print: text?` (the SHA-256 print of the text read, `ContractPrint`), `Errors: int`, `Warnings: int`, `FailureReason: text?` (a reason code only) |

Rules:

- The text is read first and its print compared: the same print as `AuditedPrint` answers `Unchanged` without reading the rules of the owner nor auditing, so that a change of the rules alone audits nothing again; the rules are read for a changed contract only, and rules that cannot be read or are invalid answer `Failed` for it alone. An API whose owner is unknown answers `Unchanged`, nothing read.
- No finding, rule, location or ruleset name crosses the answer.
- Failures, answered `Failed` with their code, never thrown: no contract in Microcks, a contract that cannot be read or is no OpenAPI contract (`ContractNotReadable`, `ContractNotSupported`), rules of the team that cannot be read or are invalid (`AuditRulesNotReadable`, `AuditRulesInvalid`), Microcks not answering for this contract (`MicrocksUnavailable`), no contract in Microcks any more (`ContractNoLongerFound`).

Observed: through the catalogue only, the errors, warnings and dates on the card of the API.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Project the catalogue | #531 AC-01 (team, version, import date), AC-02 (« API commune », « propriétaire inconnu »), AC-03 (REST only), AC-06 (one entry per name, most recent version) |
| Project the catalogue (audit at the pass) | #533 AC-01 (summary dated by the pass, ruleset of the owner team), AC-02 (a changed contract audited again without « Run audit », an unchanged one keeps its summary and date, the common ruleset for a common API), AC-05 (unknown owner: not audited), AC-06 (failure after a successful audit), AC-07 (failure without one) |
| Audit an imported contract | #533 AC-01, AC-02, AC-06, AC-07 |
| Read the catalogue | #533 AC-01, AC-02 (the dated summary on the card), AC-03 (the two numbers and the date only, never the detail), AC-04 (no private data of a team under any filter of the catalogue's list; the page of an API, its operations and the search join it with #534, #535), AC-05 (« pas encore audité »), AC-06, AC-07 (dates of the failure). #531 AC-01, AC-02, AC-03, AC-06; AC-04 (language, theme and header of standalone Foundry), AC-05 (dark to light theme). #532 AC-01 (« Mes API », never the administrators' group), AC-02 (« Communes » and the protocol add up, REST alone offered), AC-03 (date of the last verification), AC-04 (Microcks stopped, « ancienne » strictly beyond seven days), AC-05 (300 ms at the 95th percentile for 500 APIs, Microcks stopped) |
