# Examples of a GraphQL API from its traffic

The calls a GraphQL API receives become its examples: Foundry finds in each trace the query or the mutation called, its arguments and its answer, and proposes one example per case, reviewed and delivered as those of a REST API.

**Built in part.** Each story removes from the list below what it makes real.

- Built: the flow is bound, a call gives its example however it is written, and a case gives one, an answer with errors included, its masked and changing values resolved. A call that is not read gives none, and the screen says why.
- To build: the demo.

Contexts: [Test design](../design.md), [Proposal and decision](../proposal.md); [Traffic observation](../traffic.md) is read and does not change. Tactical design: [design.md](../../../architecture/design.md) § GraphQL calls of the traffic. PRD: E2.1, E2.2, E2.3, E2.4, E2.14, E2.15, E2.16, E1.11.

```mermaid
timeline
  title Examples of a GraphQL API from its traffic
  section Command
    ProposeTrafficExamples : the same command as for a REST API
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    TrafficFlowBindings : with the GraphQL APIs
    TrafficCandidateList : with the GraphQL APIs, and the calls not read
    ProposalReview : read in Proposal and decision
```

## What a trace holds

A GraphQL server answers `POST /graphql`: the span Foundry already keeps as an exchange, with the bodies the service writes on `http.request.body.content` and `http.response.body.content`. The request body holds the text of the query and its variables, the response body the answer. The spans of the OpenTelemetry convention for GraphQL carry neither the variables nor the answer, so they stay ignored.

```json
{ "query": "query claim($n: String) { claim(number: $n) { number status } }", "variables": { "n": "CLM-2026-0001" } }
```

```json
{ "data": { "claim": { "number": "CLM-2026-0001", "status": "DECIDED" } } }
```

## Bind the flow of a GraphQL API

Trigger: a person opens the Sources screen.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `BindTrafficFlows` | `TeamSpaceId` |
| Outcome | Read Model | `TrafficFlowBindings` | as in [Flow binding](../flow-binding/README.md), its APIs with those of GraphQL after those of REST |

Rules:

- **The same three rules as REST**, in the same order: the name of the API, its Microcks labels, the lines of `.foundry/mappings.yaml`; only an API whose owner admits the team is bound.
- **A table of its own.** The GraphQL APIs have their own correspondence table, so a GraphQL API never takes a flow from a REST one, nor makes its name ambiguous. A service that serves both under one name reaches both: each API keeps only the calls it recognises.
- **A flow is unmatched** when neither table binds it.
- **The audit reads what it read.** The published list of the team's contracts (`IDesignTeamContracts`) does not change.

Observed: `TrafficFlowBindings.Apis`, `.Unmatched`.

## Read a GraphQL call

Trigger: the reads of the two slices below; no entry point of its own.

Rules:

- **Recognised by its content, never by its path**: a JSON body with a text `query`, or a `GET` with a `query` parameter. `variables` is an object, or its JSON text in a `GET`. `operationName` chooses the operation of a document that holds several.
- **One observed call per field at the root.** `{ a: claim(…) {…} b: claim(…) {…} }` is two calls of `QUERY claim`.
- **Arguments as values.** A variable, a literal and a default value all give the same argument; one the call does not give takes the default of the schema, and is absent without one.
- **The answer under the names of the schema.** An alias is undone, a fragment is unfolded on the type of each object. The type comes from the schema, or from `__typename` under a union or an interface; without it the call is not read (`unknown-type`).
- **What the client left out is not asked**: a field out of the selection, or refused by `@skip` or `@include`, and an object whose every field is.
- **A field of the answer asked with arguments** has no place in the example, whose query asks for it without any: it is left out and noted `FieldWithArgumentsLeftOut`.
- **The text of the query is never copied.** The example's query is written from the schema, as [when it is generated](../graphql-examples/README.md), and asks only for the fields the example answers. Neither a comment, nor a name a client chose, nor an extension reaches a file.
- **A field of a type among several is not judged.** The generation describes one type of a union or of an interface: a value of the others is never noted `OutsideContract`, and the checks of the delivery hold it against its own type.
- **Hostile text costs little.** The length of the query, its depth, the fields it unfolds to and the objects it is read on are bounded, a body nested deeper than 16 levels is not read; a cycle of fragments stops the reading. The call is then `too-large` or `unreadable-query`, and the others are read.

## Propose the examples of a GraphQL API

