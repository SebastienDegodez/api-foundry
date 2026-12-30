# Operation page

From the catalogue, a person opens the page of an API, then the page of one of its operations: the fields of its request, their types written in French (« chaîne », « entier », « nombre », « booléen », « tableau de … », « objet », with the format and the unit the contract declares, « chaîne, date », « entier en centimes »), the rules the contract gives them (required or optional, values, bounds, lengths, pattern, number of items), the fields of each of its responses the same way, the card of the API (its team and its version) and the address of its mock in Microcks, to copy. Like every page of the portal, it shows when it was last verified, « ancienne » strictly beyond the staleness threshold of the instance. The page shows what the last pass of the catalogue kept: it never reads Microcks, so a Microcks stopped leaves the last operations verified on the page; no value of the traffic is shown. Beside each field of the body of the request, the page shows in how many calls of recette traffic it appeared, out of the calls of the operation, « 1 102 sur 1 284 appels », « 0 sur 1 284 appels » for a field no call carried, never an alert; an operation nobody called reads « opération non observée », and the card of the API « 12 opérations observées sur 14 », each dated by the pass that counted them and « ancienne » beyond the threshold. Beside its fields, the page lists the services seen calling the operation in that traffic, each with its calls, « checkout-service · 1 284 appels », then the calls of no named caller, « appelant non identifié · 40 appels », or « aucun consommateur vu dans le trafic », dated « vu le 2026-12-09 à 10:20 », never an alert nor a value of the traffic. An operation the version in force does not hold has no page: « Opération introuvable dans la version en vigueur », with a link to the page of its API; nothing is invented.

Contexts: Catalogue (read only), which asks, through a port of its own whose adapter calls them, Contract governance's published `DescribeContractOperations` (new) for the operations of the text Test design's published `IDesignImportedContractTexts` (the text of its contract, unchanged). For the traffic, the pass asks, through a port of its own (`IOperationTrafficGateway`) whose adapter calls it, Test design's published `IDesignOperationTraffic.CountSince` (new). PRD: FR-103, FR-104 (an example reviewed pre-fills the trial), FR-105 (the address of the mock, the trial on the mock), FR-303 (the services seen calling an operation), NFR-02, NFR-03.

