# API catalogue

The portal lists every REST API Microcks imported, once per name, with its owner (its team, « API commune » or « propriétaire inconnu ») and its version, dated by their import into Microcks. A person filters it between every API, those of their teams, the common ones and by protocol, and sees when it was last verified, marked « ancienne » beyond the staleness threshold of the instance. The catalogue is a projection: a pass reads the APIs of Microcks and the owner of each, and keeps the internal view of the catalogue; the portal reads what the last pass kept and never reads Microcks itself, so a Microcks stopped leaves the last APIs verified on the page. Before its merge, each version a pull request open on the bound repository of an API proposes is compared with the version in force by `diff.classifier v1`, dated by the pass: the « Changements » page of the API shows each comparison, operation by operation, and the « Changements récents » panel of the catalogue announces it; a pull request closed without a merge withdraws its comparison, a merged one keeps it, « fusionnée le <date> », until the next version; the first version of an API shows « première version, rien à comparer ».

Contexts: Catalogue (new, read only, downstream of Test design and Contract governance); reads Test design's published service `ApiOwnership` ([API ownership](../api-ownership/README.md)), which asks Team context's `IdentifyRepositoryOwner`, unchanged, Test design's published services `PullRequestContracts` (new) and `RetrieveImportedContract`, and Contract governance's published queries `IdentifyContractVersion` (new) and `ClassifyCompatibility`, unchanged ([contract compatibility](../contract-compatibility/README.md)). PRD: FR-101, FR-102, FR-301, NFR-01, NFR-03.

```mermaid
timeline
  title API catalogue
  section Command
    ProjectCatalogue : one pass of the projection, at start then at a fixed interval
  section Query
    ReadCatalogue : the catalogue as the last pass kept it, under the filter chosen, with the « Changements récents » panel
    ReadApiChanges : the « Changements » page of an API, its comparisons as the last pass kept them
  section Read Model
    InternalCatalogue : one entry per API name, its most recent version, its owner, its import date, and the comparisons of the versions proposed
    CatalogueViewModel : the entries the filter keeps, the last verification and whether it is stale, the protocols offered, the recent changes
    ApiChangesViewModel : the comparisons of an API, the most recent first, or its first version
```

## Project the catalogue

Context: Catalogue. Trigger: the projector of the instance (a hosted service), at start and then every `foundry.catalogue.projection-interval` (`PT10M` by default, zero switches it off).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectCatalogue` | — |
| Reads | Query | `ApiOwnership.Imported` (Test design, published) | per REST API: `Api: ApiIdentity`, `Owner: ApiOwner` (teams, common or unknown), `ImportedAt: date?` (when Microcks last imported its main artifact), and its bound repositories (`OwnedApi`, an addition to the published language: the repositories of its Microcks importers, `RepositoryName` of the shared kernel) |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` of the previous pass, for its comparisons, their heads and their prints; none before the first pass |
| Reads | Query | `PullRequestContracts` (Test design, published, new) | per bound repository: the pull requests open (`OpenPullRequest`: `Number: int`, `Address: url`, `Head: text`, the head commit); for one whose head moved since the previous pass only, the files it changes read at its head as plain text (`PullRequestContract`: `Path: text`, `Content: text`); for one compared that is no longer listed open, its outcome (`PullRequestOutcome`: `State: open \| merged \| closed`, `MergedAt: date?`, the merge date the forge gives); behind the port `IRepositoryPullRequestsGateway` (new), one adapter per forge, routed by the forge of the `RepositoryName`; a forge without a gateway, or not answering, is `RepositoryUnavailableException` |
| Reads | Query | `IdentifyContractVersion` (Contract governance, published, new) | per text read at a head: `IdentifiedContract` (`Name: text`, its `info.title`; `Version: text`; `Print: text`, its `ShapePrint`; `Operations: list of IdentifiedOperation (Key: text — VERB /path —, Id: text? — operationId)`); none for a text that is not an OpenAPI 3.x document or is beyond the bounds of the shape |
| Reads | Query | `RetrieveImportedContract` (Test design, published, unchanged) | the text Microcks holds of the version in force |
| Reads | Query | `ClassifyCompatibility` (Contract governance, published, unchanged) | the text in force and the text proposed: `ContractCompatibility`, each change with its verdict of `diff.classifier v1` |
| Reads | Clock | `TimeProvider` | the date of the pass, and of each comparison it makes |
| State change | Read Model | `InternalCatalogue` | entries `CatalogueEntries` (first-class collection, one `CatalogueEntry` per API name): the API served (`ServedApi`: `ApiIdentity`, `ApiProtocol` `REST`), its import (`ApiImport`: `ApiOwner`, `ImportDate?`) and whether its version is the first of its name (`FirstVersion`, new); the date of the pass; the comparisons `VersionComparisons` (new, first-class collection) of `VersionComparison` (new): the API (`ApiName`), `ComparedVersions` (version in force → version proposed), `ProposingPullRequest` (repository, number, address, head commit), `ComparisonPrint` (print in force + print proposed), the date of comparison, `ComparisonState` (proposed, or merged on a date), `OperationChanges` (the changes grouped by operation, its `OperationKey` and its identifier, each with its verdict) |
| Writes | Gateway | `ICatalogueStoreGateway.Write` | `<foundry.decisions.directory>/.catalogue/internal.json`, replaced whole, comparisons included; nothing is written to Microcks nor to the forge |