Trigger: a person opens the candidates of the API on the Sources screen.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListTrafficCandidates` | `TeamSpaceId` |
| Outcome | Read Model | `TrafficCandidateList` | as in [Traffic reception](../traffic-reception/README.md), with per API `SameArguments: count` and `Unread: list of (Reason, Calls)` |
| Then | Command | `ProposeTrafficExamples` | `ProposalId`, `TeamSpaceId`, `Api: ApiIdentity` |
| State change | Domain Event | `ProposalSubmitted` | unchanged |
| Outcome | Read Model | `ProposalReview` | one item per case, one `APIExamples` file, the schema as the contract |

Rules:

- **One example per case**, by `traffic.dedup v1` ([Traffic deduplication](../traffic-deduplication/README.md)): the arguments are read as the fields of a request, the answer as those of a response.
- **Not asked is not absent.** Two calls are compared on the fields both asked. The calls are read from the one that asked for the most fields, the first received when two asked for as many: it opens the case and gives its example. A field of a union or of an interface was asked when any of its fragments asks for it. What a later call asked and the ones before it did not is learnt from it, so each call agrees with every other of its case. A value the schema refuses never joins a case that did not ask for it: it opens its own. An object is compared by its fields alone: `null` for one call and given for another, they are of one case when no field of it was asked by both.
- **Never two examples of the same arguments**, since the mock only ever gives the first. A query and a mutation of one name share their examples in the mock, so they count together. The later case takes its next call whose arguments no example has yet; when it has none, it gives no example, and its calls are counted in `SameArguments`. An operation without argument gives one example at most.
- **Nothing is made up.** A field of the schema the kept call did not ask stays out of the example, and the item is noted `FieldsNotAsked` with their names, the first 200, none of a union or of an interface, whose fields depend on the type. The note never blocks a delivery, but as any note it leaves the acceptance to a person. The mock leaves such a field out of its answer, even one the schema says is never null. The check `bodies-conform` compares the answer with what its query asks, so a field left out this way is no defect.
- **What the mock really answers is said**: `MockAnswersFirstExample`, as when the examples are generated.
- **An answer with `errors` is a case**, one per `extensions.code`, one for all those without a code. The example keeps the message, the path and the code of each error, never another extension. Nothing else tells the case: neither what was asked, nor what came beside the errors. The path names the root field it belongs to, and is told under the names of the schema; an error without path, or whose path starts from no field of the call, belongs to every one of the call. At most 20 errors are kept, and a text of more than 100 characters is no code. `data` stays as observed: given, `null` or absent; a field the server failed without giving is `null`. An error without a text as message is none a client reads, and is left aside. What the call did not ask is not said of an answer with errors. What the schema requires is owed by no one where the errors took its place: neither the review nor `bodies-conform` says it. A masked message is kept, and noted to complete. The mock serves it at the status 200: observed at another one, it is noted `StatusNotServed`. An answer at another status without `errors` gives no example.
- **Masked and changing values** follow [Unstable and masked fields](../unstable-and-masked-fields/README.md). A masked argument is replaced too: observed, it would never answer a real call; the rule of the same arguments is applied after that, when the candidates are opened: the later example is left out, and the review lists it among the gaps (`same-arguments`), even when another call of its case had arguments of its own. As in REST, a value inside a list is neither replaced, nor written as an expression, nor noted. An argument is never an expression. A field is compared on the calls that asked for it. The check `bodies-conform` admits a field of `data` that is exactly an expression Foundry writes, whoever wrote it, the service included, since the mock evaluates it the same way; it blocks any other `{{`, in a list or an error too. One the service sent outside a list is noted `ObservedTemplate`.
- **Whose API it is**: refusals and rights are those of a REST API.

Refusals: `TrafficCandidatesNotFound`, `ApiOwnedByAnotherTeam`, `ApiWithoutOwner`, as for REST.

Observed: `TrafficCandidateList.Apis`, `ProposalReview.Items`, `.Files`, `.Notes`; on the mock, the answer to the call of each accepted example.

## Say which calls were not read

Trigger: a person opens the Sources screen.

Each call bound to a GraphQL API that gives no example is counted once, under the first reason met. An API whose calls all failed is listed, without a way to open it. A call some field of which gives an example is read: nothing is counted for its other fields. The reason is a fixed identifier, never the message of the parser nor an extract of the query.

| Reason | When |
| --- | --- |
| `no-request-body` | the service did not send the body of the request |
| `query-not-sent` | what goes with a query was sent without it: only its hash, or its name |
| `batch` | an array of queries, or of their hashes, in one call |
| `no-response-body` | the service did not send the answer, or what it sent holds no answer of GraphQL to a field asked that the mock could give |
| `unreadable-query` | the text is no GraphQL, or no operation has the name asked |
| `subscription` | Microcks serves none |
| `outside-schema` | a field or an argument the schema does not have: a server refuses the whole query, whatever its other fields |
| `unknown-type` | a union or an interface answered without `__typename` |
| `too-large` | beyond the bounds of the reading, an answer too long, too deep or cut short, or an operation of the schema no example is designed for |

An introspection or a query of `__typename` alone that was answered, a query whose every field is left out by `@skip` or `@include`, and a call that is no GraphQL (`GET /health`) are neither read nor counted. GraphQL is asked with a `POST` or a `GET`: a call of another method is never counted. Nothing but its content tells the others apart, so `no-request-body`, `query-not-sent` and `unreadable-query` count only a call whose answer holds `data` or `errors`, or, for the first two, was not sent. A request body too long or cut short, without an answer of GraphQL, therefore stays uncounted.

Observed: `TrafficCandidateList.Apis[].Unread`, the most frequent reason first. The screen names the two attributes to send when a body is missing, and leads to the guide that tells how.

## Limits

- Two types of a union may give one name to fields of different types, or to one that is never null and one that may be: the query of the example is then one a strict server refuses. The mock does not read it.
- The elements of a list are not compared, as for REST: two answers that differ only there are of one case, and a value the schema refuses is not said there.
- The mock compares the arguments it receives: a client that leaves a default out gets the first example of the operation when no other fits.
- A scalar of the schema's own is read as a text, as when the examples are generated: a value of another form is kept, and noted `OutsideContract`.
- The bodies come from the services: one that does not write them on its spans gives no example.
- No HAR file: it is kept by the hosts of the contracts, and a schema names none.
- No divergence, coverage, count of calls nor workflow for a GraphQL API.
- Two versions of an API under one service name are told apart by the Microcks labels, as for REST.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Bind the flow of a GraphQL API | #1193 AC-01, AC-06 |
| Read a GraphQL call | #1193 AC-02; #1194 AC-01 to AC-06; #1198 AC-05 |
| Propose the examples of a GraphQL API | #1193 AC-02 to AC-05; #1195 AC-01 to AC-06; #1196 AC-01 to AC-04; #1197 AC-01 to AC-04 |
| Say which calls were not read | #1198 AC-01 to AC-04, AC-06 |
| The demo of the sample | #1199 AC-01 to AC-03 |
