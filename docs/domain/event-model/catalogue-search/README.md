# Catalogue search

From the search of the top bar, a person finds an API, an operation or a field of the catalogue by a word of its name and goes straight to its page: the page of the API, or the page of the operation that holds the field. The search knows only what the last pass of the catalogue kept for everyone, the names of the APIs, of their operations and of the fields of their request; never a dictionary, a memory, a rule, the detail of an audit nor a value of the traffic of a team. A private term and a term found nowhere get the same empty answer. The search follows the pass of the projector that sees an import, at most 15 minutes after it, without a restart.

Contexts: Catalogue (read only), which reads its own internal view and the operations the pass described for each API ([Operation page](../operation-page/README.md)), unchanged. PRD: FR-106, FR-101, FR-103, NFR-02.

```mermaid
timeline
  title Catalogue search
  section Query
    SearchCatalogue : the APIs, operations and fields whose names hold the words typed
  section Read Model
    CatalogueIndex : in memory, the names of the last pass and the positions of their words
    CatalogueSearchViewModel : at most 50 results, each typed API, operation or field with its API, and their total
```

## Search the catalogue

Context: Catalogue. Trigger: a signed-in person types a text in the search of the top bar (`GET /api/portal/search?q=…`); no team space is asked, as for the catalogue.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `SearchCatalogue` (new) | `Text: text` |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` of the last pass: each entry, its version and its owner, and the date of the pass |
| Reads | Gateway | `IApiOperationsStoreGateway.Read` | per API with a contract, the `CatalogueOperationDescription` of the version in force: the names of its operations and of the fields of their request |
| Outcome | Read Model | `CatalogueIndex` (new, in memory) | the names found (`SearchHit`: the entry of the API, the operation and the field, none for the API itself), and for each word the positions of the names that hold it |
| Outcome | Read Model | `CatalogueSearchViewModel` (new) | `Results: list of CatalogueSearchResultViewModel` (`Kind: Api \| Operation \| Field`, `Api: ApiIdentity`, `Owner: ApiOwner`, `Operation: text?`, `Field: text?`), `Total: int` |

Rules:

- **What is searched.** The name of each API of the catalogue, the name of each of its operations (as its page names it: its `operationId`, else `VERB /path`) and the name of each field of their request. Nothing else: no description, no example, no value of the traffic, nothing of a team space. An API without contract is found by its name alone.
- **Words.** A name and the text typed are cut into words on any character that is neither a letter nor a digit (- . _ / and the spaces among them) and at the capitals of a camelCase name (`refundId` → refund, id; `HTTPStatus` → http, status); accents and case are ignored (« RÉFUND » is refund).
- **A match.** Each word typed starts a word of the name; every word typed must match (« refunds get » finds refunds.get alone). A text without a word finds nothing.
- **Order.** The APIs, then the operations, then the fields; within each, the name whose words are exactly those typed first, then by name in alphabetical order, case ignored.
- **At most 50.** The first 50 results are shown, with the total found; the page then reads « 50 résultats sur 60 : précisez la recherche ».
- **Fresh after each pass.** The index is kept in memory with the date of the pass it was built from, and built again at the first search after a new pass of the projector, without a restart: an operation added by an import is found, one removed is no longer found, at most 15 minutes after the import (the interval of the projector). It is built again too when an API whose operations the pass had not described yet when it was built has them.
- **Same answer for a private or an unknown term.** An empty answer is `{"results":[],"total":0}`, the text typed never repeated: nothing tells a term of a team from a term found nowhere.

Observed: `results` (`kind`: `api`, `operation` or `field`, `api`, `version`, `owner` (`kind`, `teams`), `operation`, `field`) and `total` (`GET /api/portal/search?q=…`). In the top bar, under the screens and before the APIs of Microcks, « acme-payments · payments-team · version 2.1.0 » (API), « refunds.get · acme-payments » (Opération), « refundId dans refunds.get · acme-payments » (Champ); « Aucun résultat pour « xyzzy » » when nothing is found. Choosing an API opens the catalogue on the page of the API, an operation or a field on the page of the operation.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Search the catalogue | #535 AC-01 (an API by a word of its name, with its team and its version, leading to its page), AC-02 (the operations and fields with their API, leading to the page of the operation), AC-03 (« Aucun résultat pour « … » », the same answer for a private and an unknown term), AC-04 (the index built again after the pass that sees an import), AC-05 (words, case and accents), AC-06 (order), AC-07 (at most 50, with the total) |
