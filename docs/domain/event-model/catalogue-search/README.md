# Catalogue search

From the search of the top bar, a person finds an API, an operation or a field of the catalogue by a word of its name, of the group of an operation or of a team that owns an API, or an API by what the agent that serves it can do, and goes straight to its page: the page of the API, or the page of the operation that holds the field. Their agent finds the same through the tool `search_apis` of API Foundry MCP, which calls this search on their behalf. The search knows only what the last pass of the catalogue kept for everyone, the names of the APIs, of their operations and of the fields of their request, and the skills on the published card of their agent; never a dictionary, a memory, a rule, the detail of an audit nor a value of the traffic of a team. A private term and a term found nowhere get the same empty answer. The search follows the pass of the projector that sees an import, at most 15 minutes after it, without a restart.

Contexts: Catalogue (read only), which reads its own internal view and the operations the pass described for each API ([Operation page](../operation-page/README.md)), unchanged; API Foundry MCP, outside Foundry, for the agent (ADR-001). PRD: FR-106, FR-101, FR-103, FR-102, FR-203, FR-205, NFR-02, NFR-04.

```mermaid
timeline
  title Catalogue search
  section Query
    SearchCatalogue : the APIs, skills, operations and fields whose names hold the words typed
  section Read Model
    CatalogueIndex : in memory, the names of the last pass and the positions of their words
    CatalogueSearchViewModel : at most 50 results, each typed API, skill, operation or field with its API and its dated divergences, and their total
  section Tool of API Foundry MCP
    search_apis : the same search, called by the gateway with the person's own token
```

## Search the catalogue