Rules:

- **REST only.** Microcks offers the catalogue its REST APIs only: an Events (AsyncAPI) service never enters it.
- **One entry per name.** Two services of the same name give one entry, the one `VersionPrecedence` ranks first: dotted numeric versions compared segment by segment (an optional leading `v`, a missing segment read as 0, a pre-release under its release), else the most recent import, else the ordinal text. Its owner and its import date are those of the version kept. Entries are sorted by name, regardless of case.
- **Owner as API ownership tells it.** A repository bound to a team gives that team; a repository no administrator bound, or none, gives « API commune »; a bound repository whose importer failed its last import gives « propriétaire inconnu », never « API commune ».
- **Import date.** The service's Microcks `metadata.lastUpdate`, else `metadata.createdOn`, else none.
- **Public facts only.** Name, version, owner, protocol, import date; no private data of a team.
- **One replica at a time.** A pass runs under the exclusive lock `.catalogue/projection.lock`, taken without waiting; a replica that finds it held skips its pass.
- **Unreadable document.** A document the store cannot read (written by a later version) counts as no catalogue, with a warning; the next pass writes it again.
- **A failed pass changes nothing.** Microcks absent or not answering: the pass writes nothing, the last document stays; the failure is logged, never thrown.
- **Bound repositories only.** The pull requests of a bound repository are read only when an administrator bound it to a team space (access to repositories denied by default): a common API, or one of an unknown owner, has no comparison. The bound repository of an API is the repository of its Microcks importer, not the repository a team space declares at its first launch; the pass is instance-wide, without a team space.
- **Proposed version.** For each pull request open on a bound repository, drafts included, whatever its target branch (one from a fork read at its head commit): a file it changes whose text at its head is an OpenAPI 3.x document naming (`info.title`) an API this repository is the bound repository of; any other text is ignored (a repository never proposes a version of another's API). A text beyond the bounds of the shape is not a proposed version, nor one with the same shape and version as the version in force. One comparison per pair (API, pull request): two pull requests proposing the same API give two comparisons; a pull request changing two files of the same API counts the first by path order.
- **Version in force.** The version of the catalogue entry (`VersionPrecedence`, unchanged) and the text Microcks holds of it, never the file of the pull request's base branch.
- **Comparison.** `ClassifyCompatibility` on the text in force and the text proposed; each change keeps the verdict of `diff.classifier v1` as it is (breaking, compatible, risky for clients), never reclassified; `unavailable` gives a comparison with no change, marked unavailable, never guessed. An operation is named by its `operationId` (« refunds.create ») when the proposed contract (or, for an operation removed, the contract in force) gives one, followed by `VERB /path`; otherwise `VERB /path` alone, as the algorithm names it.
- **Print.** `ShapePrint` (Domain Contract, new): the SHA-256 of the facts of the `ContractShape` and of its `info.version`, in a canonical order; a commit that changes only a description, an example or a comment leaves it unchanged. A head that did not move reads no file.
- **Rules of `VersionComparisons`.** Same `ComparisonPrint`: the comparison and its date stay, nothing is computed again (NFR-03). A print changed, proposed or in force, of a pull request still open: a new comparison dated by the pass replaces the one of the same pull request. A pull request closed without a merge: its comparison is withdrawn. A pull request merged: its comparison is kept, merged on the date the forge gives, until a more recent comparison of the same API replaces it (the next version). A repository not answering, or an outcome the forge cannot tell: its comparisons stay as they are. Microcks not answering: the pass fails and writes nothing (rule above).

Observed: GitHub is read through the Foundry GitHub App with `contents: read` and `pull_requests: read` (`GET /repos/{owner}/{repo}/pulls?state=open`, `/pulls/{number}/files`, `/contents/{path}?ref={head}`, and `/pulls/{number}` for the outcome of a pull request no longer listed open); a file the pull request removes is not read, nor one whose path does not end with `.yaml`, `.yml` or `.json`. Azure DevOps is read with Foundry's token, « Code (Read) » (`GET …/pullrequests?searchCriteria.status=active`, the changes of the last iteration of a pull request, its files at its head commit, and `…/pullrequests/{id}` for its outcome: `active` open, `completed` merged on its `closedDate`, `abandoned` closed; another status, or `completed` without a `closedDate`, tells no outcome and the comparison is kept); a deleted file is not read, nor one whose path does not end with `.yaml`, `.yml` or `.json`. The internal view keeps, per comparison, the API, the forge, repository and number, the address and head of the pull request, both versions and both prints, the date of comparison, the merge date, whether the classification was unavailable, and the changes by operation (`.catalogue/internal.json`); per entry, whether it is the first version of its name.

## Read the catalogue

Context: Catalogue. Trigger: a signed-in person opens the catalogue page of the portal, or changes its filters (`GET /api/portal/catalogue?scope=all|mine|common&protocol=`); no team space is asked.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadCatalogue` | `Filter: CatalogueFilter` (`Scope: CatalogueScope`, « Toutes », « Mes API » with the person's teams, a set of `TeamSpaceId`, or « Communes »; `Protocol: ApiProtocol?`) |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` of the last pass; none before the first one |
| Reads | Setting | `StalenessThreshold` | the staleness threshold of the instance, `foundry.catalogue.stale-after` (`P7D` by default), strictly positive |
| Reads | Clock | `TimeProvider` | the moment of the reading |
| Outcome | Read Model | `CatalogueViewModel` | `Apis: list of CatalogueApiViewModel` (`Api: ApiIdentity`, `Owner: ApiOwner`, `Protocol: text`, `ImportedAt: date?`), the entries the filter keeps; `VerifiedAt: date?` (the date of the last pass), `Age: duration?` (since then, to the whole minute below), `Stale: bool`; `Protocols: ApiProtocols` (those the protocol filter offers); `RecentChanges: list of RecentChangeViewModel` (new: `Api: ApiName`, `CurrentVersion: text`, `ProposedVersion: text`, `Breaking: int`, `ComparedAt: date`), the « Changements récents » panel |

Rules:

- Before the first pass, the catalogue is empty, has no date and is never stale.
- Reading the catalogue never reads Microcks: Microcks stopped, the page keeps the APIs of the last pass.
- **Scope.** « Toutes » keeps every API. « Mes API » keeps an API whose owner names at least one of the person's teams: never a common API nor one of an unknown owner. « Communes » keeps the common APIs only, never one of an unknown owner. The person's teams are the groups of their identity that are team spaces, all of them, never the administrators' group. The catalogue offers these three scopes and no other.
- **Protocol.** A protocol chosen keeps the APIs served with it; none keeps every protocol. Scope and protocol add up. The protocol filter offers the protocols the catalogue knows (`ApiProtocols`: REST alone), whatever the filter and the list; a protocol it does not know keeps no API.
- **Recent changes.** The « Changements récents » panel lists every comparison kept, proposed or merged, the most recent first, one line each « API version in force → version proposed · N cassant · date of comparison » (« acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09 »), « N cassant » always written, 0 included, the date at the day format of the catalogue's dates; it is not filtered by scope nor protocol. A first version is never on it, nor a comparison withdrawn. The entry point `GET /api/portal/catalogue` adds `recentChanges`.
- **Last verification.** The date of the last pass is shown with its age, two units at most (« vérifié il y a 8 min », « 7 j », « 7 j 1 h »). It is stale when the reading comes strictly more than the threshold after the pass (`StalenessThreshold`): at seven days exactly it is not; the page then reads « ancienne · vérifié il y a 7 j 1 h ». The age and the staleness are those of the clock of the instance.

Observed: per API, its name, its version (prefixed with `v` when it starts with a digit), its owner (`team` with its teams, `common` or `unknown`), its protocol and its import date; the date of the last pass (`verifiedAt`), its age in whole minutes (`ageMinutes`), `stale` and the protocols offered (`GET /api/portal/catalogue`); the page shows « payments-team · v2.3.0 », importée le 2026-12-09 à 10:12, its filters « Toutes », « Mes API », « Communes » and the protocol, and « vérifié il y a 8 min », in the language and theme of the person, in standalone Foundry. Per recent change, `api`, `currentVersion`, `proposedVersion`, `breaking` and `comparedAt` (`recentChanges`); the « Changements récents » panel beside the table shows « acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09 », « Aucune version proposée en cours de comparaison pour l'instant. » when there is none, and each line, like the name of each API, opens its « Changements » page.

## Read the changes of an API

Context: Catalogue. Trigger: a signed-in person opens the « Changements » page of an API from the catalogue (`GET /api/portal/apis/{name}/changes`); no team space is asked, as for the catalogue.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadApiChanges` (new) | `Api: ApiName` |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` of the last pass; none before the first one |
| Outcome | Read Model | `ApiChangesViewModel` (new) | `Comparisons: list of VersionComparisonViewModel` (`CurrentVersion: text`, `ProposedVersion: text`, `State: proposed \| merged`, `MergedAt: date?`, `PullRequest: ProposingPullRequestViewModel` (`Repository: text`, `Number: int`, `Address: url`, `Head: text`), `ComparedAt: date`, `Unavailable: bool`, `Operations: list of OperationChangesViewModel` (`Operation: text`, its `operationId` or `VERB /path`; `Key: text`, `VERB /path`; `Changes: list of ApiChangeViewModel` (`Part`, `Location`, `Kind`, `Value`, `Sign`, `Verdict`, as `diff.classifier v1` gives them))), the most recent first; `FirstVersion: bool`; `ImportedAt: date?` |

Rules:

- Reading the page never reads Microcks nor the forge: it shows what the last pass kept.
- **An API the catalogue does not hold.** The page is empty, with no comparison and no first-version message (HTTP 200), as before the first pass: it tells nothing of an API it does not list.
- Each comparison shows « version in force → version proposed » (« v2.4.1 → v3.0.0 »), its state (proposed, with the link of its pull request, or « fusionnée le <date> » at the forge's merge date), its date of comparison at the format of the catalogue's import dates (« comparée le 2026-12-09 à 09:50 ») and, per operation, each change with the verdict of the algorithm (cassant, compatible, risqué pour les clients); the page classifies and reclassifies nothing.
- **First version.** An API with no comparison kept, and whose name Microcks holds in no other version, shows « première version, rien à comparer », dated by its import (`ImportDate`). An API in several versions with no comparison shows an empty list, with no first-version message.

Observed: per comparison, `currentVersion`, `proposedVersion`, `state` (`proposed` or `merged`), `mergedAt`, `pullRequest` (`repository`, `number`, `url`, `head`), `comparedAt`, `unavailable` and `operations` (`operation`, `key`, `changes` with `part`, `location`, `kind`, `value`, `sign`, `verdict`); `firstVersion` and `importedAt` (`GET /api/portal/apis/{name}/changes`). The page, opened from the catalogue, shows « Catalogue › Changements › acme-payments », then per comparison « v2.4.1 → v3.0.0 », « proposée par la pull request n°42 de acme/payments-contracts » linked to it (or « fusionnée le 2026-12-10 à 14:05 »), « comparée le 2026-12-09 à 09:50 », and a table Opération, Changement, Classement: under « refunds.create » (`POST /refunds`), « champ reason retiré de la réponse » cassant and « champ facultatif metadata ajouté à la requête » compatible; under « refunds.get », « PARTIALLY_REFUNDED ajoutée à l'énumération status de la réponse » risqué pour les clients. Without a comparison: « première version, rien à comparer · importée le 2026-12-01 à 08:00 », or « Aucune version proposée de cette API n'est en cours de comparaison. ». The words of a change are chosen from its kind, part, sign and, for a property added to a request, its verdict (« facultatif » when compatible, « obligatoire » when breaking); the verdict itself is the algorithm's.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Project the catalogue | #531 AC-01 (team, version, import date), AC-02 (« API commune », « propriétaire inconnu »), AC-03 (REST only), AC-06 (one entry per name, most recent version) |
| Read the catalogue | #531 AC-01, AC-02, AC-03, AC-06; AC-04 (language, theme and header of standalone Foundry), AC-05 (dark to light theme). #532 AC-01 (« Mes API », never the administrators' group), AC-02 (« Communes » and the protocol add up, REST alone offered), AC-03 (date of the last verification), AC-04 (Microcks stopped, « ancienne » strictly beyond seven days), AC-05 (300 ms at the 95th percentile for 500 APIs, Microcks stopped). #554 AC-03 (« Changements récents »), AC-05 (withdrawn from the panel), AC-06 (kept merged), AC-07 (replaced by the next version), AC-08 (a first version never on the panel) |
| Project the catalogue, comparisons of the versions proposed | #554 AC-01 (a version proposed by an open pull request compared with the version in force, dated by the pass), AC-02 (the verdict of `diff.classifier v1` kept), AC-04 (a new head with an unchanged print not compared again), AC-05 (a pull request closed without a merge withdraws its comparison), AC-06 (a merged one keeps it, merged on the forge's date), AC-07 (until the next comparison of the same API), AC-08 (first version marked), AC-09 (no comparison for a common API) |
| Read the changes of an API | #554 AC-01 (« v2.4.1 → v3.0.0 », changes under their operation, « comparée le »), AC-02 (« risqué pour les clients », no other classification), AC-04 (date unchanged), AC-06 (« fusionnée le <date> »), AC-07, AC-08 (« première version, rien à comparer », dated by its import), AC-09 |
