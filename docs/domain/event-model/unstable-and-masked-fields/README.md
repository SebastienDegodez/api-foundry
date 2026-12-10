# Unstable and masked fields

A candidate example taken from traffic is the first call of its class ([Traffic deduplication](../traffic-deduplication/README.md)). Replayed as it is, it freezes what changed at every call (a `createdAt`, a `requestId`) and serves what the sender masked (`***`, `REDACTED`), which nobody can read nor use. A field that changes at every call of a class becomes a Microcks dynamic expression, which Microcks evaluates each time it serves the example: Foundry writes the expression, Microcks serves the value (E2.14, principle 7). A value the sender masked is replaced by a synthetic value of the same format, resolved by the chain of PRD §9 (E2.15); a masked value no rank resolves is flagged to complete, never invented. Masking stays the sender's responsibility: Foundry only replaces what arrives masked (E2.2). Nothing reaches a repository or Microcks without a review (principle 1).

Contexts: [Test design](../design.md) (what changes and what is masked, the expressions and the replacements), [Proposal and decision](../proposal.md) (the review item carries the values with their origin and the note to complete). Tactical design: [design.md](../../../architecture/design.md) § Candidates from traffic, [proposal.md](../../../architecture/proposal.md). PRD: E2.14, E2.15, E2.2, §9, §8 `generators.format`, §19 (Review, zones 4 and 5). It extends the slices « Group the calls of an operation by class » and « Review the classes » of [Traffic deduplication](../traffic-deduplication/README.md), whose classes, numbering and bounds stay as they are.

```mermaid
timeline
  title Unstable and masked fields
  section Command
    ProposeTrafficExamples : « Open candidates », one API
  section Event
    ProposalSubmitted : each candidate with its expressions, its synthetic values and their origins
  section Read Model
    TrafficCandidateList : unstable response fields as Microcks expressions
    ProposalReview : zone 4 the example as Microcks serves it, zone 5 each value's origin and what to complete
```

## Render the unstable fields of a class as Microcks expressions