Context: Catalogue. Trigger: a signed-in person types a text in the search of the top bar (`GET /api/portal/search?q=…`); no team space is asked, as for the catalogue.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `SearchCatalogue` (new) | `Text: text` |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` of the last pass: each entry, its version and its owner, and the date of the pass |
| Reads | Gateway | `IApiOperationsStoreGateway.Read` | per API with a contract, the `CatalogueOperationDescription` of the version in force: the names of its operations and of the fields of their request |
| Reads | Gateway | `IKeptEventChannels.ChannelsOf` | per Events API, the messages of each channel with the names of their fields |
| Reads | Gateway | `IKeptGraphQl.GraphQlOf` | per GraphQL API, its schema |
| Reads | Gateway | `IKeptGrpc.GrpcOf` | per gRPC service, its contract; the four are read through one port, `ISearchedApisSources` |
| Reads | Gateway | `IKeptAgentCards.PublishedAmong` | per API an agent serves, its published card: the skills |
| Outcome | Read Model | `CatalogueIndex` (new, in memory) | the names found (`SearchHit`: the entry of the API, the operation and the field, none for the API itself), their words and the words they are also found by (`NameWords`: the teams of an API, the group of an operation, `OperationLabel`, and its messages, `SearchedNames`), and for each word the positions of the names that hold it |
| Outcome | Read Model | `CatalogueSearchViewModel` (new) | `Results: list of CatalogueSearchResultViewModel` (`Kind: Api \| Skill \| Operation \| Field`, `Api: ApiIdentity`, `Owner: ApiOwner`, `Operation: text?`, `Field: text?`, `Skill: text?`, `Divergences: CatalogueSearchDivergencesViewModel?` (`Breaking`, `NonBreaking`, `Accepted: int`, `CheckedAt: instant`)), `Total: int` |

Rules:

- **What is searched.** The name of each API of the catalogue, the name of each of its operations (as its page names it: its `operationId`, else `VERB /path`) and the name of each field of their request. An API is also found by the teams that own it (« payments-team » finds acme-payments), an operation by its group, the first tag of its contract (« remboursement » finds refunds.create, of the group « remboursements »); a field by its name only. A channel of an Events API is its operation: it is also found by the name and the title of each of its messages, and its fields are those of their content, of their headers and of its address, named as its page names them (« commande créée » finds `SUBSCRIBE orders/created`). An operation of a GraphQL API is also found by the names of its types (`ReviewInput`, `Director`) and by what its schema says of it, and its fields are its arguments and those it gives, opened on three levels and named as its page names them (« starCount » finds `QUERY film`). A method of a gRPC service is also found by the names of its messages and of their enumerations (`RefundRequest`, `Money`) and by what its contract says of it, and its fields are those of the message sent, of the one received and of the messages these lead to, as many as its page shows (« last_digits » finds `CreateRefund`); the service itself is also found by what its contract says of it. The names of a GraphQL API or of a gRPC service are read by one index of the operations and one reading of each type; an operation is found by 500 of these names at most, and an API by 50,000 names and 1,000,000 characters, which its operations share one name each in turn, their arguments and the fields of their type, or the fields of the two messages of a method, before any field these open; all are found by their name, the type they give and their description. What the agent that serves an API can do is found too: the name of each skill of its [published card](../agent-cards/README.md), its description and its keywords, a name given twice in a card being one result and a name longer than 120 characters being cut. A card that changed is found at most five seconds after the pass that kept it. Nothing else: no other description of the contract (that of a field neither), no example, no value of the traffic, nothing of a team space. An API without contract is found by its name and its teams alone.
- **Words.** A name and the text typed are cut into words on any character that is neither a letter nor a digit (- . _ / and the spaces among them) and at the capitals of a camelCase name (`refundId` → refund, id; `HTTPStatus` → http, status); accents and case are ignored (« RÉFUND » is refund).
- **A match.** Each word typed starts a word of the name; every word typed must match (« refunds get » finds refunds.get alone). A text without a word finds nothing.
- **Order.** The APIs, then the skills found by their name, then the operations, then the fields, then the skills found only by what they do or by their keywords, so that an operation typed by its name is never behind a text that quotes it; three skills of one API at most, the others counted in the total, so that a long card never hides the rest; within each, the name whose own words are exactly those typed first (a name found by a team or a group is never exact), then by name in alphabetical order, case ignored.
- **Dated divergences.** Each result carries the contract / traffic divergences of its API as the last pass kept them, as the card of the catalogue shows them: breaking, non-breaking and accepted, with the instant they were checked (« 0 écart contrat / trafic », vérifié le 2026-12-08); none when no traffic of the API was observed (« pas de trafic observé »). A dated fact, never a verdict.
- **The status of the contract.** Each result carries the status and the percent of the contract of its API, for the agents and for the humans (`score`), or `null` for an API without points: the entry point asks Contract scores after the search ([points of a contract](../contract-score/README.md#read-the-points-from-an-agent-or-a-terminal)). The top bar does not show it.
- **At most 50.** The first 50 results are shown, with the total found; the page then reads « 50 résultats sur 60 : précisez la recherche ».
- **Fresh after each pass.** The index is kept in memory with the date of the pass it was built from, and built again at the first search after a new pass of the projector, without a restart: an operation added by an import is found, one removed is no longer found, at most 15 minutes after the import (the interval of the projector). It is built again too when an API whose operations, channels or schema, the pass had not described yet when it was built has them, and as soon as a card is published, changed or withdrawn.
- **Same answer for a private or an unknown term.** An empty answer is `{"results":[],"total":0}`, the text typed never repeated: nothing tells a term of a team from a term found nowhere.

Observed: `results` (`kind`: `api`, `skill`, `operation` or `field`, `api`, `version`, `owner` (`kind`, `teams`), `operation`, `field`, `skill`, `divergences` (`breaking`, `nonBreaking`, `accepted`, `checkedAt`) or `null`, `score` (`agents`, `humans`) or `null`) and `total` (`GET /api/portal/search?q=…`). In the top bar, under the screens and before the APIs of Microcks, « acme-payments · payments-team · version 2.1.0 » (API), « refunds.get · acme-payments » (Opération), « refundId dans refunds.get · acme-payments » (Champ), « Rembourser un paiement · acme-payments » (Compétence), which opens the tab « Agent »; « Aucun résultat pour « xyzzy » » when nothing is found. Choosing an API opens the catalogue on the page of the API, an operation or a field on the page of the operation.

## Search the catalogue for an agent

Context: API Foundry MCP, then Catalogue. Trigger: an agent connected by a person calls the tool `search_apis` with a text `q` at the address of API Foundry MCP (`/mcp/api-foundry/catalogue`), with an agent token issued for that address with the scope `api_foundry.catalogue`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Checks | Gateway (API Foundry MCP, ADR-001) | the agent token | its issuer and signature, its expiry, its audience (the public address) and its scope; refused 401 (expired, forged, no audience) or 403 (another service, no scope) before any call |
| Asks | Gateway | URL elicitation (JSON-RPC error -32042) | the first call of a session that holds no token of the person: the person signs in at the identity provider of the instance, in their browser |
| Trigger | Query | `SearchCatalogue` (unchanged, `GET /api/portal/search?q=…`) | `Text: text`, called by the gateway with the person's own token for the Foundry API, never the agent's (the gateway drops `Authorization` and `Cookie`) |
| Outcome | Tool result | `search_apis` | the JSON of `GET /api/portal/search` as it is: at most 50 results with their total, the same answer the top bar gives the person |

Rules:

- **The agent sees what the person sees.** The tool is the search of the top bar, called with the person's token: the same results, the same total, the same empty answer for a private and an unknown term. The internal view is the only one the catalogue keeps: the agent never sees a private API of another space.
- **Read only.** The configuration plan of API Foundry MCP (`deploy/mcp/configuration`) exposes `GET /api/portal/search`, renamed `search_apis` by a CustomTools artifact, beside the other tools an agent reads with ([get_operation](../agent-context/README.md#read-an-operation-through-api-foundry-mcp), [get_changes](../agent-context/README.md#read-the-changes-since-a-version-through-api-foundry-mcp), [get_guide](../api-guides/README.md#give-the-guides-to-an-agent), [get_agent_card](../agent-cards/README.md#give-the-card-to-another-agent), [get_contract_text](../contract-evolutions/README.md#read-the-text-of-a-contract), [get_contract_score](../contract-score/README.md#read-the-points-from-an-agent-or-a-terminal), [get_team_context](../agent-team-context/README.md)).
- **No token, no secret.** No answer of the server, to the agent or to the person's browser, an error included, carries a token (the agent's, the person's) or a secret of the stack (client secrets, keys of the control plane and of the gateway, the person's password).

Observed: `search_apis` with `remboursement` gives refunds.create of acme-payments, `payments-team`, `2.3.0`, `divergences` 0 / 0 / 0 checked at 2026-12-08T10:20:00Z; with `merchantReference` and `payments-team`, the bytes of the top bar for the same person; an agent token expired ten minutes ago is refused 401, a token of the Foundry API 403.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Search the catalogue | #548 AC-02 (an operation by its group, with the team, the version and the dated divergences of its API), AC-03 (a field, a team), AC-05 (an absent and a private term, the same empty answer) |
| Search the catalogue for an agent | #548 AC-02, AC-03 (the answer of the top bar for the same person), AC-04 (a token expired ten minutes ago, a token for another service), AC-05 (no token nor secret in any answer of a session) |
| Search the catalogue | #535 AC-01 (an API by a word of its name, with its team and its version, leading to its page), AC-02 (the operations and fields with their API, leading to the page of the operation), AC-03 (« Aucun résultat pour « … » », the same answer for a private and an unknown term), AC-04 (the index built again after the pass that sees an import), AC-05 (words, case and accents), AC-06 (order), AC-07 (at most 50, with the total) |
| Search the catalogue | #1153 AC-01 (a method of a gRPC service by a field, a message or its description), AC-02 (a private service, one without owner, a partner find nothing more) |
| Search the catalogue | #1148 AC-01 (an operation of a GraphQL API by a field, an argument, a type or its description), AC-03 (a private API, one without owner, a partner find nothing more) |
| Search the catalogue | #1134 AC-01 (a channel by a field or a message), AC-04 (a private API, one without owner, a partner find nothing more) |
| Search the catalogue | #1082 AC-01, AC-04, AC-05 (an API by a skill of its agent) |
| Search the catalogue for an agent | #982 AC-01 (the status and the percent of each API found) |
