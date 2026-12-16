# Operation page

From the catalogue, a person opens the page of an API, then the page of one of its operations: the fields of its request, their types written in French (« chaîne », « entier », « nombre », « booléen », « tableau de … », « objet », with the format and the unit the contract declares, « chaîne, date », « entier en centimes »), the rules the contract gives them (required or optional, values, bounds, lengths, pattern, number of items), the card of the API (its team and its version) and the address of its mock in Microcks, to copy. Like every page of the portal, it shows when it was last verified, « ancienne » strictly beyond the staleness threshold of the instance. The page shows what the last pass of the catalogue kept: it never reads Microcks, so a Microcks stopped leaves the last operations verified on the page; no value of the traffic is shown. Beside each field of the body of the request, the page shows in how many calls of recette traffic it appeared, out of the calls of the operation, « 1 102 sur 1 284 appels », « 0 sur 1 284 appels » for a field no call carried, never an alert; an operation nobody called reads « opération non observée », and the card of the API « 12 opérations observées sur 14 », each dated by the pass that counted them and « ancienne » beyond the threshold. Beside its fields, the page lists the services seen calling the operation in that traffic, each with its calls, « checkout-service · 1 284 appels », then the calls of no named caller, « appelant non identifié · 40 appels », or « aucun consommateur vu dans le trafic », dated « vu le 2026-12-09 à 10:20 », never an alert nor a value of the traffic. An operation the version in force does not hold has no page: « Opération introuvable dans la version en vigueur », with a link to the page of its API; nothing is invented. From the page of an operation, a person tries it on the mock of its API, the only target offered, with the request of one of its reviewed examples, read only: Foundry relays the trial to the address of the mock the last pass kept, and nowhere else, then shows the answer of the mock as it is, or « mock injoignable » and no answer; Foundry invents no answer.

Contexts: Catalogue (read only), which asks, through a port of its own whose adapter calls them, Contract governance's published `DescribeContractOperations` (new) for the operations of the text Test design's published `IDesignImportedContractTexts` (the text of its contract, unchanged). For the traffic, the pass asks, through a port of its own (`IOperationTrafficGateway`) whose adapter calls it, Test design's published `IDesignOperationTraffic.CountSince` (new). For the trial, the pass asks, through a port of its own (`IExampleRequestsGateway`) whose adapter calls it, Test design's published `IDesignImportedExampleRequests` (new) for the request of each example Microcks imported, and Catalogue sends the request of the example to the mock of the API through a port of its own (`IMicrocksMocksGateway`). PRD: FR-103, FR-104 (the examples that pre-fill the trial), FR-105 (the address of the mock, the trial on the mock), FR-303 (the services seen calling an operation), NFR-02, NFR-03.

```mermaid
timeline
  title Operation page
  section Command
    ProjectApiOperations : the operations of each API of the catalogue, after ProjectCatalogue in the same pass
  section Query
    IDesignImportedContractTexts : Test design, the text of the contract Microcks holds for an API
    DescribeContractOperations : Contract governance, the operations a contract text describes
    CountOperationTraffic : Test design, the calls of each operation, of each field of its request and of each caller in the window
    IDesignImportedExampleRequests : Test design, the request of each example Microcks imported for an API
    ReadApiOperation : the page of an API, and of one of its operations, as the last pass kept them
    TryExampleOnMock : the trial of a reviewed example of an operation on the mock of its API, relayed by the server
  section Read Model
    CatalogueOperationDescription : per API and version, its operations and the fields of their request
    OperationsTraffic : per API and version, beside its operations, the calls counted of each and of each service calling it, dated by the pass
    ExampleRequests : per API and version, beside its operations, the request of each example a person reviewed
    ApiOperationViewModel : the card, the mock, the last verification, the operations, the operation asked and its trial
    MockAnswerViewModel : the answer of the mock to a trial, as it is
```

## Describe the operations of the APIs

