# Grid of the points of a contract

The grid says what a contract earns, why, on which proof and how it is checked. It is the same for every API and no team changes it
([how the points are counted and shown](README.md)). The code that holds it is `ScoringGrid`; it carries the version of the grid.

## The strength of a proof

| Level | Meaning |
| --- | --- |
| Measured | an experiment shows an effect on agents or on developers |
| Standard | a published RFC, or the OpenAPI, AsyncAPI or CloudEvents specification, defines it; no measured effect was found |
| Draft | an IETF text not adopted yet |
| Practice | a known usage, without a standard nor a measure |
| Measured elsewhere | the effect was measured on tools or calls, not on events |

Every criterion counts in the points a contract could earn. One a standard or a measure proves is worth 5 points at least; one that rests on a
draft or a practice is worth 2, and only a standard or a measure may make a criterion mandatory for a status. The studies on
agents are recent, often small and mostly not peer reviewed: they give a direction, never a figure to promise to a team.

An open criterion of the page, and `explained` for an agent, tell this level and lead to the source, cited in full by the documentation of the site
(`references/contract-points-proofs`, one page per language). A practice has no link. Both live in the labels: `ui.score.proof.<criterion>` and
`ui.score.source.<criterion>`.

## How points are counted

- **In proportion, rounded down.** 7 operations out of 10 in order give 7 points out of 10.
- **A criterion without object leaves the total.** A contract without any content loses nothing on its examples.
- **The grid is not frozen yet.** Until it is, a criterion may be added or changed. A new version of the grid scores every contract again, says so in
  the history, and leaves [thirty days](README.md#when-the-grid-changes) before a status falls because of it.

## Counted now

### Understand

| Criterion (code) | Agents | Humans | Why | Proof | Level |
| --- | --- | --- | --- | --- | --- |
| Permitted values stated in the schema (`permitted-values`) | 15 | | A rule written in prose alone goes unseen, and the agent gets a wrong result without an error | [Probe of 27 providers](https://arxiv.org/pdf/2609.00035): 44 of 61 rules in prose fail in silence, 0 of 111 in the schema | Measured |
| Fields and parameters described (`described-fields`) | 15 | 15 | The value of a field is chosen from its description; without it, one asks the team | [Improved descriptions](https://arxiv.org/pdf/2602.14878): +5.85 points of success in median, and 67 % more steps; [study at Microsoft](https://www.microsoft.com/en-us/research/?p=354776): the worst obstacles come from the documentation | Measured |
| Operations described by a text no other has (`described-operations`) | 10 | 15 | This text decides which operation is called | [Rewritten descriptions](https://arxiv.org/html/2602.20426): success from 33.5 to 44.6 on tasks of several steps; the intent is one of the five factors of the [study at Microsoft](https://www.microsoft.com/en-us/research/?p=354776) | Measured |
| Examples present and accepted by the schema (`conforming-examples`) | 10 | 20 | An example shows the exact shape of a call, and lets one start without reading everything | [Added examples](https://arxiv.org/html/2503.14432v2): +1.9 to +4.9 points; [another study](https://arxiv.org/pdf/2602.14878) sees no loss without them; one of the five key factors for more than 440 developers at [Microsoft](https://www.microsoft.com/en-us/research/?p=354776) | Measured, shared results for agents |
| Operations with a unique identifier (`unique-identifiers`) | 5 | | It often becomes the name of the tool of the agent | [OpenAPI](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.0.3.md#operation-object): it must be unique | Standard |
| API presented (`presentation`) | | 10 | One knows what the API is for before reading it | Intent, one of the five factors of the [study at Microsoft](https://www.microsoft.com/en-us/research/?p=354776) | Measured |
| Summary and description, which differ (`explained-operations`) | 5 | 5 | The summary helps to choose the operation in a list, the description to call it well | [OpenAPI](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.0.3.md#operation-object): a short summary, and a verbose explanation; [Rewritten descriptions](https://arxiv.org/html/2602.20426) help agents | Standard |
| OpenAPI 3.1 or later (`standard-schemas`) | 5 |  | Its schemas are those of JSON Schema, which the tools of agents read as they are; before, they are close to it and need a translation | [OpenAPI 3.1](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.1.1.md#schema-object): the schema object is a superset of JSON Schema 2020-12 | Standard |
| Consistent names (`consistent-names`) |  | 2 | A name can be guessed from the others | No direct proof found | Practice |
| Dates with their format (`written-dates`) | 5 | 5 | Without a format, 03/04 is a day in March for some and in April for others | [RFC 3339](https://www.rfc-editor.org/rfc/rfc3339); [OpenAPI, data types](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.0.3.md#data-types) | Standard |
| Operations in groups (`grouped-operations`) |  | 2 | The operation one looks for is found sooner | No direct proof found | Practice |
| Link to a guide (`guide`) |  | 2 | The guide explains what the contract cannot say | No direct proof found | Practice |
| Agent card (`agent-card`) | 2 |  | Another agent finds the one of the API, and knows what to ask it and how to reach it | No direct proof found; the file is that of the [A2A protocol](https://a2a-protocol.org/latest/specification/) | Practice |

### Call without surprise

| Criterion (code) | Agents | Humans | Why | Proof | Level |
| --- | --- | --- | --- | --- | --- |
| Success response described by a schema (`described-success`) | 10 | 10 | One knows what comes back without calling | [OpenAPI](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.0.3.md#responses-object) | Standard |
| Complete server address (`complete-address`) | 5 | | An absent or relative address makes the call impossible | [Study of 80 contracts](https://arxiv.org/html/2507.16044v4): a cause of failure | Measured, share not found |
| HTTP methods used as defined: no body on GET, HEAD or DELETE (`methods-as-defined`) | 5 | 5 | Such a body may be ignored | [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.3.1); misused methods hinder reading ([105 participants](https://link.springer.com/10.1007/s10664-023-10367-y)) | Standard, measured for humans |
| Paths without a verb (`paths-without-verb`) | | 10 | The path names the resource, the method the action | [Same experiment](https://link.springer.com/10.1007/s10664-023-10367-y): the strongest effect of the 12 rules tested | Measured |
| Links between operations (`linked-operations`) | 5 |  | The answer shows the next call | [OpenAPI, Link](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.0.3.md#link-object) | Standard |
| Lists given in pages (`paged-lists`) | 2 |  | A long list is read piece by piece | [AIP-158](https://google.aip.dev/158) | Practice |
| One way to page (`one-way-to-page`) | 2 | 2 | What one learns on a list works on all the others | [AIP-158](https://google.aip.dev/158) | Practice |
| Servers described (`described-servers`) |  | 2 | One knows which server is for trials and which is the real one | No direct proof found | Practice |

### Recover after an error

| Criterion (code) | Agents | Humans | Why | Proof | Level |
| --- | --- | --- | --- | --- | --- |
| Expected errors declared: 400, 401, 403, 404 (`declared-errors`) | 10 | 10 | Otherwise the failure is found in production | [OpenAPI](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.0.3.md#responses-object) | Standard |
| Stable errors: 5 for one shared schema, 10 for `application/problem+json` (`stable-errors`) | 10 | | The cause is read in a fixed field, and the call corrected | [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457); [structured errors](https://arxiv.org/html/2606.05037v1): success from 60 to 97 % and from 47 to 87 % on two models, not proven on a third | Standard, measured on a close format |
| An idempotency key on each creation (`idempotent-creations`) | 5 | | An agent tries again; without a key it may create or pay twice | [RFC 9110, § 9.2.2](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.2.2); the header is a [draft](https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/) | Standard for the risk |
| Call limit (429) on the writes (`call-limit`) | 5 | | The agent knows it must slow down | [RFC 6585](https://www.rfc-editor.org/rfc/rfc6585) | Standard |
| Follow-up of a 202 (`followed-work`) | 5 | | A 202 does not say whether the work succeeded | [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110.html#section-15.3.3) | Standard |
| Duplicate foreseen on each creation: 409 (`declared-duplicates`) | 5 | 5 | After a doubt, one knows that the resource exists already instead of creating it again | [RFC 9110, § 15.5.10](https://www.rfc-editor.org/rfc/rfc9110.html#section-15.5.10): the conflict with the state of the resource | Standard |
| Delay before trying again (`retry-delay`) | 5 |  | The agent knows how long to wait | [RFC 9110, § 10.2.3](https://www.rfc-editor.org/rfc/rfc9110.html#section-10.2.3), [RFC 6585](https://www.rfc-editor.org/rfc/rfc6585) | Standard |
| Pace of the calls (`call-pace`) | 2 |  | The agent sets its pace before being refused | [IETF draft](https://datatracker.ietf.org/doc/draft-ietf-httpapi-ratelimit-headers/) | Draft |

### Act safely

| Criterion (code) | Agents | Humans | Why | Proof | Level |
| --- | --- | --- | --- | --- | --- |
| Authentication declared, or a public operation said to be (`declared-access`) | 10 | 10 | Nobody guesses which token to send | [Study of 80 contracts](https://arxiv.org/html/2507.16044v4); [OpenAPI](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.0.3.md#security-requirement-object) | Measured, share not found |
| Safe authentication: no password flow, no implicit flow, no key in the address (`safe-access`) | 5 | | A secret in an address ends in the logs | [RFC 9700](https://www.rfc-editor.org/rfc/rfc9700) | Standard |
| A precise right for each operation (`precise-rights`) | 5 | | A token holds the least it needs | [RFC 9700](https://www.rfc-editor.org/rfc/rfc9700) | Standard |
| Encrypted connection (`encrypted-calls`) | 5 | | The token travels with each call | [RFC 9110, https](https://www.rfc-editor.org/rfc/rfc9110.html#section-4.2.2), [OWASP](https://api-security.owasp.org/editions/2023/en/0x11-t10/) | Standard |
| Acting for a person (`acting-for-a-person`) | 5 |  | The agent acts with the rights of the person, not with its own | [RFC 6749, § 4.1](https://www.rfc-editor.org/rfc/rfc6749#section-4.1) | Standard |
| Protection against overwriting (`protected-changes`) | 5 |  | Two changes at the same time do not erase each other | [RFC 9110, § 13](https://www.rfc-editor.org/rfc/rfc9110.html#section-13) | Standard |
| Dry run of a change (`dry-run`) | 2 |  | The agent checks a change before making it | [AIP-163](https://google.aip.dev/163) | Practice |
| Actions that can be undone (`reversible-actions`) | 2 |  | A mistake of an agent can be put right | No standard nor measure found; recognised by names, the weakest check of the grid | Practice |
| Authentication explained (`explained-access`) |  | 2 | One knows how to get access | No direct proof found | Practice |

### Follow the changes

| Criterion (code) | Agents | Humans | Why | Proof | Level |
| --- | --- | --- | --- | --- | --- |
| End of life announced on each deprecated operation (`announced-end`) | 5 | 5 | One leaves the old version before it stops | [RFC 9745](https://www.rfc-editor.org/rfc/rfc9745); code assistants suggest 25 to 37 % of [deprecated functions](https://arxiv.org/html/2406.09834v3) | Standard, measured on a close case |
| Events (`events`) | 5 |  | One is told, without asking the API again and again | [OpenAPI, webhooks](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.1.1.md#fixed-fields) | Standard |
| Contact (`contact`) |  | 2 | One knows whom to ask | No direct proof found | Practice |
| Licence or terms of use (`terms-of-use`) |  | 2 | One knows what one may do with the API | No direct proof found | Practice |

The whole grid: 33 criteria and 197 points for the agents, 21 criteria and 141 points for the humans, 42 criteria in all. How the points are shared out stays a
choice: no study found compares all these criteria.

### How each is checked

| Criterion | Check |
| --- | --- |
| `permitted-values` | share of the fields and parameters with a precise schema: an `enum`, a `const`, a composition, a number or a boolean; a text with a `format`, a `pattern` or a `maxLength`; an object with its properties, or what its other values are; a list of a precise schema. A JSON content without schema, or with an empty one, counts as one more field, not precise, once where it is declared |
| `described-fields` | share of the fields and parameters with a description that is not blank, their own, else that of their schema |
| `described-operations` | share of the operations whose summary, else description, is not blank and is no other operation's, whatever its case and its punctuation |
| `conforming-examples` | share of the contents of the requests and of the responses that give at least one example, all accepted by the schema, formats included |
| `unique-identifiers` | share of the operations with an `operationId` no other has |
| `presentation` | the description of the API is not blank |
| `described-success` | share of the operations with a success response (2xx) whose JSON contents all have a schema that says something: an empty one, or a reference to nothing, does not. A success may have no content, except the `200` of a GET |
| `complete-address` | share of the declared addresses that start with `http://` or `https://`, each variable replaced by its default value; one without default makes the address incomplete; a contract without server earns nothing |
| `methods-as-defined` | share of the operations that are not a GET, a HEAD or a DELETE with a request body |
| `paths-without-verb` | share of the operations whose path has no segment starting with the word `get`, `create`, `update` or `delete` (`/getClaim`, `/create-claim`, not `/updates`) |
| `declared-errors` | share of the operations that declare each error expected of them, as is or as its range (`4XX`); one without any leaves the count: `400` for a request body with constraints, `401` for a secured operation, `403` when a right is named, `404` when the path names a resource. The definition is that of the [audit](../contract-audit/README.md), whatever the rules a team chose |
| `stable-errors` | for each operation, all the points when each of its errors with a content can be read as `application/problem+json`, half of them when they all follow the named schema most errors of the contract follow, whatever their media types, none otherwise, nor when no error has a content |
| `idempotent-creations` | share of the POST answering `201` or `202` with a parameter whose name contains `idempoten`: the exact name is a draft, so it is not imposed |
| `call-limit` | share of the POST, PUT, PATCH and DELETE that declare `429`, as is or as its range; the first `429` declared opens `retry-delay` and `call-pace`, so the three are best declared together |
| `followed-work` | share of the operations that answer `202` whose `202` has a `Location` header or an OpenAPI link |
| `declared-access` | share of the operations whose security requirement, their own or that of the document, names only declared schemes, or is an empty list (`security: []`), which says that the operation is public. A contract that writes nothing tells nothing |
| `safe-access` | share of the declared security schemes without `password` nor `implicit` flow, and without a key in the query |
| `precise-rights` | share of the operations under OAuth 2.0 or OpenID Connect that name at least one scope |
| `encrypted-calls` | share of the complete addresses in `https`, or on the machine of the caller (`localhost`, `127.0.0.1`, `[::1]`) |
| `announced-end` | share of the deprecated operations with a `Deprecation` or a `Sunset` header on one of their responses |
| `standard-schemas` | the version the document says it follows is 3.1 or later |
| `explained-operations` | share of the operations with a summary and a description, neither blank, that differ whatever their case |
| `consistent-names` | all or nothing: the names of the fields and of the parameters all join their words one way (`claimId`), headers and cookies aside; nothing to judge without a name of several words |
| `written-dates` | share of the date fields and parameters written as a text that have a `format` or a `pattern`. A date is known by its format (`date`, `date-time`), or by a whole word of its name: the last one (`date`, `datetime`, `timestamp`, or `at` after another word), or `date` first, before a word that says of what (`dateOfBirth`, `dateDebut`); never `dateTimeZone`, nor a part of a word (`update`). A number is not judged, nor a text whose values are listed or composed, nor the name of a header or of a cookie |
| `grouped-operations` | share of the operations with a tag |
| `agent-card` | the [agent card](../agent-cards/README.md) beside the contract, as the last pass read it, has the form of A2A. The one criterion that is not read in the contract: without a card, before the import and in the terminal, it leaves the total |
| `guide` | the document has `externalDocs` with an address |
| `linked-operations` | one answer has an OpenAPI link; asked of a contract with a POST that answers `201` |
| `paged-lists` | share of the GET that answer a list which take a page, a limit or a cursor; a list inside an object is seen by that parameter alone |
| `one-way-to-page` | all or nothing: every GET that moves in a list takes the most common way of the contract, a cursor (`cursor`, `pageToken`), an offset (`offset`, `skip`) or a number of page (`page`, `pageNumber`); it may offer others too. The size of a page is not a way. A deprecated operation, or one that answers a file, is not judged. Nothing to judge with fewer than two of them |
| `described-servers` | share of the servers with a description |
| `declared-duplicates` | share of the POST answering `201` that declare `409`, as is or as its range |
| `retry-delay` | share of the operations that declare `429` or `503` whose answers of these codes all have `Retry-After` |
| `call-pace` | one answer has a `RateLimit` or a `RateLimit-Policy` header; asked of a contract that declares `429` |
| `acting-for-a-person` | one scheme has the authorization code flow; asked of a contract with an OAuth 2.0 scheme |
| `protected-changes` | one answer has `ETag`, and one write takes `If-Match`; asked of a contract with a PUT or a PATCH |
| `dry-run` | one write takes `dryRun` or `validateOnly`; asked of a contract with a write |
| `reversible-actions` | share of the POST answering `201` on a path (`/orders`) for which the contract has a `DELETE` of the resource (`/orders/{orderId}`), or a write right below it whose last segment is, as a whole word, `cancel`, `cancellation`, `refund`, `reverse`, `reversal`, `revoke`, `undo`, `void`, `withdraw`, `withdrawal`, `restore`, `rollback`, or a French equivalent. What takes back is not asked to be taken back in turn. The delay left to undo is not read |
| `explained-access` | share of the security schemes with a description |
| `events` | the contract has webhooks or callbacks; asked of a contract with a `202` |
| `contact` | `info.contact` has an address or a link; a name alone leads to nobody |
| `terms-of-use` | `info` has a licence or terms of use |

What is read:

- **A field counts once, where it is declared**, however many operations refer to it. The components count, used or not.
- **The example of a content is its own**, else the one of its schema. One without a value shows nothing. A content that is not JSON (a file, a
  form) cannot be judged: its example is taken as given. A content of any type (`*/*`) is judged as JSON.
- **Each direction asks for its own fields**: a required `readOnly` field may be left out of the example of a request, a required `writeOnly` one out
  of the example of a response, when the same schema declares the field and requires it.
- **An example whose schema cannot be evaluated**, or not in its time, proves nothing and earns nothing.
- **Not read:** the callbacks, the webhooks, the fields of the headers of the responses and the path items no path uses. The errors expected of a path
  written as a reference to a path item are not asked. `additionalProperties: true` says
  nothing of the values.

## Counted for an API of events

An API of events (AsyncAPI) has neither the errors nor the pages of an API one calls, so it has criteria of its own (`EventGrid`; the others are in
`CallGrid`). The families, the statuses, the strength of a proof and the way the points are counted are the same. Nearly all these fields are defined by
the specification but optional: it proves that they have a meaning, not that they help an agent. No study on contracts of events was found.

### Understand the events

| Criterion (code) | Agents | Humans | Why | Proof | Level |
| --- | --- | --- | --- | --- | --- |
| AsyncAPI 3 (`asyncapi-3`) | 5 | 5 | It says plainly who sends and who receives; before, each tool guessed it from the side it read the contract | [AsyncAPI, operation](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#operationObjectAction) | Standard |
| Channels described (`described-channels`) | 5 | 10 | One knows which channel to listen to without asking the team | [AsyncAPI, channel](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#channelObjectDescription) | Standard |
| Messages explained (`explained-messages`) | 10 | 10 | The right message is chosen among those that look alike | [AsyncAPI, message](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#messageObject) | Standard |
| Contents defined (`defined-contents`) | 10 | 10 | Without a schema, the content is discovered on the first message received | [AsyncAPI, payload](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#messageObjectPayload) | Standard |
| Fields described (`described-event-fields`) | 15 | 10 | The value of a field is understood from its description | [Improved descriptions](https://arxiv.org/pdf/2602.14878), measured on the tools of agents, not on events | Measured elsewhere |
| Examples that match (`conforming-messages`) | 5 | 10 | An example shows the exact shape of a message without waiting for a real one | [Added examples](https://arxiv.org/html/2503.14432v2), measured on calls, not on events | Measured elsewhere |

### Connect

| Criterion (code) | Agents | Humans | Why | Proof | Level |
| --- | --- | --- | --- | --- | --- |
| Operations explained (`explained-exchanges`) | 10 | 5 | One knows whether the application sends or receives, and what for | [AsyncAPI, operation](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#operationObject) | Standard |
| Complete server (`complete-broker`) | 5 | 5 | Without an address or a protocol, nothing can connect | [AsyncAPI, server](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#serverObject) | Standard |
| Format of the content (`content-format`) | 5 | | The content is read with the right format instead of being guessed | [AsyncAPI, default content type](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#defaultContentTypeString) | Standard |
| Settings of the protocol (`protocol-settings`) | 2 | | A key or a queue left out changes the order or the delivery of the messages | [AsyncAPI, bindings](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#definitionsBindings): which ones matter depends on the protocol | Practice |

### Recover from a lost or a double message

| Criterion (code) | Agents | Humans | Why | Proof | Level |
| --- | --- | --- | --- | --- | --- |
| Messages that can be followed (`followed-messages`) | 5 | | The answer to a message is found, and a failure traced from one end to the other | [AsyncAPI, correlation](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#correlationIdObject) | Standard |
| Duplicates recognised (`recognised-duplicates`) | 5 | | A broker may deliver the same message twice: its identifier avoids handling it twice | [CloudEvents](https://github.com/cloudevents/spec/blob/main/cloudevents/spec.md#id): two events of the same `source` and `id` are duplicates | Standard |

### Connect safely

| Criterion (code) | Agents | Humans | Why | Proof | Level |
| --- | --- | --- | --- | --- | --- |
| Access declared (`broker-access`) | 10 | 10 | Nobody guesses which account to use | [AsyncAPI, security](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#serverObjectSecurity) | Standard |
| Encrypted connection (`encrypted-broker`) | 5 | | The account and the messages cross the network | [AsyncAPI, protocol](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#serverObjectProtocol) | Standard |

### Follow the events

| Criterion (code) | Agents | Humans | Why | Proof | Level |
| --- | --- | --- | --- | --- | --- |
| Contact (`event-contact`) | | 2 | One knows whom to ask | No direct proof found | Practice |
| Licence or terms of use (`event-licence`) | | 2 | One knows what one may do with the events | No direct proof found | Practice |

In all: 14 criteria and 97 points for the agents, 11 criteria and 79 points for the humans, 16 criteria.

### How each is checked for the events

A shared message counts once, whoever uses it, and only when a channel (an operation in AsyncAPI 2) uses it. What a trait says counts as said by the
message or the operation that takes it.

| Criterion | Check |
| --- | --- |
| `asyncapi-3` | the version the document says it follows is 3.0 or later; an AsyncAPI 2 contract is read and loses these points alone |
| `described-channels` | share of the channels with a description that is not blank |
| `explained-messages` | share of the messages with a `name` or a `title`, and a `summary` or a `description` |
| `defined-contents` | share of the messages whose `payload` says something: an empty schema, or a reference to nothing, does not |
| `described-event-fields` | share of the fields of the contents and of the headers with a description, their own or that of their schema (`doc` in Avro); each counts once, where it is declared |
| `conforming-messages` | share of the messages with an example, their own or else that of their schema, all accepted by it; those of the message come before those of its traits; the example of a schema that is not JSON Schema (Avro, Protobuf) is taken as given |
| `explained-exchanges` | share of the operations with a `summary` or a `description` and, in AsyncAPI 3, an `action`, `send` or `receive`; in AsyncAPI 2 the place of the operation says it |
| `complete-broker` | one server has a `host` (`url` in AsyncAPI 2) and a `protocol`; a variable without default value makes its address incomplete |
| `content-format` | share of the messages with a `contentType`, or all of them when the document has a `defaultContentType` |
| `protocol-settings` | a server, a channel, an operation or a message has `bindings` that set something: `bindingVersion` alone does not |
| `followed-messages` | share of the messages with a `correlationId` that says its `location` |
| `recognised-duplicates` | share of the messages whose headers have a field named, whatever its case and its separators, `id`, `ce_id`, `event-id`, `message-id`, `idempotency-key` or `deduplication-id`, with or without `x-`, or whose content has the `id`, the `source` and the `specversion` of CloudEvents |
| `broker-access` | share of the servers whose `security` names declared schemes, or is an empty list, which says that the server is open; all of them when each operation has such a `security`; a contract without server has declared no access |
| `encrypted-broker` | share of the servers whose protocol is always encrypted (`kafka-secure`, `amqps`, `mqtts`, `wss`, `https`, and those of the clouds), or on the machine of the caller; a protocol that does not say (`nats`, `solace`) is not judged |
| `event-contact` | `info.contact` has an address or a link; a name alone leads to nobody |
| `event-licence` | `info` has a licence with its name, or terms of use |

- **Not in the grid:** what becomes of a message that keeps failing (the dead letter queue): AsyncAPI has no field to tell it.
- **Not read:** the answers of an operation (`reply`), and the fields of a schema that is neither JSON Schema nor Avro.
- **What Foundry and Microcks add is not counted yet** for an API of events: its needs are judged on calls.

## What Foundry and Microcks add

A total of its own: it never changes the points of the contract nor its status, and it is the same for the agents and for the humans. Each line is
a need, not a product. The code that holds it is `ContributionGrid`.

| Need (code) | Points | Why | Proof | Level |
| --- | --- | --- | --- | --- |
| A mock answers for each operation (`mock`) | 10 | An API is learnt by calling it, without touching real data | [Learning by trial](https://arxiv.org/html/2403.04746v1): without the answer of the API, success falls from 73.3 to 50.5 %; those calls were real, not simulated | Measured on a close case |
| Examples reviewed by a person for each operation (`reviewed-examples`) | 10 | The review discards the values that are valid but absurd for the business | [Added examples](https://arxiv.org/html/2503.14432v2): +1.9 to +4.9 points; the effect of the review is not measured | Measured for the example, practice for the review |
| Contract compared with observed traffic, every divergence accepted or corrected (`compared-traffic`) | 10 | What the contract says is what the API does; a divergence makes a caller fail on a contract that looks right | [Study at Microsoft](https://www.microsoft.com/en-us/research/?p=354776): the worst obstacles come from the documentation; the effect of this comparison is not measured | Practice |
| Changes since the previous version told (`told-changes`) | 5 | One knows what to change in a client before moving to the version in force | No direct proof found | Practice |
| Owner team known (`owner`) | 5 | One knows whom to ask | No direct proof found | Practice |
| Typed client: an SDK repository is linked (`typed-client`) | 5 | The compiler finds a wrong field before the call | No direct proof found | Practice |

45 points, 40 for an API without a previous version. They are counted as the others: in proportion, rounded down, and a need without object leaves the total.

| Need | Check |
| --- | --- |
| `mock` | share of the operations of the contract for which Microcks holds at least one example, whoever wrote it and however it was accepted: without an example, the mock has nothing to answer |
| `reviewed-examples` | share of the operations of the contract covered by at least one example that a person reviewed, that a merged pull request delivered, and that Microcks imported under the same name for the version shown: the three are needed |
| `compared-traffic` | all or nothing: the traffic of the version shown was compared with its contract, and no divergence of the window is left that a team that counted it did not accept. One corrected counts until its last call leaves the window |
| `told-changes` | all or nothing: the comparisons Foundry kept lead from the version known just before to the version in force, breaking or not. Without a previous version known, nor an older one in Microcks, the need leaves the total |
| `owner` | at least one team owns the API |
| `typed-client` | all or nothing: an administrator gave Foundry an SDK repository of the API, on GitHub or on Azure DevOps, in any language, and its pipeline is not revoked |

- **One accepted by the automatic rule of a team is not reviewed.** It gives a mock, not a reviewed example.
- **The last delivery decides.** An example reviewed, then delivered again without a review, no longer counts; reviewed again, it counts once merged.
- **A new version starts again.** The examples delivered for a former version are not those of the new one.
- **Without traffic in the window, the last result stays**, with its date, whatever it was: a divergence accepted, or a decision taken back, once the
  traffic left the window counts from the next call on. An API whose traffic was never compared has 0 out of 10.
- **Judged is neither accepted nor corrected.** A divergence judged « the contract is late » or « the implementation is wrong » is still to correct.
- **No setting of a team changes the grid.** A rule a team ignores in its settings still counts as a divergence, although the page of the divergences
  shows it as ignored: only the decision to ignore the rule, taken on a divergence of the API, accepts it.
- **A call outside the contract is not a divergence.** A call to an operation the contract does not declare takes no point away; an API with such calls
  alone was never compared.
- **The decision counts in the team space that counted the divergence.** When another team receives the traffic of an API, the owner team cannot accept
  its divergences from its own space.
- **What is not known is never zero.** Until Foundry read the operations of an API, its deliveries and what Microcks holds once, it shows no total.
  When a reading fails later, or reads a journal of the deliveries in part, what was last known of the examples stays. The counts of the
  traffic and the decisions of the teams follow the same rule. The owner and the SDK repositories are read when asked: while nobody can tell them,
  there is no total. A comparison of two versions Foundry no longer keeps, and never counted, leaves the total.
- **Not seen:** an example changed by hand in the repository after its review keeps its name, so it still counts; and an example delivered again
  counts before Microcks imports its new text, when it held the former one.
- **A total with a history of its own.** Each pass keeps it, and [what moved](README.md#keep-what-foundry-and-microcks-add) since the one before.

## Too heavy for an agent

An alert beside the points, for the owner team alone: it gives and takes none, and changes no status. An agent reads all it receives and fills in itself all it
sends.

| Correction (code) | Told when | Proof | Strength |
| --- | --- | --- | --- |
| Lighten what is sent (`lighten-sends`) | a body has more than 100 fields, or more than 5 levels of objects | [Azure OpenAI](https://learn.microsoft.com/azure/ai-foundry/openai/how-to/structured-outputs) takes no more in a structured output; no study found isolates the number of fields | Limit of a real tool |
| Write the maximum of a list (`write-maximum`) | nothing tells how many rows a page holds at most | [OWASP API4:2023](https://owasp.org/API-Security/editions/2023/en/0xa4-unrestricted-resource-consumption/) asks for a limit of the records of a page | Standard |
| Lower the maximum of a list (`lower-maximum`) | a full page weighs more than 10,000 tokens | [LongFuncEval](https://arxiv.org/abs/2505.10570): from 10,000 to 80,000 tokens of answer, 7 % to 91 % of the right answers are lost, by model | Study; 10,000 is the smallest size it tried, not a proven breaking point |

- **A list** is what a GET answers with `200`: an array, or an object that holds one array of objects and no other. Where the path ends with an identifier
  (`/orders/{orderId}`), such an object is one resource with its lines, not a list.
- **Its maximum** is `maxItems`, or the `maximum`, `exclusiveMaximum` or largest value of an `enum` of the parameter that gives the size of the page (`limit`, `pageSize`,
  `$top`…); the smallest when several are written. `size`, `count` and `first`, which may filter, count beside a parameter that moves in the list.
- **A row** weighs what the example of the contract shows, on average over its rows; without one, what its schema tells: each field with its example, else the usual
  length of its type, and one item in each list. A token is four characters.
- **The maximum suggested** is the largest of 100, 50, 20, 10, 5, 2 and 1 rows that stays under 10,000 tokens.
- **The fields of a body** are counted at every level, one item for each list, the most a choice (`oneOf`, `anyOf`) may ask, without those the API alone writes (`readOnly`). A schema
  that holds itself is counted once.
- **Bounded**: each schema is measured once, and a million schemas, properties and values read for a contract: what a trapped one repeats beyond is not counted.
- **Not seen:** a list a POST answers, a list that does not say `type: array` or that is one of several choices, two lists of objects in one answer, and the real size of the answers in the traffic.

## Status

| Share of the points | Agents | What it means |
| --- | --- | --- |
| 90 % and more | Agent-native | the agent uses the API alone, without risk |
| 75 to 89 % | Agent-ready | the agent uses it, with a few gaps |
| 40 to 74 % | Machine-readable | the agent reads it, but may be wrong |
| Under 40 % | Human-only | a person is needed to understand it |

| Share of the points | Humans |
| --- | --- |
| 90 % and more | Exemplary |
| 75 to 89 % | Ready |
| 60 to 74 % | Almost ready |
| 40 to 59 % | Basic |
| Under 40 % | Not ready |

The names of the agents stay in English in every language. A score kept when the agents still had « Almost ready » is read as « Machine-readable ».

Limits come before the points: a contract gets the lowest of the level its points give and of these, and the page tells each one that keeps it
lower.

| Limit (code) | Best level left | Audience |
| --- | --- | --- |
| A reference of the contract leads to nothing (`broken-reference`), as the [audit](../contract-audit/README.md) finds it | Human-only, Not ready | both |
| A complete address in clear `http`, `localhost` aside (`encrypted-calls`) | Machine-readable, Basic | both |
| A creation without idempotency key (`idempotent-creations`) | Agent-ready | agents |
| Less than half of the points of the stable errors: a shared schema at least (`stable-errors`) | Agent-ready | agents |
| An operation not described (`described-operations`) | Ready | humans |
| Less than half of the contents with an example (`conforming-examples`) | Ready | humans |
| For the events, a server with a protocol without encryption (`encrypted-broker`) | Machine-readable, Basic | both |
| For the events, a message without a schema of its content (`defined-contents`) | Agent-ready | agents |

A criterion without object limits nothing: a read-only API may be « Agent-native ».