Trigger: the person opens the Sources screen (zone 3), or opens the candidates of an API.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListTrafficCandidates` (`Foundry.Application.Design`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Query | `ListObservedExchanges` (Traffic observation), `ListTeamContracts` | as in [Traffic reception](../traffic-reception/README.md) |
| Outcome | Read Model | `TrafficCandidateList` | per class its candidate `Example`, each unstable response field written as a Microcks expression, its value traced `Origin` = `microcks expression` |

Rules (E2.14):

- A field is read on the calls of one class only: the class keeps the value its first call gave each scalar field the contract declares for the operation and the status ([Traffic deduplication](../traffic-deduplication/README.md)), and whether the next calls of the class gave the same.
- A response body field is unstable when two calls of its class gave it different values and every value it took has the same form, one of the table below. A field that changed at least once counts as unstable, even if most calls repeat one value: on 40 calls, 39 equal values and one other still make it an expression, as long as every value has the form.

  | Form | Observed | Microcks expression written |
  | --- | --- | --- |
  | a date and time (ISO 8601, `T`, an offset or `Z`) | `2026-12-04T09:30:00Z` | `{{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }}` |
  | a date | `2026-12-04` | `{{ now(yyyy-MM-dd) }}` |
  | a UUID, its hexadecimal digits ASCII (`0-9`, `a-f`, `A-F`) | `3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23` | `{{ uuid() }}` |
  | a nonce: 16 to 128 ASCII letters, digits, `-`, `_`, `+`, `/` or `=`, with at least one letter and one digit | `kDJV4s1VsqNfR7YKvn5e1rko` | `{{ randomString(24) }}`, the length of the first value, only when the field's schema declares no `pattern` (its presence is checked, it is never run), no `enum`, no `format`, and its `minLength`/`maxLength` admit that length; otherwise the first value is kept |

- A field equal on every call of its class keeps its observed value (`status` `PAID` on 40 calls stays `PAID`), a date or a UUID included: only a change makes a field unstable.
- A field that changes without a form of the table (`name` `Millefeuille` then `Eclair`, two values of one class), or whose values take two forms, keeps the value of the first call: Foundry never invents a value for it.
- A response field whose first value equals the first value of any request field of its class, a path or query parameter or a request body field at any depth, whatever their names, keeps that value even when it changes: `GET /payments/{id}` answering the `id` it was asked, `GET /orders/{orderId}` answering `{"id": …}`, or `/payments/{id}` answering `{"payment": {"id": …}}` stay consistent with the path Microcks dispatches on.
- A body string the sender sent holding `{{` (`"Hello {{ request.body }}"`) keeps its observed value, unescaped, and the candidate is noted `ObservedTemplate` on its path, so the reviewer tells it from an expression Foundry wrote; Microcks will read it as a template.
- Only response body fields become expressions: a request parameter or body field keeps its observed value, since Microcks matches requests on them (PRD §5).
- The expression is traced: `Origin` = `microcks expression`, kind `expression` in the review.
- Bounded on untrusted traffic (§11 Données): one comparison per declared field per call, against the value the class keeps; a form is told from at most 128 characters of a JSON string, by its characters or by .NET exact ISO-8601 parsing (`IsoDateTimes`), whose failure only means « not this form »; no `pattern` of a contract is run on an observed value.

Observed: in `TrafficCandidateList`, the candidate of 40 reads of `GET /payments/P-1` holds `createdAt` = `{{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }}`, `requestId` = `{{ uuid() }}`, `status` = `PAID`, `id` = `P-1`.

## Replace the masked values of a candidate

Trigger: the person clicks « Open candidates » on one API (Sources, zone 3).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProposeTrafficExamples` (`Foundry.Application.Design`) | `ProposalId`, `TeamSpaceId`, `Api: ApiIdentity` |
| Reads | Query | `ListTrafficCandidates`; `RetrieveGenerationSettings` (Team context, only when a candidate holds a masked value) | `Seed`, `ExamplesMode`, `Language`, `Dictionaries` |
| State change | Domain Event | `ProposalSubmitted` (Proposal and decision, through `SubmitProposal`) | one review item per class, its values with their origin (`ValueDraft`), its notes (`NoteDraft`), the examples file of the API |
| Outcome | Read Model | `ProposalReview` | `Items[].Values: list of (Path, Value, Origin)`, `Items[].Notes: list of (Path, Reason: one of MaskedValueToComplete, ObservedTemplate, OutsideContract, IncompleteExchange)`, `Notes: list of (Reason: MaskedValuesWithoutSeed)` |

Rules (E2.15):

- A value is masked when it is a JSON string made only of `*`, `•`, `x`, `X` or `#`, at least three of them with one that is not a letter (`***`, `x*x`), or at least four `x` or `X` alone (`XXXX`), so that a code such as the currency `XXX` is not a mask; or one of the words `redacted`, `masked`, `hidden`, `removed`, `filtered`, in any case, in brackets or not (`REDACTED`, `[masked]`). This rule is this feature's own. An empty string is no mask, nor a value the field's schema enumerates. Only a JSON string of at most 64 characters is looked at.
- A masked request or response body field the contract declares takes the value the chain of PRD §9 gives that field, by its name, its schema and its format, as a generation would ([Value resolution](../value-resolution/README.md)): rank 1 the contract (its `example`, its first `enum` value), rank 3 the team's dictionaries, rank 5 `generators.format v1`, drawn from the team's seed. `customer.email` received `***` becomes an `example.com` address, `iban` received `REDACTED` an IBAN whose mod 97 key is valid, each traced `Origin` = `generators.format v1`; with a dictionary targeting `name`, `name` received `***` takes one of its values, `Origin` = `dictionary <file>`.
- A masked value no rank resolves (a `name` without format nor dictionary) keeps its observed value, and the candidate is noted `MaskedValueToComplete` on its path: the reviewer completes it, as any correction (E5.1). Nothing is invented.
- Every value a candidate keeps from its first call is traced too, so that the [confidence score](../confidence-score/README.md) covers the whole example: `Origin` = `traffic` for a value copied as the sender sent it, `traffic masked` for a masked value kept to complete. A value an earlier step traced (an expression, a replacement) keeps its origin.
- A masked path or query parameter keeps its value: it is the key Microcks dispatches on and the class of the call (PRD §5).
- A replaced value drops the notes its masked value had on that path (a `***` on a `number` field was `OutsideContract`).
- The settings are asked only when some candidate holds a masked value. A team space without seed is never refused: each masked value keeps its observed value, noted `MaskedValueToComplete`, and the proposal is noted `MaskedValuesWithoutSeed`, telling the reviewer that a seed is missing to draw the replacements.
- The same traffic, dictionaries and seed give the same synthetic values (§11 Reproductibilité).

Refusals (no proposal is submitted): those of [Traffic reception](../traffic-reception/README.md).

Observed in `ProposalReview.Items[].Values`: `request.body.customer.email` an `example.com` address and `request.body.iban` an IBAN with a valid key, `Origin` = `generators.format v1`; `response.body.createdAt` = `{{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }}`, `Origin` = `microcks expression`. Observed in `ProposalReview.Items[].Notes`: `MaskedValueToComplete` on `request.body.customer.name`.

Review zones 4 and 5 (§19): the preview shows the example as written, expressions included; « Why this example » lists the fields by origin (« createdAt, requestId from Microcks expression », « email, iban from generator ») and each field to complete (« name: masked by the sender, no format or dictionary to replace it: to complete »).

Known limits of v1:

- An epoch timestamp written as a JSON number is not made dynamic (a Microcks expression is text).
- A value masked in part (`l***@example.com`) is not recognised as masked.
- An undeclared field is neither read for changes nor replaced when masked.
- `{{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }}` writes the time of the Microcks server's time zone with its offset (`Z` in UTC, `+01:00` in Paris).
- Masked fields of the same name take one value, drawn once: a masked value echoed from request to response (`customer.email` sent `***` and answered `***`) is answered as it was sent.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Render the unstable fields of a class as Microcks expressions | #38 AC-01 (`createdAt` and `requestId` changing on 40 calls become dynamic expressions), AC-02 (`status` identical on every call of a class is kept) |
| Replace the masked values of a candidate | #38 AC-03 (email and IBAN received masked become synthetic values of the same format, origin `generators.format`), AC-04 (a masked field without format nor dictionary is flagged to complete) |
