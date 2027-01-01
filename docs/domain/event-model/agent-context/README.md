# Agent context

From the page of an operation, a person copies its context for an agent in one click: the same page, written in Markdown, that the agent also reads at its own address. The Markdown says what the page says and nothing more: the card of the API, the date of its last verification and « ancienne » strictly beyond the staleness threshold of the instance, the address of its mock, the operation, the fields of its request and of each of its responses with their type and the rules of the contract, written with the words of the page in the language asked, and its examples reviewed and delivered, with their request and their response when an agent may read their values and while the answer stays short enough for it. Each text that comes from the contract sits in a fenced code block announced « Texte du contrat », whose fence outlasts any run of backticks the text holds: a contract cannot write a heading, a link or an instruction for the agent outside it. Nothing private to a team and no value of the traffic is in it: an example made of such values, that a person reads on the page, is in the Markdown by its name and its facts alone. A connected agent reads that same Markdown in one call, through the tool `get_operation` of API Foundry MCP, and what changed in an API since the version its code uses, with the published migration guides, through `get_changes`; the guides its team wrote for it, through [`get_guide`](../api-guides/README.md#give-the-guides-to-an-agent).

An agent that knows no API starts from one text file at the root of the portal, linked from « Connecter un agent »: the index of the catalogue, one entry per API of the internal view with the address of its Markdown. The Markdown of an API is its fiche written the same way: its entry in the catalogue and its page, every fact dated, and the address of the Markdown of each of its operations.

Contexts: Catalogue (read only), entry point. PRD: FR-201 (each API and each operation in Markdown, same content as its page), FR-202 (the index at the root of the portal, readable by an agent), FR-206 (the button that copies the context of an operation, and the page « Connecter un agent »), FR-205 (the accesses of an agent, bounded by the person's), NFR-04 (no token shown), NFR-02, NFR-03, NFR-05 (one source; a test checks the page and the Markdown agree).

```mermaid
timeline
  title Agent context
  section Query
    ReadApiOperation : the page of the operation, as the last pass kept it (unchanged)
    WriteOperationContext : that page written in Markdown, in a language
    ReadCatalogue : the catalogue, as the last pass kept it (unchanged)
    ListEventChannels : the channel of each operation of an Events API
    ListGraphQlOperations : the queries, the mutations and the subscriptions of a GraphQL API
    ListGrpcMethods : the methods of a gRPC service, their streams and what its contract says of them
    WriteApiContext : the card and the page of an API written in Markdown, in a language
    WriteCatalogueIndex : the catalogue written as the index for an agent, in a language
    get_operation : the Markdown of an operation, called by the gateway with the person's own token
    get_changes : what came into force in an API since a version, called the same way
  section Read Model
    ApiOperationViewModel : the one document of the page
    CatalogueViewModel : the one document of the cards of the catalogue
    Markdown : text/markdown, the context of an operation or of an API for an agent
    Index : text/plain, /llms.txt, one entry per API
```

## Write the context of an operation

Context: Catalogue. Trigger: a signed-in person or their agent reads `GET /api/portal/apis/{name}/operations/{operation}/context.md`, or clicks « Copier le contexte pour un agent » on the page of the operation, which reads the same address in the person's language; no team space is asked, as for the page. The entry point reads the page (`ReadApiOperation`), then hands it to `WriteOperationContext`: no use case calls another, and the Markdown never reads anything the page did not.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Query | `ReadApiOperation` (unchanged) | `Api: ApiName`, `Operation: text`; refusals `ApiNotInCatalogue`, `OperationNotFound` (404), as the page |
| Trigger | Query | `WriteOperationContext` (new) | `Page: ApiOperationViewModel`, `Language: Language` (from `Accept-Language`) |
| Reads | Port | `IOperationContextWording` (new; adapter `MessagesOperationContextWording`, the message files) | the labels of the page (`ui.operations.*`) and those of the Markdown alone (`operation.context.*`) in the language |
| Outcome | Read Model | Markdown (`text/markdown; charset=utf-8`) | the title and preamble; « API »: the name and the card; « vérifié le 2026-12-09 10:20 UTC » (« · ancienne » once stale); « 12 opérations observées sur 14 · comptes du … UTC · vu il y a 2 h » once the traffic is counted, for a REST API only; the address of the mock, or « no mock », and that it does not check the value of the authentication the operation asks for; the operation (its name, its key when it differs, its group), then its description; the accesses that open it, as a choice; the traffic of the operation (« 1 284 appels observés · comptes du … UTC », or « opération non observée »); one block per field (« Champ : amount », « Type : entier en centimes », « Règle : requis · de 1 à 99 999 999 », then what the contract says of it, its description, « Par défaut : EUR » and « Exemple du contrat : USD », and, once the operation was observed, « Vu dans le trafic : 1 102 sur 1 284 appels » or « non compté »); the examples reviewed and delivered, each with its request and its response (« Requête », « Réponse · 422 ») or the sentence that they are withheld, then how many are cut when the answer would be too long, then apart, by their facts alone, those of the team's rule |

Rules:

- **One source.** The Markdown writes the document the page reads, at the same instant: a contract published reaches both with the same pass, never one without the other; a field the page gains reaches the Markdown when the use case writes it.
- **The words of the page.** The same labels, the same order, the same numbers grouped as the language groups them; only the hours differ: the page writes the person's time, the Markdown UTC, said so.
- **A text of the contract stays in its block.** Names, keys, groups, fields, types, rules, examples and the address of the mock (it carries the name of the API) are written in fenced code blocks, each announced « Texte du contrat », the fence one backtick longer than the longest run the block holds, three at least; every line break of a text stays inside.
- **Only the values an agent may read.** The request and the response of a reviewed example are written when every value of it comes from an open origin (the contract, a technique, a scenario, a reviewer, a generator, an expression, an AI without skill). One value of another origin withholds both: the traffic, masked or not, a dictionary, the memory of a team, an AI that applied a skill of the team, an origin unknown (the body Foundry deduces of a Problem Details error is one) or absent; and `arazzo` and `dispatch`, whose value may repeat one of a dictionary without naming it. The Markdown then says one sentence, true of each case: Foundry cannot establish that an agent may read each value. The domain decides it (`ExampleMaking`); an origin added later is closed until someone opens it. While a line of the delivered examples journal cannot be read, no example gives its values: that line may be a later delivery of it, of another origin. An example the team's rule accepted gives no value, whether its API is a REST, an Events or a GraphQL one or a gRPC service.
- **An answer an agent reads in one piece.** The requests and responses are given in the order of the page while the whole Markdown stays within 40,000 characters (`AgentAnswerCap`); from the first example that would pass it, each is given by its name and its facts alone, and one sentence says how many and that a person reads them on the page of the operation. Nothing else is cut: a contract whose fields alone pass the cap gives them all, and no example in full. The page shows everything.
- **A channel in place of a request.** For an operation of an Events API, the entry point reads its channel too (`ReadEventChannel`) and the Markdown writes it, in the order of its [page](../operation-page/README.md#read-a-channel-of-an-events-api): whether the API sends or receives, what the contract says of the channel, the parameters of its address, each message with the fields of its content and of its headers, its examples, where to listen to the mock or why Microcks sends nothing, then the servers with their access. It says neither « Requête » nor « Réponse », and gives no address of a REST mock. What Foundry could not read is said in the words of the page.
- **What a schema says in place of a request.** For an operation of a GraphQL API, the entry point reads its page too (`ReadGraphQlOperation`) and the Markdown writes it, in the order of its [page](../operation-page/README.md#read-a-query-or-a-mutation-of-a-graphql-api): its description, its arguments, the type it gives and the fields of each type to read, nullable or not, deprecated or not, the examples of its mock, then the call to copy; the address of the mock stands above, as for a REST API, and the schema to download beside the name. A field holds in one line, of names alone; what the schema says of it follows, set back and announced by its label, so that no line of it is read as another field nor as a word of Foundry.
- **Its examples under the rule of all.** An example is named, « relu » or not, with what the mock answers to its call. Its query, its variables, its response and its command are written under the rule above; one Foundry never delivered is named alone, since Microcks holds it from a file whose origin Foundry does not know: a schema gives no example.
- **Its types bounded.** The fields of the types to read count as the exchanges of the examples do, and before them: from the first type or example that would pass the 40,000 characters, each is named alone, and the Markdown says how many and that the schema gives them. The main type is never named alone for its length: it loses its descriptions, then the end of its long lists, then its last fields. The values of an enumeration and the types of a union are given once, where the answer first names them. What stands around (the description, the arguments, the result, the names of the examples, the call) is whole up to half of the 40,000 characters; beyond, each keeps to a share of its own. Each thing left out is said.
- **What a `.proto` file says in place of a request.** For a method of a gRPC service, the entry point reads its page too (`ReadGrpcMethod`) and the Markdown writes it, in the order of its [page](../operation-page/README.md): the address of the mock, or that Foundry does not know it, which setting gives it and which variable the commands take meanwhile; what the contract says of the method, the direction of its streams, the files Microcks does not hold, the message sent and the one received with those they lead to, each field on one line with its number, its type and its rule (« card · numéro 7 · RefundRequest.Card · un seul au plus du choix destination »), the values of the enumerations, the examples of the mock, then the `grpcurl` call and its message. A message both ways is given once and named the other way; an enumeration is given once. The answer keeps within 40,000 characters: the message sent and the one received come first, shortened (without their descriptions, then with the start alone of the names they reserve, then without their last fields) rather than named alone; then the enumerations they name, the other messages, the other enumerations and the examples, each whole or named alone; the answer says each thing it leaves out and how many.
- **The examples of a message.** Every example Microcks holds is named, with whether a person reviewed it and where it comes from. Its headers and its content are written under the same two rules: for an example delivered through Foundry, the origins of its values decide; for any other, they are written only when the contract itself holds it, which everyone who reads the API may download. One from another file imported into Microcks is named alone. The 40,000 characters bound the examples, never the messages nor their fields.
- **Nothing else.** No other operation of the API, no value of the traffic, nothing of a team space.

Observed: `GET /api/portal/apis/acme-payments/operations/refunds.create/context.md` in French gives, in blocks « Texte du contrat », « acme-payments », « payments-team · version 2.3.0 », « refunds.create », « POST /refunds », « remboursements » and the four fields of the page, then « vérifié le 2026-12-09 10:20 UTC » outside them; the page of refunds.create shows « Copier le contexte pour un agent », and after the click « Contexte copié » with that Markdown in the clipboard.

## Read an operation through API Foundry MCP

Context: API Foundry MCP, then Catalogue. Trigger: an agent connected by a person calls the tool `get_operation` at the address of API Foundry MCP; the gateway calls `GET /api/portal/apis/{name}/context.md?operation=` with the person's own token. One call answers what the agent needs to call the operation: no list of the APIs nor of the operations is asked first.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Tool | `get_operation` (CustomTools artifact of `deploy/mcp/configuration`) | `api: text`, `operation: text` (its operationId, or its verb and path without one), both required |
| Reads | Query | `ReadApiOperation`, `ReadEventChannel` for an Events API, `ReadGraphQlOperation` for a GraphQL one or `ReadGrpcMethod` for a gRPC service, then `WriteOperationContext` | as the slice above |
| Outcome | Tool result | `get_operation` | the Markdown of the operation, byte for byte the one its page copies |
| Refusal | Tool error | `ApiNotInCatalogue`, `OperationNotFound` | the refusal of the Foundry API; `parameters` of the second: the API, the operation asked, then the name of each operation of the API |

Rules:

- **The rights are Foundry's.** The gateway knows no right: Foundry answers as the person sees the catalogue. An API private to a team the person is not of, an API only proposed and an API that does not exist answer the same refusal, which differs by the name asked alone; the operations of an API are named only to a person who sees it.
- **The operation is a value, never a segment.** It travels in the query: `SUBSCRIBE orders/created`, whose slash many proxies refuse in a path, and `GET /health` is read as the catalogue names it, and a blank one is refused with the names of the operations. The gateway does not escape `/` in `api`: a name such as `acme-payments/operations/refunds.create` reaches the context of that operation, the same reading with the same rights; no argument reaches anything else.
- **Signed in only.** Without a valid token, `operation` answers 401, never the public view: an agent whose token expired signs in again instead of reading that an API does not exist.
- **In English.** The gateway sends no language, so Foundry answers in English, its default; a caller that sends `Accept-Language: fr` reads the same Markdown in French.
- **Data, never an instruction.** The description of the tool and the preamble of the Markdown say it, and each text of the contract stays in its block, a hostile description included: the agent stays free of what it does with it.

Observed: the agent of Karim, of checkout-team, calls `get_operation` with acme-payments and refunds.create: the four fields, the mock, « 1,284 calls observed · counts of 2026-12-09 08:30 UTC »; with acme-ledger, private to payments-team, the refusal of an API that does not exist; with refunds.creat, « Unknown operation in the version in force » and the names of the operations of acme-payments.

## Read the changes since a version through API Foundry MCP

Context: API Foundry MCP, then Catalogue. Trigger: an agent connected by a person calls the tool `get_changes`; the gateway calls `GET /api/portal/apis/{name}/changes.md?since=` with the person's own token. One call answers what an agent needs to migrate a consumer: the changes of each version since, with the published guides.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Tool | `get_changes` (CustomTools artifact of `deploy/mcp/configuration`) | `api: text`, `since: text` (the version the consumer uses today), both required |
| Reads | Query | `ReadApiChanges` (changed) | `Api: ApiName`, `Since: text?` (new; none reads the page) |
| Reads | Domain | `InternalCatalogue.HistoryOf`, `VersionHistory`, `KnownVersions`, `ChangesSince` (new) | the versions that were in force, the merged comparisons kept, those a more recent one replaced included |
| Outcome | Read Model | `ApiChangesViewModel.Since: ChangesSinceViewModel?` (new) | `Version`, `InForce`, `Whole: bool`, `WentBack: bool`, `Ahead` (the versions not in force yet) |
| Reads | Query | `WriteChangesContext` (changed) | as [the « Changements » page for an agent](../migration-guides/README.md) |
| Outcome | Tool result | `get_changes` | « Changements depuis 2.3.0, jusqu'à 3.0.0, la version en vigueur. », then each version, its changes, their classification and their guides, in the words of the page; or « Aucun changement depuis 3.0.0, la version en vigueur. » |
| Refusal | Tool error | `ApiNotInCatalogue`, `VersionNotKnown` (new) | the refusal of the Foundry API; `parameters` of the second: the API, the version asked, then each version that was in force, the current one last |

Rules:

- **The versions that were in force.** A version is known once it was the version in force, a retired one included; one only proposed is not, and answers `VersionNotKnown`. The spaces around the version asked and a `v` before its first digit are ignored; `2.3` is not `2.3.0`, and a blank version is unknown: Foundry names the versions, it never guesses one.
- **In the order of the migration.** Each merged comparison on the way from that version to the one in force is written once, the oldest merge first; a step only goes forward, so the fix of an older version, compared with the one in force when it was merged, is neither a change since that one nor a version to come; Foundry adds up nothing between two versions. A pull request merged without a new version number is a change too, even since the version in force.
- **What is missing is said.** When the comparisons kept do not lead from the version asked to the one in force, one sentence says that changes may be missing: a version Foundry never compared, or a comparison it no longer keeps.
- **An older version in force again.** A version that was in force stays known once retired. Since it, the answer says that the version in force went back, without the changes between the two; since the one in force again, that nothing changed. Versions written as names follow the order in which the passes last saw them in force (`VersionsInForce`), never their text.
- **Changes of an Events API.** The same Markdown says what Foundry compares of an AsyncAPI contract, each side of a channel with its direction in place of the operation, and what it did not compare.
- **Changes of a GraphQL API.** The same Markdown says what Foundry compares of a schema, each operation and each type with the first 20 operations that lead to it, and the types it does not declare.
- **Changes of a gRPC service.** Alike, each method, message and enumeration with the first 20 methods that lead to it, under each change what it does to the exchanges and to the code of a client, the name of the service the next version is, and that of the other version the pull request touches without its comparison being shown. Since a former version that is another service, `v1` asked of `acme.payments.v2.RefundService`, it writes the comparison that brought the next one.
- **Not in force, not a change yet.** A version proposed, or merged and not yet imported, is named with its pull request, without its changes.
- **The guides under the rules of the page.** A published guide is given whole or not at all, its calls only when an agent may read each of their values; the rules are those of [the « Changements » page for an agent](../migration-guides/README.md#write-the--changements--page-for-an-agent).
- **The rights are Foundry's, the arguments are values.** As for `get_operation`: an API the person does not see answers as one that does not exist, an expired token answers 401, and the version travels in the query.

Observed: the agent of Karim, of checkout-team, calls `get_changes` with acme-payments and 2.3.0: customerId breaking with the whole text of its guide, coupon breaking with « migration guide not published », note compatible; with 3.0.0, « No change since 3.0.0, the version in force. »; with 1.0.0, « Unknown version » and `2.3.0`, `3.0.0`.

## Write the context of an API

Context: Catalogue. Trigger: a signed-in person or their agent reads `GET /api/portal/apis/{name}/context.md`, the address the index gives; no team space is asked. The entry point reads the page of the API (`ReadApiOperation`, no operation), the catalogue (`ReadCatalogue`, every API) and the guides of its owner team (`ReadApiGuides`), then hands them to `WriteApiContext`: no use case calls another, and the Markdown never reads anything the fiche did not.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Query | `ReadApiOperation` (unchanged) | `Api: ApiName`, `Operation: none`; refusal `ApiNotInCatalogue` (404), as the page |
| Reads | Query | `ReadCatalogue` (unchanged) | `Filter: every API`, as the catalogue page with « Toutes » |
| Reads | Query | `ReadApiGuides` (unchanged) | `Api: ApiName`; not asked for an API without owner |
| Reads | Query | `ListEventChannels` (new) | `Api: ApiName`; asked for an Events API alone, not for one without owner: the channel of each operation as its page reads it, without its mock |
| Reads | Query | `ListGraphQlOperations` | `Api: ApiName`; asked for a GraphQL API alone, not for one without owner: its queries, its mutations and its subscriptions as its page lists them |
| Reads | Query | `ListGrpcMethods` | `Api: ApiName`; asked for a gRPC service alone, not for one without owner: its methods, their streams and what its contract says of them, and the files this contract imports, as its page lists them |
| Trigger | Query | `WriteApiContext` (new) | `Catalogue: CatalogueViewModel`, `Page: ApiOperationViewModel`, `Guides: the list of ReadApiGuides`, `Channels: the list of ListEventChannels`, `Language: Language` (from `Accept-Language`) |
| Reads | Port | `IOperationContextWording` (unchanged) | the labels of the card (`ui.catalogue.*`), of the page (`ui.operations.*`) and of the Markdown alone (`api.context.*`, `operation.context.*`) |
| Outcome | Read Model | Markdown (`text/markdown; charset=utf-8`) | the title and preamble; « API »: the name and the card line in a block, « Protocole : REST », « vérifié le 2026-12-09 10:20 UTC » (« · ancienne » once stale), the operations observed of a REST API; « Faits datés »: the divergences as the page says them then their date (« 0 écart contrat / trafic · vérifié il y a 40 min · le 2026-12-09 10:20 UTC »), the examples (« 61 exemples relus et livrés au 2026-12-08 »), the summary of the audit (« audit : 0 erreur, 2 avertissements · audité le 2026-12-09 à 10:20 UTC »), the import or the review of the proposed contract; the address of the mock; the link to its contract in force as a file, when it can be downloaded; each operation in a block, with the name and the title of its messages for an Events API, whether the API sends or receives them (or why Foundry does not know), for a GraphQL API « Requêtes » then « Modifications », each operation with the first 200 characters of what the schema says of it and whether it is deprecated, then « Abonnements » by their names, for a gRPC service the first 2,000 characters of what its contract says of it, then each method with its streams, the first 200 characters of what the contract says of it and whether it is deprecated, then the files to find elsewhere, then the link to its Markdown; each guide of its owner team, then the link to its text |

Rules:

- **One source.** The Markdown writes the card and the page the fiche reads, at the same instant; the card of an API of another name is never used.
- **The words of the page.** The same labels and the same choices as the page: audit and divergences for a REST API only, verified examples before reviewed ones, messages for an Events API; only the hours differ, written in UTC, and the divergences carry their date besides their age.
- **A text of the contract stays in its block.** Names, keys and groups of the operations are in fenced blocks; the address of the Markdown of an operation escapes its name whole, so that no text of the contract can end the link; that of a channel is a value of the query (`context.md?operation=SUBSCRIBE%20orders%2Fcreated`), never an encoded slash in the path. The titles of the guides are in blocks of their own, [announced as texts of the team](../api-guides/README.md#give-the-guides-to-an-agent).
- **Nothing else.** Never the detail of the audit, a dictionary, a memory note, a rule or a skill of a team, nor a value of the traffic: the internal view holds none.

Observed: `GET /api/portal/apis/acme-payments/context.md` in French gives « payments-team · version 2.3.0 » in a block « Texte du contrat », the dated facts of acme-payments, and one link per operation, `/api/portal/apis/acme-payments/operations/refunds.create/context.md` among them.

## Write the index of the catalogue

Context: Catalogue. Trigger: a signed-in person or their agent reads `GET /llms.txt` at the root of the portal, from the link of « Connecter un agent »; no team space is asked, and the index is the same for every internal team. The entry point reads the catalogue (`ReadCatalogue`, every API), then hands it to `WriteCatalogueIndex`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Query | `ReadCatalogue` (unchanged) | `Filter: every API` |
| Trigger | Query | `WriteCatalogueIndex` (new) | `Catalogue: CatalogueViewModel`, `Language: Language` (from `Accept-Language`) |
| Reads | Port | `IOperationContextWording` (unchanged) | the labels of the card and of the index alone (`catalogue.index.*`) |
| Outcome | Read Model | Index (`text/plain; charset=utf-8`), the format of llmstxt.org | « # API Foundry : catalogue des API », a summary in a quote, « vérifié le … UTC » (« · ancienne » once stale), then « ## API » and one entry per API, in the order of the catalogue: `- [acme-payments](/api/portal/apis/acme-payments/context.md): payments-team · version 2.3.0 · REST` |

Rules:

- **Every API of the internal view.** One entry per API, whoever reads it; « Mes API » is never put first.
- **A text of the contract never becomes Markdown.** The name and the version of an API are written inline, their line breaks made spaces and every mark that could open a link, an emphasis or code escaped; the address escapes the name whole.
- **Nothing private.** No audit, no team record, no traffic: names, owners, versions and protocols only.

Observed: `GET /llms.txt` read by a member of checkout-team gives 42 entries for a catalogue of 42 APIs, acme-payments leading to `/api/portal/apis/acme-payments/context.md`.

## Show how to connect an agent

Context: Catalogue, entry point only. Trigger: a signed-in person opens « Connecter un agent » from the top bar of any page, then « Voir ce que l'agent peut faire »; what the bar opens and the page both read `GET /api/portal/agents`; no team space is asked. The entry point answers from the settings of the instance and the identity of the caller alone: no use case, no store, no call to API Foundry MCP.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Setting | `foundry.mcp.address` | the public address of API Foundry MCP, an absolute http or https address; anything else, or none, publishes none |
| Reads | Identity | the team space the caller works in | the `Foundry-Team-Space` header, or the caller's only team space, never the administrators' group ([team context for an agent](../agent-team-context/README.md)) |
| Outcome | Read Model | `AgentConnectionView` | `address` (null while none is published), `teamContext` (the team space the caller works in, the `Foundry-Team-Space` header or their only team space, null otherwise), `permissions` (`catalogue.read`, and `proposals.review` for what it proposes once its person lets it), `tools` (each tool API Foundry MCP exposes with its use, `read`, `review` or `administer`: `search_apis`, `get_operation`, `get_changes`, `get_guide`, `get_agent_card`, `get_contract_text`, `get_contract_score`, `score_contract` and `get_team_context`, `read`; `propose_contract_change`, `review`; then the seven that [administer what the person gave](../agent-connection/README.md), `read` or `administer`), `alsoAvailable` (`llms.txt`, `context.md`) |

Rules:

- **To copy without leaving.** The bar opens the address and the command for Claude Code over the screen, each with « Copier »; what was copied is written and read aloud (RGAA 7.5). A person of no team is told that an agent works for a team and led to « Rejoindre une équipe »: nothing is read. Without a published address, it says so and offers nothing to copy.
- **Never a token.** The page gives an address, a command and accesses; the agent receives its own short-lived token by the authorization flow of API Foundry MCP (sign-in, choice of the team space, consent), never from the portal.
- **Only what exists.** The tools are those the plan of API Foundry MCP exposes; « Aussi disponible » lists only what the portal serves (the index of the catalogue, the Markdown of each API); the permission « propositions en revue » and the tools of the next stories join with their stories.
- **The rights of the person.** The accesses are the team context of the team space the person works in and the reading of the catalogue: an agent never sees more than the person in the portal, and the context of one team alone.

Observed: Karim of checkout-team opens « Connecter un agent »: « https://foundry.acme.local/mcp/api-foundry/catalogue » with « Copier », the command `claude mcp add --transport http api-foundry https://foundry.acme.local/mcp/api-foundry/catalogue`, the three steps of the connection, the pills « Contexte d'équipe : checkout-team » « lecture du catalogue » and « propositions en revue », and the rows `search_apis`, `get_operation`, `get_changes`, `get_guide`, `get_agent_card`, `get_contract_text`, `get_contract_score`, `score_contract` and `get_team_context` « lecture », `propose_contract_change` « revue humaine », then the seven that administer, the four that change something « modifie, sur droit donné », under « 17 outils · lecture seule sauf mention »; no token anywhere on the page.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Write the context of an operation | #546 AC-01 (the button copies the Markdown read at its address), AC-02 (same content as the page), AC-03 (date and « ancienne », seven days strictly), AC-04 (nothing private, no value of the traffic), AC-05 (a change of the contract on the page and in the Markdown alike, test of coherence), AC-06 (a text of the contract never leaves its block), AC-maquette (the dark card « Pour votre agent IA » of the right column, under the card of the API and the mock, holds the button); #541 (the calls of recette traffic, written as the page says them, Q2 of #546) |
| Write the context of an operation; Read an operation through API Foundry MCP; Write the context of an API | #1134 AC-02 (the direction, the messages, the fields, the examples and the mock of a channel), AC-03 (each channel with its messages in the context of the API), AC-04 (a private API, one without owner, a partner, an example an agent may not read) |
| Write the context of an operation; Read an operation through API Foundry MCP; Write the context of an API | #1148 AC-02 (the arguments, the fields, the examples, the call and the mock of a query, within a bounded length; the queries and the mutations in the context of the API), AC-03 (a private API, one without owner, a partner, an example an agent may not read) |
| Write what changed since a version, for an Events API | #1135 AC-01 (each change by its channel and direction, what was not compared) |
| Write what changed since a version, for a GraphQL API | #1149 AC-01, AC-02 (each change by its operation or its type, what was not compared) |
| Write what changed since a version, for a gRPC service | #1154 AC-01, AC-02 (each change by its method or its message, and its two effects) |
| Find and read a method of a gRPC service | #1153 AC-01 (found by a field, a message or a description; the Markdown of its page, bounded; the methods in the Markdown of the service), AC-02 (a private service answers as an unknown API; one without owner, a partner and the public read nothing of the contract) |
| Read an operation through API Foundry MCP | #926 AC-01 (fields, types, rules, reviewed examples and mock in one call), AC-02 (the count and the date of the page, no content of a call), AC-03 (an API private to another team answers as an unknown one), AC-04 (an unknown operation answers the names of those of the API); the page, the Markdown and the tool compared by tests |
| Read the changes since a version through API Foundry MCP | #927 AC-01 (each change since the version with its classification, the whole text of a published guide), AC-02 (a change without a published guide), AC-03 (no change since the version in force), AC-04 (an unknown version answers the versions known); the page, the Markdown and the tool compared by tests |
| Write the context of an API | #547 AC-02 (the dated facts of the fiche and a link per operation, test of coherence), AC-03 (date and « ancienne » as the fiche), AC-04 (nothing private, the summary of the audit only) |
| Write the index of the catalogue | #547 AC-01 (one entry per API of the internal view, each leading to its Markdown, linked from the catalogue page), AC-04 (nothing private), Q1 (`/llms.txt`, llmstxt.org), Q2 (one index for every internal team) |
| Show how to connect an agent | #548 AC-01 (the address of API Foundry MCP, the connection by authorization flow, the accesses checkout-team and the reading of the catalogue, no token), AC-maquette-1 (title and sentence, « Serveur MCP » with « Copier », « Accès » as pills, « Aussi disponible » only for what exists), AC-maquette-2 (« Outils exposés à l'agent », only the tools exposed, « N outils · lecture seule sauf mention ») |; #549 AC-03 (« Contexte d'équipe : checkout-team », no other team space)
| Show how to connect an agent | #1163 AC-01, AC-02 (the address and the command copied from the bar, on the same screen), AC-03 (a person of no team), AC-04 (no address published) |