```mermaid
timeline
  title Operation page
  section Command
    ProjectApiOperations : the operations of each API of the catalogue, after ProjectCatalogue in the same pass
  section Query
    IDesignImportedContractTexts : Test design, the text of the contract Microcks holds for an API
    DescribeContractOperations : Contract governance, the operations a contract text describes
    CountOperationTraffic : Test design, the calls of each operation, of each field of its request and of each caller in the window
    ImportedExampleRequests : Test design, the request of each example Microcks imported for a version of an API
    ReadApiOperation : the page of an API, and of one of its operations, as the last pass kept them
    EventOperations : Test design, the operations Microcks serves for an Events API
    IDesignEventMocks : Test design, the examples Microcks holds for an Events API and how it sends them
    IDesignGraphQl : Test design, the queries and mutations Microcks serves for a GraphQL API, its schema and the examples of its mock
    IContractGraphQl : Contract governance, the types a GraphQL schema text describes
    IDesignGrpc : Test design, the methods Microcks serves for a gRPC service, the contract it holds and the examples of its mock
    IContractGrpc : Contract governance, the methods, the messages and the enumerations a gRPC contract describes
    ListGraphQlOperations : the queries, the mutations and the subscriptions of a GraphQL API
    ReadGraphQlOperation : a query or a mutation of a GraphQL API, its arguments, the types of its result, its call and the examples of its mock
    ListGrpcMethods : the methods of a gRPC service, which come in a stream
    ReadGrpcMethod : a method of a gRPC service, its messages, what the mock serves of its stream, its command and the examples of its mock
    DownloadContract : the contract in force of an API as a file, its text unchanged
    TryExampleOnMock : the trial of a reviewed example of an operation on the mock of its API, relayed by the server
  section Read Model
    CatalogueOperationDescription : per API and version, its operations, the fields of their request and of their responses
    OperationsTraffic : per API and version, beside its operations, the calls counted of each and of each service calling it, dated by the pass
    ApiOperationViewModel : the card, the mock, the last verification, the operations, the operation asked
    MockAnswerViewModel : the answer of the mock, as it is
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

- **Every REST API of the catalogue**, whatever its owner: an API of no known team has its operations too. A GraphQL API ([API catalogue](../api-catalogue/README.md)) is described by the queries and mutations Microcks serves for it, beside [its schema](#describe-the-schema-of-a-graphql-api), never by a field of this description. A gRPC service is described by its methods, beside [its contract](#describe-the-contract-of-a-grpc-service). An Events API is described by the operations Microcks serves for it (slice below), never by a field.
- **One document per API**, beside the internal view: reading the catalogue never reads the operations, and a page reads only those of its API.
- **The version described.** A document holds the version it describes; the page of an API reads the document of the version in force only.
- **A failure keeps the last description.** No contract in Microcks, a text that cannot be read, is no OpenAPI 3.x document or is too large to describe, Microcks not answering for this contract: the document kept stays as it is, and the other APIs are described; nothing is thrown.

## Keep the requests of the reviewed examples

Context: Catalogue, reading Test design. Trigger: the same pass of `ProjectApiOperations`, once `ProjectApiExamples` kept on each entry the examples a merged pull request delivered.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectApiOperations` (unchanged) | — |
| Reads | Gateway | `IExampleRequestsGateway.RequestsOf` (new; its adapter `TestDesignExampleRequests` asks Test design's published `IDesignImportedExampleRequests`, new) | per API described: `ImportedExampleRequest` (`Operation: text` — `VERB /path` —, `Example: text`, `Method: text`, `Path: text`, `Query: text`, `Headers: map of text`, `Body: text`) |
| Reads | Gateway | Test design: `IMicrocksExampleRequestsGateway.RequestsOf` (new; adapter `MicrocksRestExampleRequests`, read only, with the read-only service account) | the messages of the REST service of the API (`GET /api/services/{name}:{version}?messages=true`): by operation, the name of each request and response pair, its parameters, its headers and its body, and the status and the body of its response (`ResponseStatus`, `ResponseBody`) |
| Writes | Gateway | `IApiOperationsStoreGateway.Write` (extended) | beside the operations and their traffic, `Requests: list of ImportedExampleRequest`, those of the reviewed examples only, each with `Response: ImportedExampleResponse?` (`Status: text`, `Body: text`), written last and only when Microcks gives a status |

Rules:

- **Reviewed examples only.** The request of an example a person reviewed is kept; that of an example the team's rule accepted, « non relu », never is.
- **The path as the example writes it.** Microcks lists the parameters of the path among those of the query: the path template of the operation (`/payments/{paymentId}/capture`) takes each parameter it names, escaped, and the others make the query string (`ExampleRequestPath` of a `RequestPathTemplate` and `ExampleRequestParameters`, Test design).
- **A failure keeps the last requests.** An API whose contract cannot be described keeps its document, requests included; Microcks not answering for the requests keeps those kept before. No page reads Microcks.
- **Whether a mock answers.** The same reading of Microcks tells, for each operation, whether it holds at least one example of it, whoever wrote it (`Mocked`, unknown until Microcks answered once). It tells too whether one of them was reviewed and delivered (`Reviewed`), kept as before while the deliveries are not read whole. [Contract scores](../contract-score/README.md#read-what-foundry-and-microcks-add) counts both, with what the pass keeps for the version itself: its last comparison with its traffic (`Compared`) and whether the change from the version before was told (`ChangesTold`). The page shows neither.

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
- **The fields of the responses.** The properties of the first media type of each response are described the same way, by
  status, within a budget of their own (100,000 fields for a contract), those of one item, named `[].child`, when the response
  is a list. Beside them, `Answers: list of DescribedAnswer` (`Status: text`, `Description: text?`, `Type: DescribedType?`,
  `Readable: bool`), one per response declared: no `Type` for a response without content; not `Readable` for one of which a part
  is in another file, that writes a key twice, is nested too deep or comes once the budget is spent. The other responses, and the request, are still described.
- **The type as the contract declares it.** `type` (the first one that is not `null` when it lists several), the type of the items of an array, `format`, and the unit of the extension `x-unit`: OpenAPI has no keyword for a unit. A schema without `type` that has properties is an object.
- **The rules as the contract writes them.** `required` (of the parameter, or of the object holding the property), `enum`, `minimum` and `maximum` with `exclusiveMinimum` and `exclusiveMaximum` (a boolean in OpenAPI 3.0, a number in 3.1), `minLength`, `maxLength`, `pattern`, `minItems`, `maxItems`; a bound is kept as the text of the contract, never rounded.
- **The accesses.** `security` of the operation, else that of the contract, each access by the type of its scheme and what tells it apart
  (`http bearer`, `apiKey header X-Api-Key`, `oauth2`), those asked for together joined by ` + `; one the contract does not define keeps
  its name (`undefined partner`). `SecurityOptional: bool` keeps that the list also holds an access that asks for nothing.
- **References.** A local reference (`#/components/…`) is followed, through `allOf` too; a reference to another file, or one that names nothing, leaves its field without type; a recursive schema is read once, the field that refers to it again keeping its type without nested fields. 
- **What the contract says of a field.** Beside its type and its rules, `Meaning: DescribedMeaning?` (`Description: text?`,
  `Default: text?`, `Example: text?`, `Deprecated: bool`), none when the contract says none of them. The closest wins: beside the
  reference to the parameter, on it, beside the reference to its schema, then of what it names, through `allOf`. The example is `example`, else the first of
  `examples`. A value is kept as the contract writes it, a list or an object as JSON, `null` said; one left blank says nothing,
  one over 10,000 characters is left out. Beyond 1,000,000 characters of these texts for the requests of a contract, or for its
  responses, a field keeps its type and its rules and its texts are left out.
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
| Outcome | Read Model | `ApiOperationViewModel` (new) | `Api: ApiIdentity`, `Owner: ApiOwner`, `MockAddress: text?` (`MockAddress`, new), `VerifiedAt: date?`, `Stale: bool`, `Operations: list of OperationSummaryViewModel` (`Operation: text`, `Key: text`, `Group: text?`), `Operation: OperationPageViewModel?` (`Operation`, `Key`, `Group`, `Fields: list of CatalogueField`, `Traffic: OperationTrafficViewModel?` (`Observed: bool`, `Calls: int`, `CountedAt: date`, `Age`, `Stale: bool`, `Fields: list of FieldTrafficViewModel` (`Name`, `Calls`), `Consumers: list of ConsumerTrafficViewModel` (`Service`, `Calls`), `Unidentified: int`)), none on the page of the API; `Traffic: ApiTrafficViewModel?` (`Observed: int`, `Operations: int`, `CountedAt: date`, `Age`, `Stale: bool`) |

Rules:

- Reading the page never reads Microcks: Microcks stopped, the page keeps the operations of the last pass that described them.
- **Mock address.** The address of Microcks as the browser reaches it, then `/rest/`, the name of the API and its version, as Microcks serves its mocks (« https://microcks.acme.internal/rest/acme-payments/2.3.0 »); a space is written `+`, any other character outside the unreserved ones escaped; none when Foundry knows no address of Microcks.
- **Last verification.** The date of the last pass of the catalogue; stale when the reading comes strictly more than the threshold after it (`CatalogueVerification`, `StalenessThreshold`, unchanged): at seven days exactly it is not.
- **Owner.** As the catalogue tells it: its teams, « Sans propriétaire », or « propriétaire inconnu ». The page of an API without owner says so and gives its four facts alone, without tab nor action; that of its operations is refused ([API ownership](../api-ownership/README.md#an-api-without-owner)).
- **Traffic.** Names and numbers only, never a value the traffic carried. An operation observed shows, for each field of the body of its request, the calls it appeared in, zero for one no call carried, never an alert; an operation of no call counted is « opération non observée », dated; the card counts the operations observed out of those of the version in force. Dated by the pass that counted them, « ancienne » strictly beyond the threshold, as the last verification. Of a REST API only: Foundry does not read the traffic of an Events, GraphQL or gRPC API, whose page, on screen and in Markdown, gives no count, never « 0 opération observée ».
- **Consumers.** The services seen calling the operation in the counts the pass kept, the most calls first, then by name; `Unidentified`, the calls of the operation no named service covers (« appelant non identifié · 40 appels »), counts written before the callers were counted included; none of either for an operation nobody called (« aucun consommateur vu dans le trafic »). Dated by the pass, as the other counts of the page; never an alert, never an address nor a host taken for a name (FR-303, NFR-02, NFR-03).
- **Authentication.** Under its description, the accesses that open the operation, in words: « Clé dans l'en-tête X-Api-Key ou Jeton porteur (en-tête Authorization) », « et » between those asked for together, « ou aucune » last when the operation also opens without any, « Aucune authentification » when the contract asks for none. A description kept before the accesses were read says « Pas encore connue », never that there is none; one kept before the optional access was read says « ou aucune » from the next pass on; an operation of an Events API, whose accesses are never read, says nothing. No secret is asked for, kept or shown (NFR-P04). Beside the address of the mock, the page says that the mock does not check the value of the authentication, once the operation asks for one (it may still answer 401 when none is sent). The Markdown and the tool of the agent say the same words.
- **Responses.** Each response the contract declares, in its order: its status, its description, what it carries, then its fields with their type and rules, those of one item for a list (« Liste, chaque élément : objet »), named without the list. « Aucun contenu » is said only of a response declared without content; one Foundry could not read says so. One response is open at a time, the first successful one that has fields at first. A catalogue kept before this was read knows the statuses alone: the page says that the next pass reads the rest. The Markdown and the tool of the agent say the same responses, and a partner reads them without what the owner team masks ([Masks on an API for its partners](../partner-masks/README.md)).
- **Meaning of the fields.** Under each field of the request and of the responses, what the contract says of it: its description
  as plain text, three lines of it until the person opens the rest, « Par défaut : EUR », « Exemple du contrat : USD », never
  mistaken for a reviewed example; « Abandonné » beside its name. A field the contract says nothing of has no such line. A
  catalogue kept before this was read says that the next pass reads it. The Markdown and the tool of the agent say the same, and
  a partner reads neither what is said of a masked field nor a text that names one.
- **The name of an operation.** Its `operationId`, else `VERB /path`; the page lists the operations of the version in force in the order of the contract.
- **Opened in Microcks.** Once Foundry knows a Microcks, the card of the mock leads to the operation in its console, in a new tab: on the example of the tab chosen when the last pass read it there, else on the operation unfolded. Microcks gives the curl command of each example: Foundry never writes one. The address (`MicrocksPage`) is written in one place, from `foundry.microcks.console-url`, else `foundry.microcks.url`; it follows the console of the current Microcks, whose sign-in stays its own. A partner reads neither the link nor the address.
- **Request and response of an example.** Each reviewed example of the operation carries `Exchange: ExampleExchangeViewModel?` (`Request: text`, `Status: text?`, `Response: text?`), the bodies Microcks imported from the example delivered, as written, never a value of the traffic; none for an example of the team's rule, or one whose request the last pass did not keep. The page shows one tab per reviewed example, named by the example and, for an error, its status (« montant-trop-eleve · 422 »), the first four then « +2 »; under the tab, the request and the response side by side, then the facts of the example in chips (« ✓ Rejoué dans Microcks », its technique, « Valeurs vues dans le trafic de recette » for values taken from the traffic, its reviewer).
- **Card of the API.** As the mock-up lists it, term by term: its owner; its contract, `Repository: text?`, the repository bound to a team that carries it (the first one its importer reads, kept on the entry by the pass as `ImportOrigin`), and its version in force (« acme/payments-contracts · v2.3.0 », the version alone for an API whose importer reads no bound repository); its operations observed, dated; the dated summary of its last audit; the date of the last pass, « ancienne » once stale. A dash for the traffic and the audit of an Events, GraphQL or gRPC API, which Foundry never reads. Facts only, never a verdict.
- **Divergences of the operation.** The card of its fields carries its contract / traffic divergences as the pass counted them for the operation, dated as those of its API: « 0 écart contrat / trafic · vérifié il y a 2 h », its divergences counted with those its team accepted apart, or « pas de trafic observé » when the API or the operation was not observed. Never « conforme », never a verdict (rule of the owner, 2026-12-08).
- **Fields added by the version in force.** The operation carries `Added: AddedFieldsViewModel?` (`Version: text`, `Fields: list of AddedFieldViewModel` (`Place`, `Name`)): the properties and parameters the merged comparison that delivered the version in force added to its request (`VersionComparisons`, kept until the next version is proposed), named as its fields name them (`body`, `lines[].sku`); none when no kept comparison delivered the version in force. The page writes its version beside such a field (« v2.3.0 »).

Refusals:

- `ApiNotInCatalogue` (404): the catalogue of the last pass holds no API of that name; for an operation, also when the API is only proposed. The page of an operation of such an API says « Opération introuvable dans la version en vigueur » with the card of the API and a link to its page.
- `OperationNotFound` (404, « Opération introuvable dans la version en vigueur »): the version in force holds no operation of that name, or no description of it was kept; the page links to the page of the API and shows no field, type nor rule.

Observed: `name`, `version`, `owner` (`kind`, `teams`), `mockUrl`, `verifiedAt`, `stale`, `traffic` (`observed`, `operations`, `countedAt`, `ageMinutes`, `stale`), `operations` (`operation`, `key`, `group`) and `operation` (`operation`, `key`, `group`, `responses` (the statuses of the responses the contract declares, as written, `null` in a description kept before they were read, FR-503), `answers` (what each of them carries: `status`, `description`, `readable`, `type`, `null` without content, and `fields` as those of the request; `null` in a description kept before it was read), `security` (how the contract gives access to the operation, « http bearer », « apiKey header X-Api-Key », empty for none, `null` in a description kept before it was read, FR-502), `securityOptional` (whether it also opens without any), `microcksUrl` (its address in the console of Microcks, left out without one; each reviewed example Microcks holds has its own), `traffic` (`observed`, `calls`, `countedAt`, `ageMinutes`, `stale`, `fields` with `name`, `calls`, `consumers` with `service`, `calls`, and `unidentified`), `fields` with `name`, `place`, `type` (`kind`, `items`, `format`, `unit`), `required`, `rules` (`values`, `minimum`, `maximum` (`value`, `exclusive`), `minLength`, `maxLength`, `pattern`, `minItems`, `maxItems`)) (`GET /api/portal/apis/{name}/operations[/{operation}]`). The page, opened from the « Opérations » of an API in the catalogue, shows « Catalogue › acme-payments › remboursements », the operations of the API grouped by their group, then for refunds.create its key « POST /refunds » and a table Champ, Type, Règle: « paymentId · chaîne · requis », « amount · entier en centimes · requis · de 1 à 99 999 999 », « currency · chaîne · requis · parmi EUR, USD, GBP », « reason · chaîne · facultatif · 140 caractères au plus »; beside it the card « payments-team · version 2.3.0 », « vérifié le 2026-12-09 10:40 » (« · ancienne » once stale), and the address of the mock with its « Copier » button, which puts it in the clipboard exactly as shown. An operation absent of the version in force reads « Opération introuvable dans la version en vigueur » with a link to the page of its API.

## List the operations of an Events API

An Events API has no OpenAPI contract: the pass keeps the operations Microcks serves for it, each named by its direction and its channel (« SUBSCRIBE orders/created », « PUBLISH orders/cancel »), without field.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectApiOperations` (extended) | — |
| Reads | Gateway | `IApiContractTextsGateway.EventOperationsAsync` (new; its adapter `PublishedContractTexts` asks Test design's published `IDesignEventOperations`, new) | per entry served as Events: `CatalogueOperationDescription?`, one `CatalogueOperation` per operation, with no field; none when Microcks serves none |
| Reads | Gateway | Test design: `IMicrocksEventOperationsGateway.EventOperationsOfAsync` (new; adapter `MicrocksRestEventOperations`, read only, with the read-only service account) | the operations of the Events service of the API (`GET /api/services/{name}:{version}?messages=true`, `type` `EVENT`): the name of each |
| Writes | Gateway | `IApiOperationsStoreGateway.Write` (unchanged) | the description of the Events API, with no traffic counted and no request |

Rules:

- **A failure keeps the last description**, as for a REST API: Microcks not answering (`CatalogueContractUnavailable`) leaves the document kept as it is.
- **Its channel.** The menu of its page lists each operation by its direction, « PUB » or « SUB », and its channel, under « Événements »; each opens its channel (below). AsyncAPI 3 names an operation `SEND …` or `RECEIVE …`: the menu shows « SUB » or « PUB », what a client does, and the name of the operation.
- **No mock address.** The page gives neither the address of a REST mock nor a trial, which would answer nothing.

## Describe the channels of an Events API

In the same pass, the text of the AsyncAPI contract Microcks holds is read, and its channels are kept beside the operations of the API.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectApiOperations` (extended) | — |
| Reads | Gateway | Test design's published `IDesignEventContracts.ContractOfAsync` | the text of the AsyncAPI contract |
| Reads | Query | Contract governance's published `IContractChannels.Channels` | a contract text → `ContractChannels?` (`Channels: list of DescribedChannel`, `Servers: list of DescribedServer`); none for a text Foundry cannot read |
| Writes | Gateway | `IApiOperationsStoreGateway.Write` (extended) | `Channels: CatalogueChannels`, last in the document of the API, and whether Microcks holds its contract (`EventContractHeld`) |

Rules:

- **One reading of AsyncAPI.** The score of the contract and this description read the same document, `EventDocument`, in the technical folder `Foundry.Infrastructure/AsyncApi`; each context takes what it needs from it.
- **The direction is that of the API.** AsyncAPI 2 writes `publish` and `subscribe` from the side of the client: what a client subscribes to, the API sends. AsyncAPI 3 writes `send` and `receive` from the side of the API.
- **The fields of a REST operation.** Payload, headers and parameters are read by the same walk as an OpenAPI schema (`SchemaFields`): same types, rules and meanings. The alternatives of `oneOf` and `anyOf` are not detailed, as for REST.
- **Never a field made up.** A content in Avro, Protobuf or another language is told by that language alone; one in another file, missing from the contract, or too large, is told unreadable. A channel the contract refers to elsewhere is told `Unresolved`, without message nor server; a server placed elsewhere is told `Unresolved` too, by its name alone. When a trait of a message is elsewhere, its headers are told unreadable, beside those the contract gives. No other document is opened.
- **Bounded.** A reference that loops is followed once. The fields and every text kept of a contract have a budget; a channel beyond it is kept as `TooLarge`, without content.
- **A document kept before** has no channels: the page says the next pass reads them.

## Keep the examples and the mock of an Events API

In the same pass, after the channels, what Microcks tells of the mock of the API is kept with them.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectApiOperations` (extended) | — |
| Reads | Gateway | Test design's published `IDesignEventMocks.MocksOfAsync`, through `IMicrocksEventMocksGateway` (adapter `MicrocksRestEventMocks`, read only) | `GET /api/services/{name}:{version}?messages=true` and `GET /api/features/config` → `EventMocks?` (`Component`: whether it is on, its intervals, its brokers; `Operations`: interval, protocols, whether it answers a request, and `Examples`: name, headers, content, channel, whether the contract gives it) |
| Writes | Gateway | `IApiOperationsStoreGateway.Write` (unchanged) | `Channels.Mocks: CatalogueEventMocks?`, last in the channels of the document; `Messages[].ExampleNames`, the names of the examples the contract gives each message |

Rules:

- **Everything comes from Microcks.** Whether its component that sends messages is on, the intervals it serves and the address of each broker are its feature `async-api`, which its own console shows. Foundry has no setting for them. An address Microcks 1.16.0 ships (`*.try.microcks.io`, `localhost:4222` for NATS, `localhost:8081` for WebSocket, `localhost:5672` for AMQP, `localhost:1414` for IBM MQ, `my-project` for Google Pub/Sub, `eu-west-3` for SQS and SNS) is given whether the instance set it or not: the broker is then not known, even for an instance that really uses it.
- **Never credentials.** An address that holds an `@` (`amqp://user:pass@host`) is dropped, neither stored nor shown: the broker is then not known.
- **The message of an example.** Microcks does not tell it: the channel has one message, or one message alone names the example in the contract. Otherwise nobody tells it, and the page says so.
- **Bounded.** The channels of all the examples are kept first, each once, 100 an operation: whether Microcks sends and where never depends on the examples kept. Then 50 examples an operation and 500,000 characters an API. Those beyond are counted, never cut.
- **A document kept before** has no mock: the page says the next pass reads it. When Microcks does not answer, the document kept stays as it is.

## Read a channel of an Events API

Context: Catalogue. Trigger: a signed-in person chooses an operation in the menu of an Events API (`GET /api/portal/apis/{name}/channels?operation=`; the operation is a value, never a segment of the address, as nearly every channel holds a slash).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadEventChannel` | `Api: ApiName`, `Operation: text` |
| Reads | Gateway | `IKeptCatalogueGateway.Read`, `IKeptApiOperationsGateway.Read` | the API as the caller sees it, and its operations |
| Reads | Gateway | `IKeptEventChannelsGateway.ChannelsOf` | the channels the pass kept; none in a document kept before |
| Outcome | Read Model | `EventChannelViewModel` | `Api`, `Operation`, `Reading` (`read`, `awaited`, `unreadable`, `undescribed`, `tooLarge`), `Channel: CatalogueChannel?`, `Servers: list of CatalogueServer`, `MicrocksUrl: text?`, `Mock: EventMockViewModel?` (`Standing`, `EverySeconds: int?`, `Targets: list` of `Protocol`, `Confirmed`, `Broker: text?`, `Destinations`, `DestinationsLeftOut: int`, `Examples: list` of `Name`, `Message: int?`, `Headers`, `Content`, `OfContract`, `Reviewed`, `MicrocksUrl: text?`, `LeftOut: int`) |

Rules:

- **What it shows.** What the channel announces, what the API does on it, the parameters of its address, its messages (the person chooses one when there are several), the headers of a message apart from its content, then the address, the protocol and the authentication of each server of the channel, or of all when it names none; the servers it names that the contract does not declare are named, beside those it declares. A server written in another file is said so, never « adresse non précisée ». An authentication the contract does not tell is not told as « Aucune ».
- **Its examples.** Under the message chosen, each example with its headers and its content, whether it comes from the contract or from another file imported in Microcks, and whether a person reviewed it in Foundry, by the same reading as a REST example. An example Foundry generated and delivered is recognised by its operation and its name once its pull request is merged and Microcks imported it; when the channel has several messages, its name, which starts with the one of its message, tells which. Any other reads « pas relu dans Foundry ».
- **Where to listen.** When Microcks sends the messages by itself (`sent`): the interval, and for each protocol the broker and the destinations, named as the senders of Microcks name them (`MockDestination`: « ordersevents-1.0.0-orders-created », « /api/ws/orders-events/1.0.0/orders/created »), one per value of the parameters of the channel. A broker Microcks does not tell is said not known.
- **What Microcks does not tell.** Its sender serves Kafka and WebSocket as shipped; an instance adds or removes others in `minion.supported-bindings`, which no API of Microcks gives. Over another protocol (`Confirmed` false), the page gives the destination, says Microcks does not tell whether it sends over it, and gives no interval; when the operation has no Kafka nor WebSocket, that is its standing (`unconfirmed`). Limit: an instance that took Kafka out of its sender, or the image `microcks-uber-async-minion`, whose sender serves WebSocket alone unless `ASYNC_PROTOCOLS` adds others, is still told to send over Kafka.
- **Otherwise why not, and no address.** `noComponent` (its component is off), `onRequest` (it answers a message), `stopped` (an interval of zero), `intervalNotServed`, `noProtocol`, `noExample`. The examples stay readable.
- **Opened in Microcks.** The same address as for a REST operation (`MicrocksPage`): the operation, on the example shown.
- **For signed-in persons only.** Neither the views of the partners nor the public view, their Markdown and their search included, read the channels: their port is apart from that of the operations. The search of the internal catalogue and the Markdown an agent reads do, with the rights of the person ([agent context](../agent-context/README.md)). The JSON of a channel stays closed to a personal token and to an agent, which read the Markdown.

Refusals: `ApiNotInCatalogue` (404), a private API of another team included; `ApiWithoutOwner` (403); `OperationNotFound` (404), for a REST API too.

Observed: `api`, `version`, `operation`, `reading`, `channel` (`operation`, `direction`, `address`, `description`, `purpose`, `servers`, `unresolved`, `parameters`, `messages` with `name`, `title`, `description`, `contentType`, `headers`, `payload` (`readable`, `type`, `fields`, `format`), `access`) and `servers` (`name`, `address`, `protocol`, `unresolved`, `description`, `access` with `security`, `securityOptional`), `microcksUrl` and `mock` (`standing`, `everySeconds`, `targets` with `protocol`, `confirmed`, `broker`, `destinations`, `destinationsLeftOut`, `examples` with `name`, `message`, `headers`, `content`, `ofContract`, `reviewed`, `microcksUrl`, and `leftOut`).

## Describe the schema of a GraphQL API

In the same pass, the queries and mutations Microcks serves for a GraphQL API are kept as its operations (`QUERY film`, `MUTATION addReview`), and what its schema says is kept beside them.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectApiOperations` (extended) | — |
| Reads | Gateway | Test design's published `IDesignGraphQl.OperationsOfAsync` and `SchemaOfAsync`, through `IMicrocksGraphQlGateway` (adapter `MicrocksRestGraphQl`, read only) | the operations of the service of type `GRAPHQL`, and the text of its resource `GRAPHQL_SCHEMA` |
| Reads | Query | Contract governance's published `IContractGraphQl.Schema` | a schema text → `ContractGraphQl?` (`Roots`: the verb and its type, `Types`: name, kind, description, fields with their arguments, names); none for a text Foundry cannot read |
| Writes | Gateway | `IApiOperationsStoreGateway.Write` (extended) | `GraphQl: CatalogueGraphQl`, last in the document of the API, and whether Microcks holds its schema (`GraphQlSchemaHeld`) |

Rules:

- **What Microcks serves** (observed on Microcks 1.16.0). The fields of `type Query` and `type Mutation`, and those `extend type Query` adds, answered at `POST /graphql/{name}/{version}`. The name and the version come from the comment `# microcksId: name : version`: a schema without it, or with a syntax error, is refused at its import. A subscription is neither listed nor answered. A schema that renames its roots (`schema { query: Root }`) has no operation in Microcks, as one that declares subscriptions alone: its schema is kept all the same, and the page says why it lists none (`unserved`), names the subscriptions and offers the download.
- **A reader that exists.** GraphQL-Parser reads the text: MIT, no dependency, no trimming nor AOT warning, about 600 kB in a native binary ([Native AOT](../../../architecture/aot-dependencies.md)). A reader of our own would have been about 400 lines to write and to keep on the GraphQL specification (block texts, extensions, descriptions, default values), and the protection against a hostile text with it: the package refuses a million nested lists in milliseconds. Its limit: it refuses an escape of variable width (`\u{1F600}`) in a text between quotes, and such a schema is told unreadable.
- **Bounded.** A text beyond 3 MiB, nested deeper than 100 levels or with a name beyond 500 characters is unreadable, before any type is walked.
- **Each type once.** The types are kept flat, each once with its extensions, and opened when a page is read: a type that holds itself takes no more place than another.
- **Never a field made up.** A text Foundry cannot read keeps the names of the operations alone, and the pages say the schema is unreadable.
- **A document kept before** has no schema: the page says the next pass reads it. An older version of Foundry reads the document without it.

## Keep the examples and the mock of a GraphQL API

In the same pass, the examples Microcks holds for each query and mutation are kept beside the schema, with what the mock answers to the call of each.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectApiOperations` (extended) | — |
| Reads | Gateway | Test design's published `IDesignGraphQl.MocksOfAsync`, through `IMicrocksGraphQlGateway` (adapter `MicrocksRestGraphQl`, read only) | `GET /api/services/{name}:{version}?messages=true` → per operation, `GraphQlOperationMock`: its choice (`arguments`, `first`, `rule`) and its examples (`Name`, `Query`, `Variables: text?`, `OperationName: text?`, `Response`, and what the mock answers: `itself`, `another` with its name, `nothing`, `untold`) |
| Writes | Gateway | `IApiOperationsStoreGateway.Write` (extended) | `Mocks: list of CatalogueGraphQlMock?`, last in `CatalogueGraphQl` |

Rules:

- **How the mock chooses** (observed on Microcks 1.16.0). When every argument of an operation is a plain scalar, Microcks writes the rule itself: it answers with the example whose arguments have the same values, and with an error 400 to any other. The same rule separated otherwise (`id, lang`) was written by a person: what it answers is not told. When an operation has no argument, or one that is an enumeration, a list or an input type, it always answers with its first example. Any other rule was set by a person in Microcks: Foundry does not read it, and says so.
- **What it answers to an example's own call.** Foundry follows the same rule: Microcks reads the values of an example in its variables named as the arguments, and never in the text of the query. An example whose value is written in the query, whose variable has another name or whose value is absent is not recognised. Two examples of the same values: the first one answers. A response of status 400 is never given, those of any other status are, always with the status 200, and a `data` that is null is given as it is. An operation that requires a header, a cookie or a parameter beside the call gives none of its examples to a call that carries none. A query beyond what Foundry reads (100 levels of its text, about 48 of fields) is not told. A test compares each prediction with the answer of a real Microcks.
- **Only the fields asked for.** The mock keeps, of the response of an example, the fields the query names. The page says it.
- **A query and a mutation of the same name.** Microcks files their examples together: each example goes to the operation its query writes.
- **Bounded.** 50 examples by operation, the others counted without being read, and 500,000 characters by API: an example beyond is left out whole, and counted.
- **One API never stops the others.** Whatever fails for an API, the pass keeps the others, then tells the failures together, each with the name of its API.
- **A document kept before** has no example: the page says the next pass reads them. An older version of Foundry reads the document without them, and one word it does not know is told as unknown.

## Read a query or a mutation of a GraphQL API

Context: Catalogue. Trigger: a signed-in person opens the operations of a GraphQL API (`GET /api/portal/apis/{name}/graphql`), then chooses one (`GET /api/portal/apis/{name}/graphql/operation?operation=QUERY film`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListGraphQlOperations`, `ReadGraphQlOperation` | `Api: ApiName`, and `Operation: text` for the second |
| Reads | Gateway | `IKeptCatalogueGateway.Read`, `IKeptApiOperationsGateway.Read` | the API as the caller sees it, and its operations |
| Reads | Gateway | `IKeptGraphQlGateway.GraphQlOfAsync` | the schema the pass kept; none in a document kept before |
| Outcome | Read Model | `GraphQlOperationsViewModel` | `Api`, `Reading` (`read`, `awaited`, `unreadable`, `unserved`), `Operations: list` of `Operation`, `Description`, `Deprecated`, and `Subscriptions: list of text` |
| Outcome | Read Model | `GraphQlOperationViewModel` | `Api`, `Operation`, `Reading` (`read`, `awaited`, `unreadable`, `undescribed`, `tooLarge`), `Detail` (`Result`, `Arguments`, `Inputs`, `Types`, `Call`), `Mock: GraphQlMockViewModel?` (`Dispatch`, `Examples`: `Name`, `Query`, `Variables: text?`, `Response`, `Answered`, `Given: text?`, `Curl: text?`, `Reviewed`, `MicrocksUrl: text?`; `LeftOut`), `MicrocksUrl: text?` |

Rules:

- **Two groups.** « Requêtes » and « Modifications », each operation with its description. The subscriptions are named apart, with what is true of them: Microcks does not simulate them.
- **Arguments, then result.** Name, type as the schema writes it (`[Film!]!`), nullable or not, meaning, default value, deprecated or not with its reason, the values of an enumeration with their meaning, and that of an enumeration or of a scalar the schema declares, 200 characters each at most: every field that gives one repeats them.
- **A page that ends.** The person chooses the type to read, one at a time: the type of the result, the types of a union, those that implement an interface, then the types these name. In place, a type opens on three levels, fewer once that makes more than 200 fields, and never inside itself. A list stops at 1,000 fields and 20 types, and says how many are left out. Beyond 5,000,000 characters, those that wrap each value in the answer included, the page says it is too large.
- **The call to copy.** A named query, one variable per argument, and the fields of the result on three levels, fewer beyond 80 lines or 1,000 types crossed. The types of a union or an interface are asked by named fragments: Microcks 1.16.0 leaves out the fields of an inline one. A deprecated field, or one that needs an argument, is not asked.
- **Its variables are an example.** The default value of an argument when the schema gives one, the first value of an enumeration, a plain value of its type otherwise; the page says to replace them. Microcks answers an example whose variables are the same. An optional field the schema deprecates is left out. Beyond 500 values, or lists and objects nested on more than 62 levels, there is no call, and the page says so.
- **The same as `curl`.** The query and its variables in one JSON body, sent to the mock. The query holds names of the schema alone, and the address and the body are each one quoted word of the shell (`ShellWord`): no text of a schema leaves it.
- **For signed-in persons only.** The views of the partners and the public view, their Markdown and their search included, name the operations and read nothing of the schema: its port is apart from theirs, as for the channels. The search of the internal catalogue and the Markdown an agent reads do, with the rights of the person ([agent context](../agent-context/README.md)).
- **The examples of the mock.** Each with its query, its variables and its response, « relu » when a person reviewed it in Foundry for this very operation (`QUERY film`, never `MUTATION film`) and the pull request that delivered it is merged, « pas relu dans Foundry » otherwise, as for the messages of an Events API. They stay readable when the schema is not.
- **A command only when the mock answers.** The `curl` command of an example is given when the mock answers it with this example, or when a rule of the team decides; it is quoted as the call written from the schema. Otherwise the page says which example the mock gives, or that it does not recognise the call.
- **An operation without example.** The page says that its mock has nothing to answer, and the call written from the schema has no command.
- **Left out.** The trial of a GraphQL API by Foundry itself, the request headers of its examples, its changes and its score.

Refusals: `ApiNotInCatalogue` (404), for an API of another protocol or private to another team too; `ApiWithoutOwner` (403); `OperationNotFound` (404).

## Describe the contract of a gRPC service

In the same pass, the methods Microcks serves for a gRPC service are kept as its operations (`CreateRefund`), and what its contract says is kept beside them.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectApiOperations` (extended) | — |
| Reads | Gateway | Test design's published `IDesignGrpc.ServiceOfAsync`, through `IMicrocksGrpcGateway` (adapter `MicrocksRestGrpc`, read only) | the methods of the service of type `GRPC`, its resource `PROTOBUF_DESCRIPTOR`, the `PROTOBUF_SCHEMA` of its file and those of the files it imports |
| Reads | Query | Contract governance's published `IContractGrpc.Service` | a descriptor and the texts → `ContractGrpc?` (`Methods`, `Messages`, `Enumerations`, `Imports`, `MissingFiles`); none for a contract Foundry cannot read |
| Writes | Gateway | `IApiOperationsStoreGateway.Write` (extended) | `Grpc: CatalogueGrpc`, last in the document of the API, and whether Microcks holds its file (`GrpcProtoHeld`) |

Rules:

- **What Microcks keeps** (observed on Microcks 1.16.0). Each service of a `.proto` file is an API named after its package and its service (`acme.payments.v1.RefundService`), whose version is the last part of the package. Its methods are names alone: nothing says which ones stream. Microcks runs `protoc` at the import and keeps the descriptor it made, with the imported files and without any comment, beside the text of each file. It refuses proto2, a file without package and one whose import it does not find.
- **The descriptor first, the texts for the comments.** The descriptor is what `protoc` understood: every type is resolved, and nothing is left to guess. The texts give only the meaning of each part, by its full name: the comment right above it, else the one at the end of its line, as `protoc` attaches them. A comment between two parts of a line, which `protoc` gives to neither (observed on 35.1), is of the second.
- **A reader that exists.** Google.Protobuf reads the descriptor: BSD-3-Clause, already in the solution to receive traces, no trimming nor AOT warning, 1.8 MB in a native binary, and messages nested on more than 100 levels refused ([Native AOT](../../../architecture/aot-dependencies.md)). protobuf-net.Reflection, which reads the text of a `.proto` file, was left out: many trimming warnings, 3 MB, no comments either, and 20,000 nested messages stop the process. The reader of the comments is ours, one walk of the text without recursion; on 540 parts, it gives what `protoc` gives.
- **Bounded.** A descriptor beyond 1 MiB (it may take about 190 times its size in memory while it is read), texts beyond 3 MiB together, more than 20,000 types, more than 1,000 files imported or a name beyond 500 characters is unreadable, before any type is described.
- **Each type once.** Messages and enumerations are kept flat, each once, and only those a method leads to: a message that holds itself takes no more place than another. A type Google gives every client (`google.protobuf.Timestamp`) is named, never opened.
- **Never a field made up.** A contract Foundry cannot read, or not written in proto3, keeps the names of the methods alone, and the pages say so. A type of a file Microcks does not hold is named, with the file that is missing.
- **One API never stops the others**, as for the other protocols.
- **A document kept before** has no contract: the page says the next pass reads it. An older version of Foundry reads the catalogue, where a protocol is a plain text, and the document without the contract; it lists the service and has no page of its methods.

## Keep the examples and the mock of a gRPC service

In the same pass, the examples Microcks holds for each method are kept beside the contract, with what the mock answers to the message of each.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectApiOperations` (extended) | — |
| Reads | Gateway | Test design's published `IDesignGrpc.MocksOfAsync`, through `IMicrocksGrpcGateway` (adapter `MicrocksRestGrpc`, read only) | `GET /api/services/{name}:{version}?messages=true`, and the descriptor already read → per method, `GrpcMethodMock`: its choice (`fields` with the fields compared, `same`, `untold`) and its examples (`Name`, `Request`, `Response`, `Error: text?`, and what the mock answers: `itself`, `another` with its name, `failed`, `unsent`, `untold`) |
| Writes | Gateway | `IApiOperationsStoreGateway.Write` (extended) | `Mocks: list of CatalogueGrpcMock?`, last in `CatalogueGrpc` |

Rules:

- **How the mock chooses** (observed on Microcks 1.16.0). When every field of the message is a scalar, an enumeration or a list of them, Microcks writes the rule `QUERY_ARGS` itself: it compares the values of the fields. A message with a message, a map or `bytes`, or without field, has no rule: the mock always gives the same example. Any other rule was set by a person in Microcks: Foundry does not read it, and says so.
- **It never says it recognises nothing.** To a message of no example, the mock gives an example all the same: the first one Microcks could not tell apart, else the first. Only a method without example answers an error, `NotFound`.
- **What it compares is not what the example says.** The mock writes the message it receives again before it compares it: by the JSON names of the fields, without those that hold the default value of their type. A field whose JSON name differs from its name in the contract (`payment_id`) is therefore never compared, and an example with `page: 0` is never recognised. Foundry follows the same rule, and a test compares each prediction with what `grpcurl` receives from a real Microcks.
- **A message or a response outside the contract.** `grpcurl` refuses to send a message with an unknown field or a number for a text (`unsent`); the mock answers with an error of its own when the response it chooses does not follow the contract (`failed`). Several messages in one example are sent to a method that takes a stream alone, and its mock answers `Internal: Too many requests` (`failed`); to any other method, `grpcurl` refuses to send them (`unsent`). What depends on the version of a reader, a value Microcks computes (`{{ }}`) and a contract Foundry cannot read are not told.
- **Statuses.** 0 and those of HTTP are a success for the gRPC mock, 404 included; 1 to 16 are the error of this code, the response being its text; any other is `UNKNOWN`. A header an example requires is not checked, unlike REST and GraphQL.
- **Bounded before being read.** 50 examples by method and 500,000 characters by service, names of 500 characters: the others are counted, and what the mock answers with one of them is not told.
- **One API never stops the others**, as for GraphQL.
- **A document kept before** has no example: the page says the next pass reads them. An older version of Foundry reads the document without them, and one word it does not know is told as unknown.

## Read a method of a gRPC service

Context: Catalogue. Trigger: a signed-in person opens the operations of a gRPC service (`GET /api/portal/apis/{name}/grpc`), then chooses one (`GET /api/portal/apis/{name}/grpc/method?method=CreateRefund`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListGrpcMethods`, `ReadGrpcMethod` | `Api: ApiName`, and `Method: text` for the second |
| Reads | Gateway | `IKeptCatalogueGateway.Read`, `IKeptApiOperationsGateway.Read` | the API as the caller sees it, and its operations |
| Reads | Gateway | `IKeptGrpcGateway.GrpcOfAsync` | the contract the pass kept; none in a document kept before |
| Outcome | Read Model | `GrpcMethodsViewModel` | `Api`, `Reading` (`read`, `awaited`, `unreadable`), `Description`, `Deprecated`, `Methods: list` of `Method`, `Description`, `Deprecated`, `Streams` (`Sent`, `Received`), and `Imports: list of text` |
| Outcome | Read Model | `GrpcMethodViewModel` | `Api`, `Method`, `Reading` (`read`, `awaited`, `unreadable`, `undescribed`, `tooLarge`), `Detail` (`Description`, `Deprecated`, `Sent`, `Received`, `Mock`, `Call`, `Enumerations`, `MissingFiles`), `Mock: GrpcMockViewModel?` (`Dispatch`, `Compared`, `Examples`: `Name`, `Request`, `Response`, `Error: text?`, `Answered`, `Given: text?`, `Command: text?`, `Reviewed`, `MicrocksUrl: text?`; `LeftOut`), `MockAddress: GrpcMockAddressViewModel?` (`Address`, `Tls`), `MicrocksUrl: text?` |

Rules:

- **What goes each way.** The message sent and the message received, each with its fields: number, name, type, how many times it is given (one value, optional, list, map with the type of its keys, one of an exclusive choice), meaning, deprecated or not, then the numbers and the names it reserves.
- **A page that ends.** The person chooses the message to read, one at a time: that of the method, then those its fields name, each once. At most 20 messages each way and 1,000 fields each, the others counted. Beyond 5,000,000 characters, those that wrap each value in the answer included, the page says it is too large.
- **A stream, and what the mock does of it** (observed on Microcks 1.16.0). The page says who sends several messages: the caller, the service, or both. The mock takes one message and gives one: it serves a method without stream whole (`whole`), gives a single message of a stream received then ends it (`oneReceived`), refuses a second message of a stream sent (`oneSent`), or both (`oneEachWay`). It needs an example in Microcks, without which it answers `NotFound`.
- **The command to copy.** `grpcurl`, with an example of the message sent. The JSON of the message and the name of the method are each one quoted word of the shell (`ShellWord`): no text of a contract leaves it. Of an exclusive choice, only the first field is given. Beyond 500 values, or 62 levels of messages, there is no command, and the page says so.
- **The address of the mock.** Microcks answers gRPC on a port of its own, which its API does not tell: the administrator gives it in `foundry.microcks.grpc-url` ([deployment](../../../architecture/deployment.md)), `http` for a plain call and `https` for TLS. The page shows it, and the commands call it, with `-plaintext` unless it is in TLS. Without it, the page says so and names the setting, and the commands read the address in `MOCK_GRPC`: none is ever made up. They rely on the reflection of the server, which the mock offers.
- **The examples of the mock.** Each with its message, its response or its error, « relu » as for GraphQL, and its command when the mock answers it with this example or when Foundry does not know. Otherwise the page says what the mock gives: another example, an error, or nothing because the message cannot be sent. They stay readable when the contract is not.
- **A method without example.** The page says that its mock has nothing to answer, and the call written from the contract has no command.
- **For signed-in persons only**, with the rights of the page of a REST API. The views of the partners and the public view name the methods and read nothing of the contract: its port is apart from theirs, as for GraphQL.
- **What the other features do of a gRPC service.** The [search](../catalogue-search/README.md) finds it by its name, its teams and what its contract says of it, and its methods by their fields, their messages and their description. The [Markdown an agent reads](../agent-context/README.md) gives what the page of the method shows, the values of an example within the rule of a REST operation: those of an example Foundry never delivered are not given, its origin being unknown. « Changements » compares its versions, « Qualité » shows a dash for its audit and its divergences, the score gives no points, and « Générer » [writes the examples](../grpc-examples/README.md) of its methods without stream.

Refusals: `ApiNotInCatalogue` (404), for an API of another protocol or private to another team too; `ApiWithoutOwner` (403); `OperationNotFound` (404).

## Read the page of an API by tabs

The page of an API is organised in tabs under its header, as the mock-up of the SDK draws it: the way back to the catalogue, the name of the API with its protocol, its team and its version, then « Opérations » (the page above), « Exemples », « Changements » ([Migration guides](../migration-guides/README.md)) and « Qualité ». A tab with no content is not shown (the SDK, until it exists).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadApiOperation` (extended) | `Api: ApiName`, `Operation: text?` |
| Reads | Gateway | `ICatalogueStoreGateway.Read` (unchanged) | the entry of the API: its protocol, the dated summary of its last audit, its `TrafficDivergences`, now with `Operations: OperationDivergences` (per operation key, its `DivergenceCounts`: `Breaking`, `NonBreaking`, `Accepted`), and its delivered examples |
| Outcome | Read Model | `ApiOperationViewModel` (extended) | `Protocol: text`, `Audit: CatalogueAuditViewModel?` (`Errors`, `Warnings`, `AuditedAt`, `FailedAt`), `Divergences: ApiDivergencesViewModel` (`Api: CatalogueDivergencesViewModel`, `Operations: list of OperationDivergencesViewModel` (`Operation`, `Key`, `Breaking`, `NonBreaking`, `Accepted`)), `Examples: list of ApiOperationExamplesViewModel` (`Operation`, `Key`, `Group`, `Examples: OperationExamplesViewModel`) |

The pass counts the divergences of each operation in the same window as those of the API (`ITrafficDivergencesGateway.CountedUntil`, its adapter grouping Test design's divergences by operation, `IDesignApiDivergenceCounts` now with `Operations: list of PublishedOperationDivergenceCount`), and keeps them beside the counts of the API in the internal view.

Rules:

- **Exemples.** The examples reviewed and delivered of every operation of the version in force, grouped by operation, with the same facts as the page of an operation; an operation with no example is not listed; none at all reads « Aucun exemple livré pour cette API. ».
- **Qualité.** First the [points of the contract](../contract-score/README.md), then what Foundry and Microcks add, each read on its own; then the dated summary of the last audit, as « Qualité » of the catalogue counts it, never its detail: the detail stays with the owner team, on its Audit screen. Then the contract / traffic divergences of the API, dated, and those of each operation that has one. Neither changes the points of the contract; the divergences left count in what Foundry and Microcks add. A dash for the audit and the divergences of an Events, GraphQL or gRPC API, as « Qualité » of the catalogue.
- **Names and numbers only**, never a value of the traffic.

Observed: beside the fields above, `protocol`, `audit` (`errors`, `warnings`, `auditedAt`, `failedAt`), `divergences` (`api` (`breaking`, `nonBreaking`, `accepted`, `checkedAt`, `ageMinutes`), `operations` with `operation`, `key`, `breaking`, `nonBreaking`, `accepted`) and `examples` with `operation`, `key`, `group`, `examples` (`GET /api/portal/apis/{name}/operations`). The page of acme-payments heads « acme-payments · REST · payments-team · v2.3.0 »; « Qualité » reads « audit : 2 erreurs, 5 avertissements · audité le 2026-12-09 à 10:20 », then « POST /refunds · 1 · 0 · 0 »; the menu of orders-events lists « SUB orders/created » and « PUB orders/cancel ».

## Try an example on the mock

Context: Catalogue. Trigger: on the page of an operation, a signed-in person clicks « Essayer » in the trial panel, one of the reviewed examples of the operation chosen (`POST /api/portal/apis/{name}/operations/{operation}/examples/{example}/try`, with the values they changed, without body when they changed none); no team space is asked, as for the page. Writes nothing in Foundry: a query in the sense of CQS.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `TryExampleOnMock` (new) | `Api: ApiName`, `Operation: text`, `Example: text`, `Changes: TrialChanges?` (`Address: TrialAddressChanges` (`Path: map of text`, `Query: list of TrialParameter?`), `Body: text?`); never an address |
| Reads | Gateway | `IKeptCatalogueGateway` | the `InternalCatalogue` of the last pass: the entry of the API, its version in force and the examples a person reviewed |
| Reads | Gateway | `IKeptApiOperationsGateway` | the operation of the version in force and the request kept of the example: `ImportedExampleRequest` (`Operation: text` — `VERB /path` —, `Example: text`, `Method: text`, `Path: text`, `Query: text`, `Headers: map of text`, `Body: text`) |
| Reads | Setting | the address of Microcks as the server reaches it | `foundry.microcks.url` |
| Sends | Gateway | `IMicrocksMocksGateway.SendAsync` (new; adapter `MicrocksMocks`) | `Call: MockCall`, the call the domain decided under the address of the mock of the API on `foundry.microcks.url` (`MockAddress`), sent to its address and nowhere else, and the request of the example; answers `MockAnswer` (`Status: int`, `MediaType: text`, `Body: text`), or throws `MockUnreachable` |
| Outcome | Read Model | `MockAnswerViewModel` (new) | `Status: int`, `MediaType: text`, `Body: text`: the answer of the mock as it is |

Rules:

- **The trial on the page.** `ReadApiOperation` gives the page of an operation its trial, `Trial: OperationTrialViewModel?` (`Target: text`, the `MockAddress` the page shows, the only target; `Examples: list of` the reviewed examples of the operation whose request the pass kept, each with its request, whose values a person may change); none when Foundry knows no address of Microcks. An example accepted by the team's rule, « non relu », is never offered.
- **The mock, and nowhere else.** The request goes to the mock of the API, under `/rest/{api}/{version}` of the Microcks the server reaches, and to no other address: the query carries no address, and a path that would leave the mock (`..`, an absolute address, `//`) is refused (`MockCall`, built of the `MockAddress` before anything is sent; the adapter decides no address).
- **One's own values.** A person changes the values of the path, of the query string and of the body of the request, starting from a reviewed example; never its verb, its headers nor the mock. Each value of the address is escaped, and one that no segment of a path carries (empty, `.`, `..`, a `/`) is refused, as are a parameter neither the example nor the contract names, a path another operation of the API reads (`default` for `/methods/{id}` beside `/methods/default`), and an address of more than 8,000 characters. The page writes what the contract expects in place of a value it does not take, « amount : un nombre entier est attendu », and sends it all the same; it does not check a pattern, a format, the items of a list beyond their type, nor whether `null` is allowed. « Revenir à l'exemple » gives the example back. A body of more than 60 values, or that is not JSON, is changed as one text. Foundry neither keeps nor logs what the person wrote.
- **The rest as the example writes it.** Its verb, its path, its query string, its body and the headers the example declares, never `Authorization`, `Cookie`, `Host` nor a hop-by-hop header; no redirection is followed.
- **The answer as it is.** Whatever its status, an error of the mock (`422`, `5xx`, no matching answer) included, the status, the media type and the body of the mock come back unchanged; Foundry never makes up an answer.
- **Out of reach.** Connection refused, unknown host, no answer within `foundry.microcks.timeout`, or a body beyond 1 MiB: « mock injoignable » and no answer, nothing truncated.

Refusals:

- `ApiNotInCatalogue` (404), `OperationNotFound` (404): as for the page.
- `ExampleNotTryable` (404): the example is unknown, accepted by the team's rule, or has no request kept.
- `TrialValueRefused` (422): a value changed has no place in the operation, would leave its path or is too long; the refusal names it, never says it.
- `TrialBodyTooLong` (413): the body changed is longer than 256 KB.
- `MockAddressUnknown` (404): Foundry knows no `foundry.microcks.url`.
- `MockUnreachable` (502, without body): the mock does not answer.

Observed: `status`, `mediaType`, `body` (`POST /api/portal/apis/{name}/operations/{operation}/examples/{example}/try`). On the page of refunds.create, the trial panel shows the target « https://microcks.acme.internal/rest/acme-payments/2.3.0 » as text, only « remboursement-nominal », reviewed by Inès on 2027-01-05, never « remboursement-partiel », « non relu »; its request, amount 4990 (entier en centimes) and currency EUR; « Essayer » shows the answer of the mock, the refund rf_1042 at the status « pending », and for « devise-inconnue » the error « unsupported_currency », as it is; the mock out of reach, « mock injoignable » and no answer.

## Download the contract in force of an API

Context: Catalogue. Trigger: a signed-in person clicks « Télécharger le contrat » in the card of the API, or their agent follows the link of its Markdown.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `DownloadContract` | `Api: ApiName` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the catalogue as the caller sees it: the last version of the API that was in force |
| Reads | Gateway | `IApiContractTextsGateway.TextOf`, `IEventContractTextsGateway.EventContractOf` for an Events API, or `ISchemaTextsGateway` for the schema of a GraphQL API and the `.proto` file of a gRPC service | the text Microcks holds for that version, read when asked |
| Outcome | Read Model | `DownloadedContract` | `Name: text`, `Text: text`, `Json: boolean` |

Rules:

- **The text, unchanged.** The file is the contract as Microcks imported it, comments and servers included. It may name internal addresses: a partner company never reads it.
- **Never a proposal for a contract in force.** While Microcks serves a version a pull request proposes, the file is that of the version still in force.
- **The name of the file.** The API and its version, `.graphql` for the schema of a GraphQL API, `.proto` for the file of a gRPC service, `.json` when the text opens an object, `.yaml` otherwise; any other character than a letter, a digit, a dot, a dash or an underscore becomes a dash.
- **One file.** The `.proto` file of a gRPC service is given without those it imports, directly or through another; the page names them all, those of Google left out.
- **Offered only when it can be given.** The page says `downloadable` for a REST, an Events or a GraphQL API or a gRPC service a team owns, with a version in force whose contract a pass described; the button and the link of the Markdown follow it. It follows the last pass, which describes the version Microcks serves: while that one is only proposed, the version in force may have left Microcks since, and the download then says so.

Refusals: `ApiNotInCatalogue` (404), a private API of another team included; `ApiWithoutOwner` (403); `ContractOnlyProposed` (409); `CatalogueContractUnavailable` (503) when Microcks does not answer or holds no text.

Observed: `GET /api/portal/apis/acme-payments/contract` answers the text with `Content-Disposition: attachment; filename="acme-payments-2.3.0.yaml"`.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Download the contract in force of an API | #1027 AC-01 (the file, unchanged), AC-02 (its name and its format), AC-03 (never a proposed contract), AC-04 (a private API answers as an unknown one) |
| Describe the operations of the APIs | #534 AC-01, AC-03, AC-07 |
| Describe the operations of a contract | #534 AC-01 (fields, types, required, values, bounds, lengths), AC-07 (number, boolean, array, object, format, unit) |
| Count the calls of each field of an operation | #541 AC-01 (calls of each field out of the total), AC-02 (never a value of the traffic), AC-04 (the window of the threshold), AC-05 (« 0 sur 1 284 appels »); #553 AC-01 (the calls of each caller), AC-04 (names and numbers only), AC-05 (the window of 7 days) |
| Keep the requests of the reviewed examples | #538 AC-04 (only the reviewed examples pre-fill the trial), AC-01 (the request of the example, amount 4990, currency EUR) |
| Try an example on the mock | #1026 AC-01 to AC-05 (one's own values); #538 AC-01 (the answer of the mock as it is, rf_1042 « pending », « unsupported_currency »), AC-02 (the mock the only target), AC-03 (« mock injoignable », no answer), AC-04 (only the reviewed examples pre-fill the trial) |
| Read the page of an API and of an operation | #541 AC-01, AC-03 (« 12 opérations observées sur 14 »), AC-04 (« ancienne » strictly beyond seven days), AC-05, AC-06 (« opération non observée », dated); #534 AC-01 (no value of the traffic), AC-02 (card and mock address, copied as shown), AC-03 (« propriétaire inconnu »), AC-04 (« vérifié le »), AC-05 (Microcks stopped, « ancienne » strictly beyond seven days), AC-06 (« Opération introuvable dans la version en vigueur », link to the page of the API), AC-07; #533 AC-04 (no private data of a team on the page of an operation); #553 AC-01 (« checkout-service · 1 284 appels », « vu le 2026-12-09 à 10:20 »), AC-02 (loyalty-batch named by its header), AC-03 (« appelant non identifié · 40 appels »), AC-04 (no value nor private context of the calling team), AC-05 (« aucun consommateur vu dans le trafic ») |
| Read the page of an API and of an operation | #1025 AC-01 (the operation unfolded in Microcks, in a new tab), AC-02 (the example chosen), AC-03 (no link without Microcks), AC-04 (nothing for a partner) |
| List the operations of an Events API | #675 AC-04 (the operations Événements in the menu, « PUB », « SUB ») |
| Describe the channels of an Events API; Read a channel of an Events API | #1132 AC-01 (what the channel announces, its direction, the fields and the headers apart), AC-02 (choose the message), AC-03 (address, protocol and authentication), AC-05 (Avro, Protobuf and an unreadable contract told, no field made up) |
| Keep the examples and the mock of an Events API; Read a channel of an Events API | #1133 AC-01 (each example, its headers, whether it is reviewed), AC-02 (address, protocol and interval, to copy), AC-03 (not sent: said, without address), AC-04 (opened in Microcks) |
| Download the contract in force of an API | #1132 AC-04 (the AsyncAPI document) |
| Keep the examples and the mock of a GraphQL API; Read a query or a mutation of a GraphQL API | #1147 AC-01 (the query, the variables, the response and the review of each example), AC-02 (the command of an example, answered by the real Microcks with this example; one it does not recognise told, without command), AC-03 (an operation without example has nothing to answer) |
| Describe the schema of a GraphQL API; Read a query or a mutation of a GraphQL API | #1146 AC-01 (two groups, each with its description), AC-02 (arguments, then the fields of the result), AC-03 (a type that holds itself, a union, an interface: the type to read is chosen), AC-04 (the query with its variables, and the same as `curl`, answered by the real Microcks), AC-06 (an unreadable schema told, no field made up) |
| Download the contract in force of an API | #1146 AC-05 (the GraphQL schema) |
| Describe the contract of a gRPC service; Read a method of a gRPC service | #1151 AC-02 (the message sent and the message received: number, name, type, list, exclusive choice, meaning), AC-03 (who sends the stream, and what the mock serves of it), AC-04 (the `grpcurl` command, answered by the real Microcks), AC-05 (private and ownerless as a REST API) |
| Keep the examples and the mock of a gRPC service; Read a method of a gRPC service | #1152 AC-01 (the message, the response and the review of each example), AC-02 (the command of an example, answered by the real Microcks with this example; one it answers otherwise told, without command), AC-03 (an address the administrator did not give: said, with the setting to fill) |
| Download the contract in force of an API | #1151 AC-04 (the `.proto` file) |
| Read the page of an API by tabs | #675 AC-01 (header and tabs), AC-02 (« Exemples » by operation), AC-03 (« Qualité »: dated summary of the audit, its detail to the owner team, divergences by operation) |
| Read the page of an API and of an operation | #674 AC-01 (the card: owner, contract with its repository and its version, traffic, audit, last pass), AC-02 (the dated divergences of the operation over its fields, never « conforme »), AC-03 (« v2.3.0 » on a field the version in force added) |
| Keep the requests of the reviewed examples; Read the page of an API and of an operation | #673 AC-01 (a tab per example, its request and its response, « Montant trop élevé · 422 »), AC-02 (the facts in chips), AC-03 (never a value of the traffic) |
| Describe the operations of a contract; Read the page of an API and of an operation | #1023 AC-01 (id, status, createdAt with their rules), AC-02 (422 in place of 201), AC-03 (« Liste », « Aucun contenu »), AC-04 (the Markdown and the tool of the agent say the same) |
| Describe the operations of a contract; Read the page of an API and of an operation | #1030 AC-01 (description, default value and example of a field), AC-02 (« Abandonné »), AC-03 (nothing written where the contract says nothing), AC-04 (the Markdown and the tool of the agent say the same) |
| Describe the operations of a contract; Read the page of an API and of an operation | #1024 AC-01 (« Jeton porteur (en-tête Authorization) »), AC-02 (two accesses joined by « ou »), AC-03 (« Aucune authentification »), AC-04 (the Markdown and the tool of the agent say the same choice) |
