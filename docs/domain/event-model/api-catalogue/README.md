# API catalogue

The portal lists every REST API Microcks imported, once per name, with its owner (its team, « API commune » or « propriétaire inconnu ») and its version, dated by their import into Microcks. The catalogue is a projection: a pass reads the APIs of Microcks and the owner of each, and keeps the internal view of the catalogue; the portal reads what the last pass kept and never reads Microcks itself.

Contexts: Catalogue (new, read only, downstream of Test design); reads Test design's published service `ApiOwnership` ([API ownership](../api-ownership/README.md)), which asks Team context's `IdentifyRepositoryOwner`, unchanged. PRD: FR-101, FR-102, NFR-01.

```mermaid
timeline
  title API catalogue
  section Command
    ProjectCatalogue : one pass of the projection, at start then at a fixed interval
  section Query
    ReadCatalogue : the catalogue as the last pass kept it
  section Read Model
    InternalCatalogue : one entry per API name, its most recent version, its owner, its import date
    CatalogueViewModel : the entries of the catalogue
```

## Project the catalogue

Context: Catalogue. Trigger: the projector of the instance (a hosted service), at start and then every `foundry.catalogue.projection-interval` (`PT10M` by default, zero switches it off).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectCatalogue` | — |
| Reads | Query | `ApiOwnership.Imported` (Test design, published) | per REST API: `Api: ApiIdentity`, `Owner: ApiOwner` (teams, common or unknown), `ImportedAt: date?` (when Microcks last imported its main artifact) |
| Reads | Clock | `TimeProvider` | the date of the pass |
| State change | Read Model | `InternalCatalogue` | entries `CatalogueEntries` (first-class collection, one `CatalogueEntry` per API name): the API served (`ServedApi`: `ApiIdentity`, `ApiProtocol` `REST`) and its import (`ApiImport`: `ApiOwner`, `ImportDate?`); the date of the pass |
| Writes | Gateway | `ICatalogueStoreGateway.Write` | `<foundry.decisions.directory>/.catalogue/internal.json`, replaced whole |

Rules:

- **REST only.** Microcks offers the catalogue its REST APIs only: an Events (AsyncAPI) service never enters it.
- **One entry per name.** Two services of the same name give one entry, the one `VersionPrecedence` ranks first: dotted numeric versions compared segment by segment (an optional leading `v`, a missing segment read as 0, a pre-release under its release), else the most recent import, else the ordinal text. Its owner and its import date are those of the version kept. Entries are sorted by name, regardless of case.
- **Owner as API ownership tells it.** A repository bound to a team gives that team; a repository no administrator bound, or none, gives « API commune »; a bound repository whose importer failed its last import gives « propriétaire inconnu », never « API commune ».
- **Import date.** The service's Microcks `metadata.lastUpdate`, else `metadata.createdOn`, else none.
- **Public facts only.** Name, version, owner, protocol, import date; no private data of a team.
- **One replica at a time.** A pass runs under the exclusive lock `.catalogue/projection.lock`, taken without waiting; a replica that finds it held skips its pass.
- **Unreadable document.** A document the store cannot read (written by a later version) counts as no catalogue, with a warning; the next pass writes it again.
- **A failed pass changes nothing.** Microcks absent or not answering: the pass writes nothing, the last document stays; the failure is logged, never thrown.

## Read the catalogue

Context: Catalogue. Trigger: a signed-in person opens the catalogue page of the portal (`GET /api/portal/catalogue`); no team space is asked.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadCatalogue` | — |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` of the last pass; none before the first one |
| Outcome | Read Model | `CatalogueViewModel` | `Apis: list of CatalogueApiViewModel` (`Api: ApiIdentity`, `Owner: ApiOwner`, `Protocol: text`, `ImportedAt: date?`) |

Rules:

- Before the first pass, the catalogue is empty.
- Reading the catalogue never reads Microcks.
- The date of the pass is not shown.

Observed: per API, its name, its version (prefixed with `v` when it starts with a digit), its owner (`team` with its teams, `common` or `unknown`), its protocol and its import date (`GET /api/portal/catalogue`); the page shows « payments-team · v2.3.0 », importée le 2026-12-09 à 10:12, in the language and theme of the person, in standalone Foundry.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Project the catalogue | #531 AC-01 (team, version, import date), AC-02 (« API commune », « propriétaire inconnu »), AC-03 (REST only), AC-06 (one entry per name, most recent version) |
| Read the catalogue | #531 AC-01, AC-02, AC-03, AC-06; AC-04 (language, theme and header of standalone Foundry), AC-05 (dark to light theme) |