Context: Catalogue. Trigger: each pass of the projection of the catalogue, under its lock, once `ProjectCatalogue` has kept the internal view; a pass whose catalogue failed (Microcks out of reach) describes nothing.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectApiOperations` | — |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` the pass kept: the `ApiIdentity` of each entry, its most recent version |
| Reads | Gateway | `IApiContractTextsGateway.TextOf` (new; its adapter asks Test design's published `IDesignImportedContractTexts`, unchanged) | per entry: `ImportedContractText?` (`Artifact`, `Content`); none when Microcks holds no contract; `MicrocksUnavailable` when Microcks does not answer |
| Reads | Gateway | `IApiContractTextsGateway.Operations` (its adapter `PublishedContractTexts` asks Contract governance's published `IContractOperations.Operations` and translates it field by field) | per text: `CatalogueOperationDescription?` (below); none for a text that is not an OpenAPI 3.x document |
| Reads | Gateway | `IOperationTrafficGateway.CountedUntil` (new; its adapter asks Test design's published `IDesignOperationTraffic.CountSince`, below, for the window of the staleness threshold that ends at the pass) | per API counted: `ObservedApiTraffic` (`Api`, `Operations: list of ObservedOperationTraffic` (`Key`, `Calls`, `Fields: list of ObservedFieldTraffic` (`Field`, `Calls`), `Callers: list of ObservedCallerTraffic` (`Caller`, `Calls`))) |
| Writes | Gateway | `IApiOperationsStoreGateway.Write` (new) | per entry: its `ApiIdentity`, its `CatalogueOperationDescription` and its `OperationsTraffic` (`CountedAt`: the pass, `Operations: list of OperationTraffic` (`Key`, `Calls`, `Fields: list of FieldTraffic` (`Name`, `Calls`), `Consumers: list of ConsumerTraffic` (`Service`, `Calls`), the most calls first, then by name)), one document per API in `<foundry.decisions.directory>/.catalogue/operations/`, or one row of `api_operations` in the SQLite database of the state, replaced whole; nothing is written to Microcks |

Rules:

- **Every REST API of the catalogue**, whatever its owner: an API of no known team has its operations too. An Events or GraphQL API ([API catalogue](../api-catalogue/README.md), #552) has no OpenAPI contract in Microcks: it is never described, and its card offers no « Opérations ».
- **One document per API**, beside the internal view: reading the catalogue never reads the operations, and a page reads only those of its API.
- **The version described.** A document holds the version it describes; the page of an API reads the document of the version in force only.
- **A failure keeps the last description.** No contract in Microcks, a text that cannot be read, is no OpenAPI 3.x document or is too large to describe, Microcks not answering for this contract: the document kept stays as it is, and the other APIs are described; nothing is thrown.

## Keep the requests of the reviewed examples

Context: Catalogue, which reads Test design. Trigger: each pass of `ProjectApiOperations`, for each API it describes, once its operations are read; the requests are written with them, in the same document.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectApiOperations` | — |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` the pass kept: per entry, its examples delivered and those a person reviewed (`ApiExamples`, unchanged) |
| Reads | Gateway | `IExampleRequestsGateway.RequestsOf` (new; its adapter `TestDesignExampleRequests` asks Test design's published `IDesignImportedExampleRequests`, below, and resolves the path of each request with the parameters of its path) | per entry: `list of ImportedExampleRequest` (`Operation: OperationKey`, `Example: text`, `Method`, `Path`, resolved, `Query`, `Headers`, `Body: text?`); `CatalogueMicrocksUnavailable` when Microcks does not answer |
| Reads | Published | `IDesignImportedExampleRequests.RequestsOf` (new, Test design; its adapter reads `GET /api/services/{name}:{version}?messages=true` of Microcks with the service account of Foundry) | per API: `list of PublishedExampleRequest` (`Operation`, `Example`, `Parameters: list of PublishedRequestPart` (`Name`, `Value`), `Headers: list of PublishedRequestPart`, `Body: text?`), as Microcks imported them; none for a version Microcks does not hold |
| Writes | Gateway | `IApiOperationsStoreGateway.Write` | beside the operations and their traffic: `ExampleRequests`, the request of each example a person reviewed (`RequestOfExample`: `Example: ExampleOfOperation`, `Request: ExampleRequest` (`Target: ExampleTarget` (`Method`, `Address: RequestAddress` (`Path`, `Query`)), `Message: ExampleMessage` (`Headers: list of RequestHeader`, `Body: text?`))), `requests` in the document of the API or its row of `api_operations`, replaced whole with them |

Rules:

- **Only the reviewed examples.** A request is kept for an example a person reviewed and a merged pull request delivered, never for one the team's rule accepted, « non relu », nor for an example the catalogue does not know.
- **The path resolved.** A parameter whose name is written `{name}` in the path of the operation is written in place, escaped; every other parameter goes to the query string, in the order Microcks gives them (« POST /payments/pay_31Fz9c/capture », « mode=full »).
- **The headers and the body as imported.** The headers of the example, one value each (several written joined by « , »), and its body as text, none when it has none; nothing is added nor rewritten.
- **Microcks out of reach keeps the requests of before.** The operations and the requests kept before stay as they are for that API, and the other APIs are described; nothing is thrown. A document written before the requests were kept holds none: the trial offers no example until the next pass.

Observed: the trial of an operation on its page (`operation.trial.examples` with their `request`), below; the document of an API (`requests` with `operation`, `example`, `method`, `path`, `query`, `headers` (`name`, `value`), `body`).

## Count the calls of each field of an operation

Test design publishes to the catalogue the calls its traffic counts kept of each operation, of each field of its request and of each service named calling it, as names and numbers only (FR-103, FR-303, NFR-02).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `CountOperationTraffic` (new) | `OldestKept: date`, the start of the window |
| Reads | Repository | `IReplicaTrafficCountsRepository` (unchanged) | per team space, the counts of each replica, summed over the hours that end after the start of the window (`TrafficSum`, unchanged) |
| Outcome | Read Model | `ApiOperationCalls` (new) | per API counted: `Api: ApiIdentity`, `Operations: list of OperationCallCount` (`Operation: text` — `VERB /path` —, `Calls: int`, `Fields: list of FieldCallCount` (`Field: text`, written `parent.child`, `Calls: int`), `Callers: list of CallerCallCount` (`Caller: text`, the name of the service, `Calls: int`)) |

Rules:

- **The body of the request only.** The counts hold the fields of the body of a request and of a response; only those of the request are told. A parameter and a field of the items of an array are not counted: the page writes « non compté ».
- **One team space per API.** An API several team spaces counted keeps the counts of the one that counted the most calls of it, never their sum, which could count a call twice; at equal calls, the first team space in the order of their names.
- **The callers.** A caller is the service the reception named for each call ([Traffic reception](../traffic-reception/README.md)): its client span, else its `Foundry-Caller` header. A call of no named caller is not counted apart: it is one of the calls of the operation no caller covers.
- **The window.** The duration of the staleness threshold (`foundry.catalogue.stale-after`, seven days by default) that ends at the pass; the counts are dated by the pass that counted them, so that a pass that fails leaves them to grow stale.

## Describe the operations of a contract

Context: Contract governance (published in `Foundry.Application.ContractAudits.Published`). Trigger: `ProjectApiOperations`, once per API. Writes nothing.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `DescribeContractOperations` | `Content: text` |
| Reads | Port | `IContractDescriptions` (new) | the text alone, no reference fetched |
| Outcome | Read Model | `ContractDescription` | `Operations: list of DescribedOperation` (`Key: text` — `VERB /path` —, `Id: text?` — `operationId` —, `Group: text?` — its first tag —, `Fields: list of DescribedField` (`Name: text`, `Place: path \| query \| header \| cookie \| body`, `Type: DescribedType` (`Kind: text?`, `Items: text?`, `Format: text?`, `Unit: text?`), `Required: bool`, `Rules: DescribedRules` (`Values: list of text`, `Minimum: DescribedBound?`, `Maximum: DescribedBound?` (`Value: text`, as the contract writes it, `Exclusive: bool`), `MinLength: int?`, `MaxLength: int?`, `Pattern: text?`, `MinItems: int?`, `MaxItems: int?`))) |

Rules:

- **The fields of the request.** The parameters of the path, the query and the headers (those of the path item, then those of the operation, the operation's replacing the path item's of the same place and name), then the properties of the body of its first media type, a property of a property written `parent.child`, one of the items of an array `parent[].child`.
- **The type as the contract declares it.** `type` (the first one that is not `null` when it lists several), the type of the items of an array, `format`, and the unit of the extension `x-unit`: OpenAPI has no keyword for a unit. A schema without `type` that has properties is an object.
- **The rules as the contract writes them.** `required` (of the parameter, or of the object holding the property), `enum`, `minimum` and `maximum` with `exclusiveMinimum` and `exclusiveMaximum` (a boolean in OpenAPI 3.0, a number in 3.1), `minLength`, `maxLength`, `pattern`, `minItems`, `maxItems`; a bound is kept as the text of the contract, never rounded.
- **References.** A local reference (`#/components/…`) is followed, through `allOf` too; a reference to another file, or one that names nothing, leaves its field without type; a recursive schema is read once, the field that refers to it again keeping its type without nested fields. No example and no default value of the contract crosses the answer.
- **Bounded.** A text larger than the bound of the shape of a contract, a body whose fields would exceed a budget proportional to the length of the text, or nested deeper than 64 levels through its references, is refused as too large: the description kept stays.

## Read the page of an API and of an operation

Context: Catalogue. Trigger: a signed-in person opens the page of an API from the catalogue (`GET /api/portal/apis/{name}/operations`), or the page of one of its operations (`GET /api/portal/apis/{name}/operations/{operation}`, by its `operationId`, else by `VERB /path`, its slash escaped in the address); no team space is asked, as for the catalogue.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadApiOperation` (new) | `Api: ApiName`, `Operation: text?` |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` of the last pass: the entry of the API, its version and its owner, and the date of the pass |
| Reads | Gateway | `IApiOperationsStoreGateway.Read` (new) | the `CatalogueOperationDescription` of the version in force |
| Reads | Setting | `StalenessThreshold` | `foundry.catalogue.stale-after` (`P7D` by default), the threshold of the catalogue |
| Reads | Setting | the address of Microcks as the browser reaches it | `foundry.microcks.console-url`, else `foundry.microcks.url` |
| Reads | Clock | `TimeProvider` | the moment of the reading |
| Reads | Gateway | `IApiOperationsStoreGateway.TrafficOf` (new) | the `OperationsTraffic` kept beside the operations of the version in force; none in a document written before the counts were kept |
| Reads | Gateway | `IKeptApiOperationsGateway.RequestsOf` (new) | the `ExampleRequests` kept beside the operations of the version in force, which pre-fill the trial; none in a document written before the requests were kept |
| Outcome | Read Model | `ApiOperationViewModel` (new) | `Api: ApiIdentity`, `Owner: ApiOwner`, `MockAddress: text?` (`MockAddress`, new), `VerifiedAt: date?`, `Stale: bool`, `Operations: list of OperationSummaryViewModel` (`Operation: text`, `Key: text`, `Group: text?`), `Operation: OperationPageViewModel?` (`Operation`, `Key`, `Group`, `Fields: list of CatalogueField`, `Traffic: OperationTrafficViewModel?` (`Observed: bool`, `Calls: int`, `CountedAt: date`, `Age`, `Stale: bool`, `Fields: list of FieldTrafficViewModel` (`Name`, `Calls`), `Consumers: list of ConsumerTrafficViewModel` (`Service`, `Calls`), `Unidentified: int`), `Trial: OperationTrialViewModel?` (`Target: text`, `Examples: list of TryableExampleViewModel`, below)), none on the page of the API; `Traffic: ApiTrafficViewModel?` (`Observed: int`, `Operations: int`, `CountedAt: date`, `Age`, `Stale: bool`) |

Rules:

- Reading the page never reads Microcks: Microcks stopped, the page keeps the operations of the last pass that described them.
- **Mock address.** The address of Microcks as the browser reaches it, then `/rest/`, the name of the API and its version, as Microcks serves its mocks (« https://microcks.acme.internal/rest/acme-payments/2.3.0 »); a space is written `+`, any other character outside the unreserved ones escaped; none when Foundry knows no address of Microcks.
- **Last verification.** The date of the last pass of the catalogue; stale when the reading comes strictly more than the threshold after it (`CatalogueVerification`, `StalenessThreshold`, unchanged): at seven days exactly it is not.
- **Owner.** As the catalogue tells it: its teams, « API commune », or « propriétaire inconnu ».
- **Traffic.** Names and numbers only, never a value the traffic carried. An operation observed shows, for each field of the body of its request, the calls it appeared in, zero for one no call carried, never an alert; an operation of no call counted is « opération non observée », dated; the card counts the operations observed out of those of the version in force. Dated by the pass that counted them, « ancienne » strictly beyond the threshold, as the last verification.
- **Consumers.** The services seen calling the operation in the counts the pass kept, the most calls first, then by name; `Unidentified`, the calls of the operation no named service covers (« appelant non identifié · 40 appels »), counts written before the callers were counted included; none of either for an operation nobody called (« aucun consommateur vu dans le trafic »). Dated by the pass, as the other counts of the page; never an alert, never an address nor a host taken for a name (FR-303, NFR-02, NFR-03).
- **The name of an operation.** Its `operationId`, else `VERB /path`; the page lists the operations of the version in force in the order of the contract.

Refusals:

- `ApiNotInCatalogue` (404): the catalogue of the last pass holds no API of that name.
- `OperationNotFound` (404, « Opération introuvable dans la version en vigueur »): the version in force holds no operation of that name, or no description of it was kept; the page links to the page of the API and shows no field, type nor rule.

Observed: `name`, `version`, `owner` (`kind`, `teams`), `mockUrl`, `verifiedAt`, `stale`, `traffic` (`observed`, `operations`, `countedAt`, `ageMinutes`, `stale`), `operations` (`operation`, `key`, `group`) and `operation` (`operation`, `key`, `group`, `traffic` (`observed`, `calls`, `countedAt`, `ageMinutes`, `stale`, `fields` with `name`, `calls`, `consumers` with `service`, `calls`, and `unidentified`), `fields` with `name`, `place`, `type` (`kind`, `items`, `format`, `unit`), `required`, `rules` (`values`, `minimum`, `maximum` (`value`, `exclusive`), `minLength`, `maxLength`, `pattern`, `minItems`, `maxItems`)), `trial` (`target`, `examples` with `example`, `kind`, `status`, `request` (`method`, `path`, `query`, `headers`, `body`)), null when Foundry knows no Microcks) (`GET /api/portal/apis/{name}/operations[/{operation}]`). The page, opened from the « Opérations » of an API in the catalogue, shows « Catalogue › acme-payments › remboursements », the operations of the API grouped by their group, then for refunds.create its key « POST /refunds » and a table Champ, Type, Règle: « paymentId · chaîne · requis », « amount · entier en centimes · requis · de 1 à 99 999 999 », « currency · chaîne · requis · parmi EUR, USD, GBP », « reason · chaîne · facultatif · 140 caractères au plus »; beside it the card « payments-team · version 2.3.0 », « vérifié le 2026-12-09 10:40 » (« · ancienne » once stale), and the address of the mock with its « Copier » button, which puts it in the clipboard exactly as shown. An operation absent of the version in force reads « Opération introuvable dans la version en vigueur » with a link to the page of its API.

## Try an example on the mock

Context: Catalogue. Trigger: on the page of an operation, a signed-in person chooses one of the examples its trial offers and clicks « Essayer » (`POST /api/portal/apis/{name}/operations/{operation}/examples/{example}/try`, no body); no team space is asked, as for the page. Writes nothing in Foundry.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `TryExampleOnMock` (new) | `Api: ApiName`, `Operation: text` (its `operationId`, else `VERB /path`), `Example: text`; neither an address nor a body |
| Reads | Gateway | `IKeptCatalogueGateway` | the `InternalCatalogue` of the last pass: the entry of the API, its version in force and its examples a person reviewed |
| Reads | Gateway | `IKeptApiOperationsGateway` | the operation asked in the version in force, and the request kept of each of its reviewed examples (`ImportedExampleRequest`: `Method`, `Path`, `Query`, `Headers`, `Body: text?`) |
| Reads | Setting | `Uri?`, the address of Microcks as the server reaches it | `foundry.microcks.url` |
| Sends | Gateway | `IMicrocksMocksGateway.SendAsync` (new; its adapter `MicrocksMocks` calls Microcks) | the address of the mock of the API (`MockAddress` of `foundry.microcks.url`, « https://microcks.acme.internal/rest/acme-payments/2.3.0 ») and the request of the example; answers `MockAnswer` (`Status: int`, `MediaType: text?`, `Body: text`) |
| Outcome | Read Model | `MockAnswerViewModel` (new) | `Status: int`, whatever it is, `MediaType: text?`, `Body: text`, unchanged |

Rules:

- **The mock, the only target.** The trial goes to the mock of the API, the address the last pass kept, under `/rest/{api}/{version}`, and to no other address: neither the recette, nor the production, nor an address written by hand; the path of the request never leaves the mock (no `..`, no absolute address).
- **The trial on the page.** `ReadApiOperation` gives the page of an operation its trial, `Trial: OperationTrialViewModel?` (`Target: text`, the address of the mock as the browser reaches it, `Examples: list of TryableExampleViewModel` (`Example`, `Kind`: `nominal` or `error`, `Status: text?`, `Request: ExampleRequestViewModel` (`Method`, `Path`, `Query`, `Headers`, `Body: text?`))); none when Foundry knows no address of Microcks. It offers the examples a person reviewed whose request the last pass kept, never one of the team's rule, « non relu »; the request is shown read only.
- **Pre-filled by a reviewed example.** The request sent is the one kept of the example chosen, unchanged; nothing is written by hand.
- **The answer as it is.** The status, the media type and the body of the mock, an error status included (« unsupported_currency », 422), never rewritten; Foundry serves and makes no answer.
- **A mock out of reach.** Connection refused, unknown host, delay passed or an answer beyond the bound read: « mock injoignable » and no answer.

Refusals:

- `ApiNotInCatalogue` (404): the catalogue of the last pass holds no API of that name.
- `OperationNotFound` (404): the version in force holds no operation of that name.
- `ExampleNotTryable` (404, new): the example is unknown, was not reviewed by a person, or has no request kept.
- `MockAddressUnknown` (404, new): Foundry knows no address of Microcks (`foundry.microcks.url`).
- `MockUnreachable` (502, no body, new): the mock did not answer; the page shows « mock injoignable » and no answer.

Observed: `operation.trial` (`target`, `examples` with `example`, `kind`, `status`, `request` (`method`, `path`, `query`, `headers`, `body`)) on `GET /api/portal/apis/{name}/operations/{operation}`; `status`, `mediaType`, `body` on `POST /api/portal/apis/{name}/operations/{operation}/examples/{example}/try`, `502` without body when the mock does not answer. On the page of refunds.create of acme-payments v2.3.0, the panel « Essayer » shows the target « https://microcks.acme.internal/rest/acme-payments/2.3.0 » as text, no field to fill in, and lists « remboursement-nominal », never « remboursement-partiel », « non relu »; « remboursement-nominal » pre-fills the trial with paymentId pay_31Fz9c, amount 4990 (entier en centimes) and currency EUR, read only; « Essayer » shows the answer of the mock as it is, the refund rf_1042 at the status « pending », or « unsupported_currency » for « devise-inconnue »; a mock that does not answer gives « mock injoignable » and no answer.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Describe the operations of the APIs | #534 AC-01, AC-03, AC-07 |
| Keep the requests of the reviewed examples | #538 AC-01 (the request of a reviewed example pre-fills the trial), AC-04 (never the request of an example « non relu ») |
| Describe the operations of a contract | #534 AC-01 (fields, types, required, values, bounds, lengths), AC-07 (number, boolean, array, object, format, unit) |
| Count the calls of each field of an operation | #541 AC-01 (calls of each field out of the total), AC-02 (never a value of the traffic), AC-04 (the window of the threshold), AC-05 (« 0 sur 1 284 appels »); #553 AC-01 (the calls of each caller), AC-04 (names and numbers only), AC-05 (the window of 7 days) |
| Read the page of an API and of an operation | #541 AC-01, AC-03 (« 12 opérations observées sur 14 »), AC-04 (« ancienne » strictly beyond seven days), AC-05, AC-06 (« opération non observée », dated); #534 AC-01 (no value of the traffic), AC-02 (card and mock address, copied as shown), AC-03 (« propriétaire inconnu »), AC-04 (« vérifié le »), AC-05 (Microcks stopped, « ancienne » strictly beyond seven days), AC-06 (« Opération introuvable dans la version en vigueur », link to the page of the API), AC-07; #533 AC-04 (no private data of a team on the page of an operation); #553 AC-01 (« checkout-service · 1 284 appels », « vu le 2026-12-09 à 10:20 »), AC-02 (loyalty-batch named by its header), AC-03 (« appelant non identifié · 40 appels »), AC-04 (no value nor private context of the calling team), AC-05 (« aucun consommateur vu dans le trafic ») |
| Try an example on the mock | #538 AC-01 (the request of a reviewed example, read only, sent to the mock, its answer as it is), AC-02 (the mock of the API, the only target), AC-03 (« mock injoignable », no answer), AC-04 (only the reviewed examples pre-fill the trial, never one « non relu ») |
