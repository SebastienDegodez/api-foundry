# Event model — Catalogue

Context: Catalogue (`catalogue`, Supporting), downstream of Test design and Contract governance ([context map](../../architecture/context-map.md)).
Catalogue holds no aggregate: a pass of its projection reads the APIs Microcks imported with their owner, through Test design's published `ApiOwnership`, asks Contract governance's published `AuditImportedContract` for the audit of each contract that changed, and keeps the internal view of the catalogue in the directory the replicas share; the portal reads what the last pass kept and never reads Microcks. It changes nothing upstream.

The detailed behaviour lives in one folder per feature:

| Feature | Commands and queries of this context | Read Models | PRD |
| --- | --- | --- | --- |
| [API catalogue](api-catalogue/README.md) | `ReadProposedContract` (Query, the proposed contract of an API without contract); `ProjectCatalogue` (Command, a pass of the projection, also listing the APIs without contract through Proposal and decision's `ListProposedApis`, through the port `ICatalogueStoreGateway`; audits each changed contract through `AuditImportedContract` and keeps its dated summary only; compares each version a pull request open on a bound repository proposes with the version in force, through Test design's `PullRequestContracts` and Contract governance's `IdentifyContractVersion` and `ClassifyCompatibility`), `ReadCatalogue` (Query, under a filter of scope and protocol, dated by the last pass and stale beyond the threshold of the instance; each card with the dated summary of its audit; with the « Changements récents » panel), `ReadApiChanges` (Query, the « Changements » page of an API) | `InternalCatalogue` (`CatalogueAudit`), `CatalogueViewModel` (`CatalogueAuditViewModel`), `ApiChangesViewModel` | FR-101, FR-102, FR-107, FR-301, NFR-01, NFR-02, NFR-03 |
| [Traffic counts](traffic-counts/README.md) | each pass of the projection, under its lock, then runs Test design's `SumTrafficCounts`; a failure of the catalogue never stops it | none of its own | FR-102, FR-103 |
