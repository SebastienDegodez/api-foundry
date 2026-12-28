# Discovery of the APIs from the command line

`foundry apis` lists the APIs of the catalogue a person may see; `foundry call <api>`, without an operation, lists the operations of one of them with the arguments a call takes. A person or their agent finds what to call without leaving the terminal.

Contexts: Catalogue (two queries of its own), entry points (`Foundry.Cli`, the page of the portal). PRD: P5.1, FR-501, FR-101, FR-102, NFR-02, NFR-03, A4.2, A5.2.

```mermaid
timeline
  title Discovery of the APIs from the command line
  section Query
    DiscoverApis : a scope, mine, unowned or all : the APIs the person may see
    ListCallableOperations : an API : its operations by group, with their arguments
  section Display
    Terminal : a line per API or per operation, or one JSON document, and an exit code
    « La CLI de vos API » : how many APIs of the person's teams the command line calls
```

## List the APIs a person may see

Context: Catalogue. Trigger: a person, or their agent, runs `foundry apis --mine`, `--unowned` or `--all`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `DiscoverApis` | `CatalogueScopeChoice` |
| Reads | Gateway | `IDiscoverableApisGateway`: the internal view, asked of the Foundry instance with the person's identity (`GET /api/portal/catalogue?scope=…`) | name, version, `CataloguedApi` (owner, protocol), import date, divergences |
| Reads | Gateway | `IDiscoverableScoresGateway`: the statuses of the contracts, asked of the instance too (`GET /api/portal/scores`) | per API, its status and percent for the agents and for the humans |
| Outcome | View model | `DiscoveredApisViewModel` | the APIs by name, with their status, the date of the last reading of the catalogue |

Rules:

- **The scopes are those of the portal**: « Mes API », the APIs of the person's team spaces; those no team owns; all of them, the default. One at a time: two are refused.
- **An API without owner shows no detail** (A4.2): its name, version, protocol and import date, neither a team, nor a status, nor divergences. `CataloguedApi.ShowsItsDetail` decides, whatever the instance serves. An API whose owner Foundry cannot tell is only under `--all`, said so, without detail either.
- **Divergences are a dated fact**, never a verdict: how many are open, how many of them break a consumer, how many the team accepted, and when they were counted. No traffic observed is said as such, not as zero.
- **The status of the contract** is the one of the portal ([points of a contract](../contract-score/README.md)): for the agents on the line, for the agents and for the humans in the JSON document, « à confirmer » while it is only kept. None for an API without points, or when the instance does not give them within five seconds: the list is written without them.
- **Nothing tells that an API is hidden.** The instance leaves it out before it counts; the command line counts the lines it shows.

`checkout-api v1.8.0 · REST · checkout-team · agents : Agent-ready, 84 % · 0 écart contrat / trafic · vu le 2026-12-09 à 10:20 UTC`

| Exit code | `outcome` | When |
| --- | --- | --- |
| `0` | `listed` | the list, even empty |
| `1` | `unavailable` | the instance gives no list: it does not answer, or refuses |
| `64` | `usage-error` | two scopes, or no address of an instance that can be called |

## List the operations of an API

Context: Catalogue. Trigger: a person, or their agent, runs `foundry call acme-payments`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListCallableOperations` | `ApiName` |
| Reads | Gateway | `IOperationSignaturesGateway`: the page of the API, asked of the instance with the person's identity (`GET /api/portal/apis/{name}/operations`) | version in force, `CataloguedApi`, the operations, their group and the name, place and requirement of each field |
| Decides | Value object | `OperationSignature.Arguments` | the parameters of the path, then the fields a call takes (`CallableFields`) |
| Outcome | View model | `CallableOperationsViewModel` | the groups, their operations, their arguments |

Rules:

- **The arguments are those `foundry call` takes**, by the same rule of the domain: the values of the path in order, then each named field; an object member by member, an array of objects whole; never a header the client writes, nor a cookie. One the contract does not require is between brackets. Types and bounds are not listed.
- **An operation that writes says the option it needs outside the mock**: `writeOption` of the JSON document is `--allow-write` for any method but `GET` and `HEAD`, `null` for a reading ([the rule](../operation-call/README.md#call-an-operation-on-the-recette-of-its-api)), so that an agent does not guess it.
- **The groups are the first tags of the contract**, in the order of the page of the API. The operations without a tag are together, without a name.
- **An operation without `operationId` is listed and said not callable**, as no call names it; so is one that requires a cookie or a header no call sends.
- **What cannot be called is not listed**: an API without a known owner (`ApiWithoutOwner`, as its call), an API that is not REST (`ProtocolNotCallable`; a call that names one of its operations is refused as an unknown operation).
- **An answer that is no page of Foundry says nothing of the API** (`CatalogueAnswerUnreadable`): the sign-in page of a proxy is neither an empty list nor an API without owner.
- **An API out of the person's view is an API that does not exist** (A5.2): « API inconnue », the same words, code and document, with or without an operation. The message names no API.
- **An older instance is said older** (`OperationFieldsNotServed`): its operations are not listed without their arguments.
- **The exit codes are those of `foundry call`**: `0` for the list, `1` for an API it does not call, `3` when the instance does not answer or is too old. A field given without an operation (`foundry call acme-payments --amount 5`) is a call whose operation is missing, refused with `1`.

## The JSON documents

`--json` writes one document on one line of ASCII, alone, for a list as for a refusal, nothing on the error output. The schemas are published: [`schemas/api-list.v1.json`](../../../../schemas/api-list.v1.json) and [`schemas/operation-list.v1.json`](../../../../schemas/operation-list.v1.json). They follow the rules of the [document of a call](../operation-call/README.md#the-json-document): every key always there, `null` when it has nothing to say, none removed nor renamed without another `schemaVersion`. Only a command line Foundry cannot read (an unknown option) prints its usage and no document.

```json
{"schemaVersion":1,"outcome":"listed","scope":"unowned","readAt":"2026-12-09T10:40:00+00:00","apis":[{"name":"geo-referential","version":"1.3.0","protocol":"REST","owner":{"kind":"unowned","teams":[]},"importedAt":"2026-12-08T09:40:00+00:00","divergences":null,"score":null}],"refusal":null}
```

## Tell how many APIs the command line calls

Context: entry point. Trigger: a person opens « La CLI de vos API ».

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Query | `ReadCatalogue` | every API the person may see, and `myTeams`, their team spaces |
| Outcome | Display | « D'où vient cette CLI » | « 9 API de checkout-team et loyalty-team » |

Rules:

- **The count is of what the command line calls**: the REST APIs one of the person's team spaces owns, each once. An API without owner is not in it.
- **Each team space is named**, even one that owns no API: `myTeams` comes from the rights of the person, not from the owners listed.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| List the APIs a person may see | #586 AC-01 (« Mes API », then those without owner, then all), #982 AC-03 (the status of each contract) |
| List the operations of an API | #586 AC-02 (three groups, fourteen operations and their arguments), AC-03 (an API out of view refused as an unknown one), #589 (the option an operation that writes needs) |
| Tell how many APIs the command line calls | #586 AC-04 (« 9 API de checkout-team et loyalty-team ») |
