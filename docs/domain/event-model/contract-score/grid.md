# Grid of the points of a contract

The grid says what a contract earns, why, on which proof and how it is checked. It is the same for every API and no team changes it
([how the points are counted and shown](README.md)). The code that holds it is `ScoringGrid`; it carries the version of the grid.

## The strength of a proof

| Level | Meaning |
| --- | --- |
| Measured | an experiment shows an effect on agents or on developers |
| Standard | a published RFC or the OpenAPI specification defines it; no measured effect was found |
| Draft | an IETF text not adopted yet |
| Practice | a known usage, without a standard nor a measure |

Only a standard or a measure may make a criterion mandatory for a status. A draft or a practice gives extra points, as a bonus. The studies on
agents are recent, often small and mostly not peer reviewed: they give a direction, never a figure to promise to a team.

## How points are counted

- **In proportion, rounded down.** 7 operations out of 10 in order give 7 points out of 10.
- **A criterion without object leaves the total.** A contract without any content loses nothing on its examples.
- **A published criterion never loses points.** One to correct becomes a new criterion in the next version of the grid, so the points of an API
  fall only when its contract gets worse. A new version of the grid scores every contract again.

## Counted now: understand

| Criterion (code) | Agents | Humans | Why | Proof | Level |
| --- | --- | --- | --- | --- | --- |
| Permitted values stated in the schema (`permitted-values`) | 15 | | A rule written in prose alone goes unseen, and the agent gets a wrong result without an error | [Probe of 27 providers](https://arxiv.org/pdf/2609.00035): 44 of 61 rules in prose fail in silence, 0 of 111 in the schema | Measured |
| Fields and parameters described (`described-fields`) | 15 | 15 | The value of a field is chosen from its description; without it, one asks the team | [Improved descriptions](https://arxiv.org/pdf/2602.14878): +5.85 points of success in median, and 67 % more steps; [study at Microsoft](https://www.microsoft.com/en-us/research/?p=354776): the worst obstacles come from the documentation | Measured |
| Operations described by a text no other has (`described-operations`) | 10 | 15 | This text decides which operation is called | [Rewritten descriptions](https://arxiv.org/html/2602.20426): success from 33.5 to 44.6 on tasks of several steps; the intent is one of the five factors of the [study at Microsoft](https://www.microsoft.com/en-us/research/?p=354776) | Measured |
| Examples present and accepted by the schema (`conforming-examples`) | 10 | 20 | An example shows the exact shape of a call, and lets one start without reading everything | [Added examples](https://arxiv.org/html/2503.14432v2): +1.9 to +4.9 points; [another study](https://arxiv.org/pdf/2602.14878) sees no loss without them; one of the five key factors for more than 440 developers at [Microsoft](https://www.microsoft.com/en-us/research/?p=354776) | Measured, shared results for agents |
| Operations with a unique identifier (`unique-identifiers`) | 5 | | It often becomes the name of the tool of the agent | [OpenAPI](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.0.3.md#operation-object): it must be unique | Standard |
| API presented (`presentation`) | | 10 | One knows what the API is for before reading it | Intent, one of the five factors of the [study at Microsoft](https://www.microsoft.com/en-us/research/?p=354776) | Measured |

55 points for the agents, 60 for the humans.

### How each is checked

| Criterion | Check |
| --- | --- |
| `permitted-values` | share of the fields and parameters with a precise schema: an `enum`, a `const`, a composition, a number or a boolean; a text with a `format`, a `pattern` or a `maxLength`; an object with its properties, or what its other values are; a list of a precise schema. A JSON content without schema counts as one more field, not precise, once where it is declared |
| `described-fields` | share of the fields and parameters with a description that is not blank, their own, else that of their schema |
| `described-operations` | share of the operations whose summary, else description, is not blank and is no other operation's, whatever its case and its punctuation |
| `conforming-examples` | share of the contents of the requests and of the responses that give at least one example, all accepted by the schema, formats included |
| `unique-identifiers` | share of the operations with an `operationId` no other has |
| `presentation` | the description of the API is not blank |

What is read:

- **A field counts once, where it is declared**, however many operations refer to it. The components count, used or not.
- **The example of a content is its own**, else the one of its schema. One without a value shows nothing. A content that is not JSON (a file, a
  form) cannot be judged: its example is taken as given. A content of any type (`*/*`) is judged as JSON.
- **Each direction asks for its own fields**: a required `readOnly` field may be left out of the example of a request, a required `writeOnly` one out
  of the example of a response, when the same schema declares the field and requires it.
- **An example whose schema cannot be evaluated**, or not in its time, proves nothing and earns nothing.
- **Not read:** the callbacks, the webhooks, the headers of the responses and the path items no path uses. `additionalProperties: true` says
  nothing of the values.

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

## Decided, not counted yet

The page gives no status until these families are counted. Their checks are written here when they are.

| Family | Criterion | Agents | Humans | Why | Proof | Level |
| --- | --- | --- | --- | --- | --- | --- |
| Call | Success response described by a schema | 10 | 10 | One knows what comes back without calling | [OpenAPI](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.0.3.md#responses-object) | Standard |
| Call | Complete server address | 5 | | An absent or relative address makes the call impossible | [Study of 80 contracts](https://arxiv.org/html/2507.16044v4): a cause of failure | Measured, share not found |
| Call | HTTP methods used as defined: no body on GET, HEAD or DELETE | 5 | 5 | Such a body may be ignored | [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.3.1); misused methods hinder reading ([105 participants](https://link.springer.com/10.1007/s10664-023-10367-y)) | Standard, measured for humans |
| Call | Paths without a verb | | 10 | The path names the resource, the method the action | [Same experiment](https://link.springer.com/10.1007/s10664-023-10367-y): the strongest effect of the 12 rules tested | Measured |
| Recover | Expected errors declared: 400, 401, 403, 404 | 10 | 10 | Otherwise the failure is found in production | [OpenAPI](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.0.3.md#responses-object) | Standard |
| Recover | Stable errors: 5 for one shared schema, 10 for `application/problem+json` | 10 | | The cause is read in a fixed field, and the call corrected | [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457); [structured errors](https://arxiv.org/html/2606.05037v1): success from 60 to 97 % and from 47 to 87 % on two models, not proven on a third | Standard, measured on a close format |
| Recover | An idempotency key on each creation | 5 | | An agent tries again; without a key it may create or pay twice | [RFC 9110, § 9.2.2](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.2.2); the header is a [draft](https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/) | Standard for the risk |
| Recover | Call limit (429) on the writes | 5 | | The agent knows it must slow down | [RFC 6585](https://www.rfc-editor.org/rfc/rfc6585) | Standard |
| Recover | Follow-up of a 202 | 5 | | A 202 does not say whether the work succeeded | [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110.html#section-15.3.3) | Standard |
| Act safely | Authentication declared, or a public operation said to be | 10 | 10 | Nobody guesses which token to send | [Study of 80 contracts](https://arxiv.org/html/2507.16044v4); [OpenAPI](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.0.3.md#security-requirement-object) | Measured, share not found |
| Act safely | Safe authentication: no password flow, no implicit flow, no key in the address | 5 | | A secret in an address ends in the logs | [RFC 9700](https://www.rfc-editor.org/rfc/rfc9700) | Standard |
| Act safely | A precise right for each operation | 5 | | A token holds the least it needs | [RFC 9700](https://www.rfc-editor.org/rfc/rfc9700) | Standard |
| Act safely | Encrypted connection | 5 | | The token travels with each call | [RFC 9110, https](https://www.rfc-editor.org/rfc/rfc9110.html#section-4.2.2), [OWASP](https://api-security.owasp.org/editions/2023/en/0x11-t10/) | Standard |
| Follow | End of life announced on each deprecated operation | 5 | 5 | One leaves the old version before it stops | [RFC 9745](https://www.rfc-editor.org/rfc/rfc9745); code assistants suggest 25 to 37 % of [deprecated functions](https://arxiv.org/html/2406.09834v3) | Standard, measured on a close case |

The whole grid: 18 criteria and 140 points for the agents, 10 criteria and 110 points for the humans. How the points are shared out stays a
choice: no study found compares all these criteria.

## Bonuses, not counted yet

2 points each when present; their absence costs nothing, and the total stays capped.

| For the agents | Proof |
| --- | --- |
| Pages of the lists | [AIP-158](https://google.aip.dev/158), practice |
| Dry run of the writes | [AIP-163](https://google.aip.dev/163), practice |
| Acting for a person | [RFC 6749](https://www.rfc-editor.org/rfc/rfc6749) |
| Protection against overwriting (`ETag`, `If-Match`) | [RFC 9110, § 13](https://www.rfc-editor.org/rfc/rfc9110.html#section-13) |
| Delay before trying again (`Retry-After`) | [RFC 6585](https://www.rfc-editor.org/rfc/rfc6585) |
| Events (webhooks, callbacks) | [OpenAPI](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.1.1.md) |
| Links between operations | [OpenAPI, Link](https://github.com/OAI/OpenAPI-Specification/blob/main/versions/3.0.3.md#link-object) |
| Pace of the calls (`RateLimit`) | [IETF draft](https://datatracker.ietf.org/doc/draft-ietf-httpapi-ratelimit-headers/) |

For the humans, all of them a practice: a contact, consistent names, operations in groups, servers described, authentication explained, a link to a
guide, a licence or terms of use.

## Status, not given yet

| Share of the points | Agents | Humans |
| --- | --- | --- |
| 90 % and more | Agentic native | Exemplary |
| 75 to 89 % | Ready | Ready |
| 60 to 74 % | Almost ready | Almost ready |
| 40 to 59 % | Basic | Basic |
| Under 40 % | Not ready | Not ready |

Rules that come before the points: a broken reference makes a contract « Not ready »; a server in clear HTTP makes it « Basic » at best; « Agentic
native » asks for idempotency and stable errors; « Exemplary » asks for every operation described and half of the examples.
